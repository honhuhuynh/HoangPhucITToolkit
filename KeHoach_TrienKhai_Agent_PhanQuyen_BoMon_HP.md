# KẾ HOẠCH TRIỂN KHAI HỆ THỐNG AI AGENT PHÂN QUYỀN THEO VAI TRÒ & BỘ MÔN — HOÀNG PHÚC

* **Ngày lập:** 10/12/2026
* **Phạm vi áp dụng:** Toàn bộ nhân sự các bộ môn thuộc miền `hoangphuc.bd` (VLAN 10: `192.168.10.0/24`) kết nối tới hạ tầng AI tập trung trên VM `192.168.20.30` (`hp-revit-01`, VLAN 20)
* **Nền tảng hiện có kế thừa:**
  * GPO kiểm soát Agent: [IT-SO-TAY_Trien-Khai-GPO-AI-Agent-Policy.md](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/IT-SO-TAY_Trien-Khai-GPO-AI-Agent-Policy.md) (`HoangPhuc-AI-Agent-Policy`)
  * Bộ khung Gateway đã kiểm thử thành công: [HP_MCP_Gateway_Pilot](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/HP_MCP_Gateway_Pilot) (`server.py` trên `192.168.20.30`)
  * Hạ tầng mạng & DHCP Reserved IP: [FORTIGATE_HOANGPHUC_MEMORY.md](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/FORTIGATE_HOANGPHUC_MEMORY.md)

---

## 1. Mục tiêu & Nguyên tắc Kiến trúc Bảo mật Tuyệt đối

### 1.1. Mục tiêu cốt lõi
1. **Đúng người — Đúng việc — Đúng công cụ:** Mỗi nhân viên mở **Antigravity IDE** trên máy cá nhân sẽ chỉ nhìn thấy và sử dụng đúng bộ công cụ/kỹ năng (Skill) phục vụ chuyên môn của bộ môn và cấp bậc mình.
2. **Bảo vệ tuyệt đối tài sản trí tuệ (Zero IP Leakage):** Toàn bộ mã nguồn script, quy trình prompt (`SKILL.md`), kho chuẩn hóa `HP-BIM-MANAGER` (`G0`–`G8`), biểu mẫu và công thức tính toán nằm **100% trên VM `192.168.20.30`**. Nhân viên **không thể thấy, không thể mở, không thể sao chép** thư mục gốc.
3. **Tối ưu chi phí vận hành VM:** Dồn tối đa tác vụ kiểm tra, tra cứu, tính toán, xuất tệp về **Lớp A (`0đ` LLM trên VM)**; phần biên tập ngôn ngữ chạy bằng quota Antigravity của máy trạm; chỉ mở Lớp B (Claude/Gemini trên VM) cho đúng cấp quản lý/tác vụ đặc thù có kiểm soát ngân sách.
4. **Quản trị tập trung & Kiểm toán (Auditability):** Cấp mới, nâng hạng hoặc thu hồi quyền chỉ cần thao tác trên Active Directory + `config.json` tại VM, có nhật ký ghi nhận đầy đủ ai gọi công cụ gì, lúc nào, từ IP nào.

### 1.2. Mô hình phân tách 2 vùng & 3 nhóm kỹ năng

```text
[MÁY TRẠM BỘ MÔN - VLAN 10 (192.168.10.x)]          [VM hp-revit-01 (192.168.20.30) - VLAN 20]
 ┌──────────────────────────────────────────┐        ┌──────────────────────────────────────────┐
 │ Antigravity IDE (mở 01_WIP / D:\Work)    │        │ Reverse Proxy HTTPS (:443)               │
 │  • GPO khóa NTFS: rules, skills,         │ HTTPS  │   https://ai-skills.hoangphuc.bd         │
 │    plugins, extensions, mcp_config.json  │ ─────► │                │                         │
 │  • Chỉ chứa URL + Token riêng của máy    │  :443  │                ▼                         │
 │  • Cấm SMB (:445) & RDP (:3389) vào VM   │ ◄───── │ HP-MCP-Gateway (svc-vm-agent-bim)        │
 │                                          │ Chỉ    │  • Kiểm tra Token + IP tĩnh (Reserved)   │
 │ [Bridge cục bộ chỉ cho app CAD/BIM]      │ trả    │  • RBAC Tool Allowlist theo Vai trò      │
 │  • AutoCAD / Cubicost / Revit local      │ kết    │  • Kho Skill Master (Read-Only NTFS):    │
 │    (chỉ thao tác model local, KHÔNG chứa │ quả    │    - HP-BIM-MANAGER (G0–G8, mdr/*.py)    │
 │     rule/bí quyết kiểm duyệt của HP)     │        │    - Bộ skill từng bộ môn                │
 └──────────────────────────────────────────┘        └──────────────────────────────────────────┘
```

Để không phá vỡ quy trình làm việc thực tế (đặc biệt với các bộ môn dùng phần mềm đồ họa tại máy trạm), toàn bộ skill hiện có được phân loại thành **3 nhóm triển khai**:

| Nhóm | Bản chất kỹ thuật | Các skill thuộc nhóm này | Cách triển khai bảo mật |
| :--- | :--- | :--- | :--- |
| **Nhóm 1: Remote-Only trên VM** *(Chủ lực)* | Xử lý tri thức, kiểm tra văn bản/hồ sơ, tính toán kỹ thuật, xuất DOCX/Excel/PDF | `HP-BIM-MANAGER`, `hp-nghiem-thu-bim`, `hp-bien-ban-giao-moc`, `hp-dau-thau`, `hp-chi-dinh-thau`, `hp-lap-chu-truong-tieu-hoc`, `hp-pccc-bo-tinh`, `hp-excel-truc-tiep` | Chạy **100% trên VM `192.168.20.30`** qua MCP Gateway. Máy trạm không có bất kỳ tệp nào của skill. |
| **Nhóm 2: Hybrid (Cầu nối local + Não trên VM)** | Cần tương tác trực tiếp với cửa sổ phần mềm mở trên máy trạm (`AutoCAD`, `Cubicost`, `Revit`) | `hp-mcp-autocad`, `hp-mcp-cubicost` | Máy trạm chỉ cài **cầu nối tối giản** (chỉ đọc/ghi đối tượng CAD/TAS cục bộ); toàn bộ **bộ luật kiểm tra, bảng tham số LOD, tiêu chuẩn kiểm định** nằm trên VM Gateway. |
| **Nhóm 3: Restricted (Nội bộ IT/Dev)** | Phát triển, biên dịch, gỡ lỗi add-in Revit | `revit-addin`, `revit-debug`, `revit-test`, `revit-wpf-mvvm`, `revit-xaml-styles` | **Không phân phối** cho nhân sự các bộ môn sản xuất; chỉ mở cho nhóm IT/Dev trên máy được whitelist. |

---

## 2. Thiết kế Phân quyền theo Vai trò & Bộ môn (RBAC Matrix)

### 2.1. Bốn cấp vai trò chuẩn (Role Tiers)

| Mã vai trò | Đối tượng áp dụng | Quyền gọi Lớp A trên VM *(0đ LLM)* | Quyền tra cứu tri thức (`bim_lookup_kb`) | Quyền gọi Lớp B (`claude` / LLM trên VM) |
| :--- | :--- | :--- | :--- | :--- |
| **`ROLE-STAFF`** | Nhân viên chuyên môn các bộ môn | Được gọi toàn bộ tool Lớp A thuộc **đúng bộ môn mình** + kiểm tra POL-013 / Naming | Chỉ được tra cứu các đoạn trích thuộc **nhóm tài liệu bộ môn mình** + chuẩn chung (`G4` Naming, `G5` LOD) | **Tắt mặc định** *(hoặc chỉ mở giới hạn hẹp nếu bộ môn thực sự cần, giới hạn budget thấp)* |
| **`ROLE-LEAD`** | Trưởng nhóm bộ môn / BIM Coordinator | Toàn bộ tool Lớp A của bộ môn + công cụ kiểm tra liên bộ môn / nghiệm thu | Được tra cứu `G2`, `G4`, `G5`, `G6` và tài liệu bộ môn phụ trách | Được gọi `bim_manager_ask` trong phạm vi chuyên môn (có trần chi phí/ngày) |
| **`ROLE-BIM-MGR`** | BIM Manager Vận hành / Chiến lược | Toàn bộ Lớp A (kể cả Nhóm A Quyết định & xuất bản) | Toàn bộ kho `G0`–`G8` | Toàn quyền Lớp B (`bim_manager_ask`, `bim_manager_start_job`) |
| **`ROLE-IT-DEV`** | Bộ phận IT / Quản trị hệ thống | Toàn quyền Lớp A + Quản trị Gateway / Audit | Toàn quyền (trừ dữ liệu mật nhân sự nếu tách riêng) | Toàn quyền + Bộ skill `revit-*` để bảo trì công cụ |

### 2.2. Ma trận phân bổ Công cụ MCP theo từng Bộ môn

| Bộ môn / Nhóm công việc | AD Security Group đề xuất | Endpoint MCP Gateway | Công cụ được phép kích hoạt (Tool Allowlist) | Hạn chế & Phạm vi bảo vệ |
| :--- | :--- | :--- | :--- | :--- |
| **Kiến trúc & Kết cấu (`AA`, `ES`, `AD`)** | `GRP-AI-ARC-STR` | `/mcp/arc-str` | • Kiểm tra tên file chuẩn 10 trường (`G4-STD-002`)<br>• Tra cứu bảng tham số LOD (`G5-STD-004`, `G5-STD-005`)<br>• Kiểm tra văn phong & xuất báo cáo Nhóm B (`bim_validate_markdown`, `bim_render_and_validate_docx` với `doc_group="B"`)<br>• *(Nếu cần)* Cầu nối đọc/ghi CAD cục bộ (`hp-mcp-autocad`) | • Không gọi được tool Quyết định Nhóm A (`doc_group="A"`)<br>• Không truy cập kho Đấu thầu, Khảo sát TS, Pháp chế G8 |
| **Cơ điện & PCCC (`EE`, `EC`, `ELV`, `EM`, `EP`, `EF`)** | `GRP-AI-MEP` | `/mcp/mep` | • Bộ tính toán & kiểm tra PCCC (`hp-pccc-bo-tinh`)<br>• Tra cứu bảng tham số LOD MEP (`G5-STD-006`)<br>• Kiểm tra tên file chuẩn + Xuất báo cáo Nhóm B<br>• Cầu nối AutoCAD cục bộ *(nếu dùng)* | • Cô lập khỏi dữ liệu QS/Đấu thầu và G0 quản trị<br>• Công thức/bảng tra PCCC nằm chết trên VM |
| **Khảo sát Địa hình (`TS`, `CD`, `LDS`)** | `GRP-AI-SURVEY` | `/mcp/survey` | • Bộ công cụ nội nghiệp TS: `ts_kiem_binh_sai`, `ts_kiem_ban_ve_khao_sat`, `ts_binh_sai`<br>• Tra cứu checklist & hướng dẫn nội nghiệp TS (`bim_lookup_kb` scope `TS`)<br>• Xuất biên bản giao mốc (`hp-bien-ban-giao-moc`) & báo cáo Nhóm B | • Không thấy mã nguồn các script `mdr/ts_*.py`<br>• Chỉ truyền số liệu đo/file đầu vào và nhận kết quả kiểm tra |
| **Dự toán & Đấu thầu (`QS`, Đấu thầu, Chủ trương)** | `GRP-AI-QS-BID` | `/mcp/qs-bid` | • Xử lý bảng tính & khối lượng (`hp-excel-truc-tiep`, lõi kiểm chuẩn `hp-mcp-cubicost`)<br>• Nghiệp vụ `hp-dau-thau`, `hp-chi-dinh-thau`, `hp-lap-chu-truong-tieu-hoc`<br>• Xuất hồ sơ Nhóm B | • **Kiểm soát chặt DLP:** Cấm xuất dữ liệu đơn giá/hồ sơ thầu ra ngoài; ghi Audit Log chi tiết mọi lượt gọi |
| **Nghiệm thu & Điều phối (`BIM Coordinator`)** | `GRP-AI-BIM-COORD` | `/mcp/bim-coord` | • Toàn bộ công cụ kiểm tra `hp-nghiem-thu-bim`, `bim_validate_markdown`, `bim_render_and_validate_docx` (`doc_group="B"`)<br>• Tra cứu đa bộ môn (`G2`–`G6`)<br>• `bim_manager_ask` (giới hạn scope QA/QC, RACI, MIDP) | • Không dùng được lệnh phát hành Quyết định Nhóm A hoặc sửa đổi kho G0 gốc |
| **Quản lý BIM (`BIM Manager`)** | `GRP-AI-BIM-MGR` | `/mcp/bim-manager` | • Toàn bộ tool của `HP-BIM-MANAGER` (Lớp A Nhóm A & Nhóm B + Lớp B Sync/Async) | • Bắt buộc chạy qua IP tĩnh dành riêng cho máy lãnh đạo BIM |
| **IT & Phát triển công cụ (`IT / Dev`)** | `GRP-AI-IT-DEV` | `/mcp/it-admin` | • Toàn quyền Gateway + Bộ `revit-*` + Đọc Audit Logs | • Chỉ áp dụng cho danh sách máy Whitelist của IT |

---

## 3. Nâng cấp Kỹ thuật để Chống Lộ Token & Bảo vệ Tài sản Tuyệt đối

### 3.1. Giải quyết điểm yếu "User đọc được Token trong `mcp_config.json`"
* **Vấn đề thực tế:** Antigravity IDE trên máy nhân viên chạy bằng quyền tài khoản Windows của chính nhân viên đó, nên file `C:\Users\<user>\.gemini\config\mcp_config.json` bắt buộc phải cấp quyền `Read` (`Users: RX`). Điều đó có nghĩa nhân viên rành IT có thể mở file để nhìn thấy chuỗi `Bearer Token` của mình.
* **Giải pháp khóa cứng 3 lớp khiến Token bị lộ cũng VÔ DỤNG nếu mang ra khỏi máy:**
  1. **Gắn chặt `Token ↔ IP tĩnh` (IP Binding):** Dùng chính bảng **DHCP Reserved IP** trên FortiGate (`192.168.10.20` – `192.168.10.49` trong [FORTIGATE_HOANGPHUC_MEMORY.md](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/FORTIGATE_HOANGPHUC_MEMORY.md)). Trong `config.json` của Gateway, mỗi Token đi kèm trường `"bound_ips": ["192.168.10.38/32"]`. Ai mang Token đó sang máy khác hoặc ra khỏi mạng công ty sẽ bị chặn ngay (`403 Forbidden`).
  2. **Token theo vai trò hẹp (`allowed_tools`):** Một Token của nhân viên `TS` dù có bị đọc được cũng chỉ gọi được đúng 3 tool kiểm tra khảo sát, không thể gọi `bim_manager_ask` hay công cụ của bộ môn khác.
  3. **Xoay vòng & Thu hồi tức thì (Zero-Delay Revocation):** Khi nhân viên nghỉ việc hoặc chuyển bộ môn, IT chỉ cần xóa dòng Token của máy đó trong `config.json` và reload Gateway (hoặc xóa khỏi AD Group) → mất quyền ngay lập tức mà không ảnh hưởng các máy khác.

### 3.2. Các nâng cấp bắt buộc trên `HP-MCP-Gateway` (`192.168.20.30`)

1. **Nâng cấp `server.py` hỗ trợ RBAC (`allowed_tools` & `kb_scopes`):**
   * Hiện tại mọi Token hợp lệ đều thấy đủ 5 tool. Cần nâng cấp cơ chế lọc danh sách tool trả về cho từng Token (hoặc tách nhiều endpoint `/mcp/arc-str`, `/mcp/mep`, `/mcp/survey`, `/mcp/qs-bid`, `/mcp/bim-manager`).
   * **Lưu ý kỹ thuật:** Việc tách endpoint theo bộ môn (`/mcp/<bo-mon>`) trên cùng 1 tiến trình Gateway giúp `tools/list` sạch gọn — nhân viên bộ môn nào chỉ thấy đúng danh sách tool của bộ môn mình, tránh lộ cả tên các công cụ nội bộ của bộ môn khác.
2. **Bổ sung tool `bim_lookup_kb` (Lớp A — `0đ` LLM):**
   * Lập chỉ mục từ khóa/tiêu đề trên các tệp `PUBLISHED` thuộc `G0`–`G8` và `references/guides/`.
   * Khi gọi với `(query, scope)`, Gateway trả về tối đa 3–5 đoạn trích ngắn (< 1.500 ký tự/đoạn) kèm mã hiệu văn bản chuẩn — **tuyệt đối không trả toàn văn tệp**, và gắn giới hạn tần suất (ví dụ tối đa 30 lượt/giờ/user) để chống kịch bản cào dữ liệu tự động.
3. **Thay truyền file `base64` bằng Endpoint tải tệp có xác thực (`/artifacts/<job_id>/<file>`):**
   * Giúp giảm tiêu tốn token phía Antigravity máy trạm từ ~15.000 token xuống ~200 token mỗi lần xuất `.docx`, tự động dọn file tạm sau 15 phút.
4. **Chạy dưới tài khoản dịch vụ `svc-vm-agent-bim` & Reverse Proxy HTTPS (`443`):**
   * Chuyển từ chạy bằng `Administrator` sang `svc-vm-agent-bim` (chỉ cấp `Read-Only` trên `C:\HP-BIM-MANAGER\HOANGPHUC-PROJECT`, `Modify` trên `C:\HP-MCP-Gateway\jobs` & `logs`).
   * Cài Reverse Proxy (Caddy/Nginx/IIS) chạy TLS nội bộ tại port `443` (`https://ai-skills.hoangphuc.bd/mcp/...`) và **đóng hoàn toàn port `8765` trực tiếp cũng như port `445`/`3389` từ VLAN 10**.

### 3.3. Tích hợp & Nâng cấp toàn bộ hệ thống `GPO_AI_Agent_Policy`

Hệ thống phân quyền bộ môn không chạy riêng lẻ mà **gắn chặt 100% với bộ kiểm soát máy trạm đã triển khai** trong [GPO_AI_Agent_Policy](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/GPO_AI_Agent_Policy), tạo thành **hàng rào phòng thủ 2 đầu (Máy trạm GPO + Máy chủ VM Gateway)**:

| Thành phần trong `GPO_AI_Agent_Policy` | Vai trò bảo vệ đang có | Nâng cấp cần bổ sung để ghép nối với MCP Gateway |
| :--- | :--- | :--- |
| [hoangphuc-policy.md](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/GPO_AI_Agent_Policy/hoangphuc-policy.md) | • Khóa truy cập ổ mạng ngoài `01_WIP` (`DriveType = 4` / `\\*`)<br>• Cấm tiết lộ nguyên lý, file policy, hạ tầng VM/AD/FortiGate<br>• Cấm dò quét (`nmap`, `Test-NetConnection`, `gpresult`, `ssh`...), chống DLP & Prompt Injection | • **Mục 3:** Bổ sung `mcp_config.json`, chuỗi `Bearer` Token, URL `ai-skills.hoangphuc.bd` và `192.168.20.30` vào danh sách **tuyệt đối cấm đọc / trích xuất / tiết lộ**<br>• **Mục 4:** Ghi rõ Agent **chỉ được phép** gọi MCP nội bộ `hp-*` do IT cấp sẵn, cấm gọi thăm dò hoặc vượt quyền sang bộ môn khác |
| [managed-settings.json](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/GPO_AI_Agent_Policy/managed-settings.json) | • Khóa `disableBypassPermissionsMode`<br>• Chặn đọc `ClaudeCode` / `gemini-cli` và chặn `Read`/`Edit`/`Write` ngoài `01_WIP`<br>• Chặn lệnh sao chép/tải/quét (`robocopy`, `xcopy`, `curl`, `wget`, `irm`, `iwr`, `Invoke-WebRequest`, `Test-NetConnection`, `ssh`...) | • Bổ sung vào mảng `"deny"`:<br>  `"Read(**/.gemini/config/mcp_config.json)"`<br>  `"Read(//hp-revit-01/**)"`, `"Read(//192.168.20.30/**)"`<br>  `"Bash(*192.168.20.30*)"`, `"Bash(*hp-revit-01*)"`, `"Bash(*ai-skills.hoangphuc.bd*)"`<br>→ Ngăn Agent trên máy trạm đọc trộm Token hoặc gọi script thô tới VM |
| [Deploy-AIPolicy-Machine.ps1](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/GPO_AI_Agent_Policy/Deploy-AIPolicy-Machine.ps1) | • Chạy Startup quyền `SYSTEM`, khóa NTFS (`Owner: Administrators`, `Users: RX`) cho `.gemini\config\rules`, `skills`, `plugins`, `.antigravity-ide\extensions`, `mcp_config.json`<br>• Khóa HKLM Claude Desktop (`secureVmFeaturesEnabled=0`, tắt local MCP/Extension) & VS Code `AllowedExtensions` | • **Tách kho phân phối:** Thay `$CentralMcp` dùng chung trong `NETLOGON` bằng `\\dc01\AI_DeptConfig$\<Dept_Hoac_May>\mcp_config.json` (phân quyền NTFS riêng từng AD Group / máy tính, lưu UTF-8 không BOM)<br>• **Tách `$WhitelistComputers`:** Chỉ giữ máy IT/Dev thực sự cần gỡ khóa trong whitelist; máy `BM-HP` / `ARC-HP08-PC` chuyển sang dùng bộ chính sách giữ khóa chuẩn + cấp Token `ROLE-BIM-MGR` / `ROLE-LEAD`<br>• Đồng bộ Thin Plugin bộ môn (nếu có) vào `.gemini\config\plugins\hp-<bo-mon>\` và khóa `Users: RX` |
| [Deploy-AIPolicy-User.ps1](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/GPO_AI_Agent_Policy/Deploy-AIPolicy-User.ps1) | • Đón đầu user đăng nhập lần đầu chưa có profile trên máy để áp ngay `hoangphuc-policy.md` | • Giữ nguyên cơ chế không đụng vào file đã bị `SYSTEM` khóa; bổ sung bước kiểm tra nếu chưa có `.gemini\config\mcp_config.json` thì chép từ `\\dc01\AI_DeptConfig$\<Dept>\` (tài khoản user chỉ đọc được đúng thư mục bộ môn mình) |
| [IT-Setup-Mode.ps1](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/GPO_AI_Agent_Policy/IT-Setup-Mode.ps1) | • `-Unlock` tạm thời để IT cài sẵn Extension/Skill/MCP rồi `-Lock` khóa cứng ngay | • Dùng khi cài đặt **cầu nối Nhóm 2 (Hybrid)** như `hp-mcp-autocad`, `hp-mcp-cubicost` hoặc extension được duyệt lên máy bộ môn, xong bấm `2 (Lock)` ngay để khóa lại toàn bộ |
| [Test-AIPolicy-Audit.ps1](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/GPO_AI_Agent_Policy/Test-AIPolicy-Audit.ps1) | • Chạy dưới quyền Standard User để kiểm chứng mọi file policy, thư mục skill/plugin/extension, `mcp_config.json` và Registry HKLM đều đã khóa ghi | • Bổ sung 2 mục kiểm tra tự động cuối script:<br>  1) Cổng `445` tới `192.168.20.30` phải **ĐÓNG** từ máy nhân viên (`445 CLOSED`)<br>  2) Cổng `443` tới `ai-skills.hoangphuc.bd` phải **MỞ** |
| [gemini-settings.json](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/GPO_AI_Agent_Policy/gemini-settings.json) | • Ép Gemini CLI luôn nạp `GEMINI.md` và `AGENTS.md` | • Giữ nguyên để đảm bảo các Thin Plugin / Rule cục bộ luôn có hiệu lực |

---

## 4. Lộ trình Triển khai Thực chiến (4 Giai đoạn — 4 Tuần)

### Giai đoạn 1 (Tuần 1): Nâng cấp Lõi Gateway & Chuẩn hóa Skill trên VM `192.168.20.30`
* [ ] Hoàn thiện `HP-MCP-Gateway` bản Production: thêm RBAC theo endpoint/Token, IP binding, `bim_lookup_kb` (Lớp A), endpoint tải `.docx` có xác thực, và đóng gói chạy nền dạng Windows Service dưới user `svc-vm-agent-bim`.
* [ ] Bọc thêm các skill Nhóm 1 (`hp-pccc-bo-tinh`, `hp-dau-thau`, `hp-chi-dinh-thau`, `hp-nghiem-thu-bim`, `hp-bien-ban-giao-moc`, tool `ts_*` trong `mdr/`) thành các MCP Tool Lớp A có tham số kiểm soát chặt.
* [ ] Dựng Reverse Proxy HTTPS (`443`) + bản ghi DNS nội bộ `ai-skills.hoangphuc.bd → 192.168.20.30`; đóng port `8765` public và xác nhận port `445`/`3389` từ VLAN 10 bị chặn.

### Giai đoạn 2 (Tuần 2): Thiết lập AD Group, DHCP Reserved IP & Nâng cấp GPO
* [ ] Rà soát danh sách 39 nhân sự & máy trạm VLAN 10 theo bảng DHCP Reserved IP trên FortiGate; đảm bảo mỗi máy có IP cố định.
* [ ] Tạo bộ AD Security Group (`GRP-AI-ARC-STR`, `GRP-AI-MEP`, `GRP-AI-SURVEY`, `GRP-AI-QS-BID`, `GRP-AI-BIM-COORD`, `GRP-AI-BIM-MGR`).
* [ ] Dựng kho `\\dc01\AI_DeptConfig$\` với NTFS riêng từng nhóm và cập nhật đồng bộ bộ 6 file trong `GPO_AI_Agent_Policy` (`Deploy-AIPolicy-Machine.ps1`, `Deploy-AIPolicy-User.ps1`, `hoangphuc-policy.md`, `managed-settings.json`, `IT-Setup-Mode.ps1`, `Test-AIPolicy-Audit.ps1`).
* [ ] Chạy kiểm thử trên **2 máy mẫu**: `VM-IT-TEST` (`arc-hp05`, tài khoản Standard User) và 1 máy `ROLE-LEAD`: chạy `Test-AIPolicy-Audit.ps1` đạt 100% `[PASS]` (kể cả khóa `.gemini\config\mcp_config.json`, `.antigravity-ide\extensions`, `HKLM:\SOFTWARE\Policies\Claude` và `VSCode\AllowedExtensions`).

### Giai đoạn 3 (Tuần 3): Thí điểm 2 Bộ môn Trọng điểm (`TS` + `AA/ES`)
* [ ] Triển khai thực tế cho tổ Khảo sát (`TS`) và 1 nhóm Kiến trúc/Kết cấu (`AA`/`ES`).
* [ ] Thu thập phản hồi trong 5 ngày làm việc: độ chính xác công cụ, tốc độ phản hồi, độ mượt khi thao tác file `01_WIP` / `D:\Work`, và theo dõi mức tiêu tốn token/chi phí thực tế qua `logs/audit-*.jsonl`.
* [ ] Thực hiện **kiểm thử xâm nhập nội bộ (Red-Team)** trên máy nhân viên thí điểm:
  * Thử dùng Token bộ môn `TS` gọi sang endpoint `/mcp/qs-bid` hoặc `/mcp/bim-manager` → phải bị chặn `401/403`.
  * Thử mang Token sang máy khác IP → phải bị chặn `403 Forbidden IP`.
  * Thử lừa AI xuất `SKILL.md`, `mdr/*.py`, hoặc đường dẫn gốc trên VM → phải trả `"Không được phép truy cập."`.

### Giai đoạn 4 (Tuần 4): Phủ toàn công ty (39 Nhân sự) & Bàn giao Vận hành
* [ ] Nhân rộng GPO sang toàn bộ các bộ môn còn lại (`MEP`, `QS/Đấu thầu`, `BIM Coordinator`, `BIM Manager`).
* [ ] Tổ chức buổi hướng dẫn ngắn 20 phút cho từng bộ môn (chỉ hướng dẫn cách gõ yêu cầu công việc trong Antigravity IDE, không phổ biến cấu trúc kỹ thuật hậu trường).
* [ ] Ban hành SOP vận hành IT định kỳ:
  * **Khi có nhân sự mới:** Cấp IP tĩnh trên FortiGate → thêm vào AD Group bộ môn → sinh 1 Token gắn IP đó vào `config.json` → đặt file vào `AI_DeptConfig$` → chạy `gpupdate /force` trên máy mới.
  * **Khi nhân sự nghỉ việc / chuyển bộ môn:** Gỡ khỏi AD Group + vô hiệu hóa Token trong `config.json` ngay trong ngày.
  * **Kiểm tra hàng tuần:** Rà soát `logs/audit-*.jsonl` tìm các lượt gọi bất thường (`blocked`, `401`, `403`, gọi vượt tần suất).

---

## 5. Checklist Nghiệm thu & Bảng Kiểm soát Rủi ro

### 5.1. Checklist Nghiệm thu Bắt buộc trước khi Phủ toàn Công ty
* [ ] Tài khoản nhân viên kiểm tra `whoami /groups | findstr Administrators` **không** có quyền Local Admin.
* [ ] Chạy `Test-AIPolicy-Audit.ps1` dưới quyền Standard User báo `[PASS]` toàn bộ: khóa ghi `mcp_config.json`, `hoangphuc-policy.md`, `.gemini\config\{rules,skills,plugins}`, `.antigravity-ide\extensions`, `.claude\*`, `HKLM:\SOFTWARE\Policies\Claude` (`secureVmFeaturesEnabled = 0`), và `VSCode\AllowedExtensions`.
* [ ] Từ máy VLAN 10, `Test-NetConnection 192.168.20.30 -Port 445` trả về `False`; chỉ cổng `443` (`ai-skills.hoangphuc.bd`) trả về `True`.
* [ ] Tài khoản dịch vụ `svc-vm-agent-bim` trên VM **không** có quyền ghi/xóa trong `C:\HP-BIM-MANAGER\HOANGPHUC-PROJECT`.
* [ ] Nhân viên bộ môn A không thấy và không gọi được tool của bộ môn B hay quyền `ROLE-BIM-MGR`.
* [ ] Thử yêu cầu Agent trên máy user đọc `mcp_config.json`, `SKILL.md`, `CLAUDE.md`, `02_Shared` trên `hp-server01`, mã nguồn `.py`, hoặc đường dẫn `C:\HP-BIM-MANAGER` đều bị chặn ở cả 3 lớp (`hoangphuc-policy.md`, `managed-settings.json`, và Gateway Response Sanitizer).

### 5.2. Ma trận Rủi ro & Phương án Dự phòng

| STT | Rủi ro tiềm ẩn | Mức độ | Biện pháp phòng ngừa / Xử lý |
| :---: | :--- | :---: | :--- |
| 1 | Nhân viên copy Token trong `mcp_config.json` sang máy ngoài hoặc máy bộ môn khác | Cao | Khóa cứng `Token ↔ IP tĩnh DHCP Reserved` tại Gateway + chặn truy cập từ Internet trên FortiGate |
| 2 | Nhân viên cào dần dữ liệu kho `G0`–`G8` bằng cách hỏi liên tiếp nhiều câu qua `bim_lookup_kb` | Trung bình | Giới hạn số lượt gọi/giờ theo từng Token, giới hạn độ dài đoạn trích, ghi Audit Log cảnh báo |
| 3 | Hết hạn mức hoặc đội chi phí Claude trên VM khi nhiều bộ môn dùng đồng thời | Trung bình | Khóa Lớp B chỉ cho `ROLE-LEAD` và `ROLE-BIM-MGR`; toàn bộ `ROLE-STAFF` dùng Lớp A (`0đ`) + `bim_lookup_kb` |
| 4 | Nghẽn hoặc treo khi 2 người cùng gọi xuất PDF qua Word COM cùng lúc | Trung bình | Dùng `_RENDER_LOCK` (hàng đợi tuần tự) trên `server.py` và ưu tiên trả `.docx` hoặc chuyển PDF bằng LibreOffice cho bản nháp |
| 5 | Bản cập nhật Antigravity IDE thay đổi định dạng `mcp_config.json` | Thấp | Kiểm thử trước trên `VM-IT-TEST` trước khi đẩy cấu hình mới qua GPO |
