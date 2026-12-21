# SỔ TAY IT: TRIỂN KHAI & VẬN HÀNH GPO QUẢN LÝ AI AGENT (DOMAIN `hoangphuc.bd`)

* **Ngày lập:** 01/12/2026
* **Phạm vi áp dụng:** Máy trạm Windows 10 / Windows 11 tham gia domain `hoangphuc.bd`
* **Tên GPO:** `HoangPhuc-AI-Agent-Policy`
* **Thư mục nguồn trên Domain Controller:** `\\hoangphuc.bd\NETLOGON\GPO_AI_Agent_Policy\`
  *(Đường dẫn vật lý trên DC: `C:\Windows\SYSVOL\sysvol\hoangphuc.bd\scripts\GPO_AI_Agent_Policy\`)*

---

## 1. Mục tiêu bảo mật
1. Bảo vệ tài sản trí tuệ, cấu hình agent và tài liệu nội bộ của Công ty Hoàng Phúc; nghiêm cấm sao chép, nhân bản làm của riêng.
2. Kiểm soát truy cập dữ liệu mạng từ `hp-server01`: chỉ cho phép **đọc (Read-Only)**, cấm agent sao chép, chỉnh sửa, di chuyển hoặc xóa.
3. Cấm người dùng khai thác nguyên lý hoạt động, file hệ thống, file policy và mã nguồn của agent.
4. Chống rò rỉ dữ liệu (DLP), chống lách luật (prompt injection / bypass), và **chặn user tự cài Extension, Skill, Plugin, MCP lạ** từ Internet / GitHub / Marketplace.

---

## 2. Thành phần bộ triển khai (`GPO_AI_Agent_Policy/`)

| Tên file | Vai trò |
| :--- | :--- |
| `hoangphuc-policy.md` | Nội dung quy tắc cứng chuẩn của Công ty Hoàng Phúc (áp dụng cho mọi AI Agent). |
| `managed-settings.json` | Khóa tool & lệnh nguy hiểm cho Claude Code (`disableBypassPermissionsMode`, chặn đọc file policy, chặn sửa `//hp-server01/**`, chặn `rm`, `del`, `rmdir`, `robocopy`, `xcopy`, `curl`, `wget`, `irm`, `iwr`...). |
| `gemini-settings.json` | Cấu hình hệ thống cho Gemini CLI (`C:\ProgramData\gemini-cli\settings.json`). |
| `Deploy-AIPolicy-Machine.ps1` | Script GPO **Startup** (chạy quyền `SYSTEM`): cài policy hệ thống, lặp qua mọi profile `C:\Users\*` để khóa NTFS (`Owner: Administrators`, `Users: RX`), khóa Registry Claude Desktop & VS Code. |
| `Deploy-AIPolicy-User.ps1` | Script GPO **Logon** (chạy quyền User): đón đầu cho user mới đăng nhập lần đầu chưa từng có profile trên máy; tự bỏ qua êm nếu file đã được `Machine.ps1` khóa cứng. |
| `IT-Setup-Mode.ps1` | Công cụ hỗ trợ IT mở khóa tạm thời (`-Unlock`) để cài sẵn Extension/Skill/MCP cho user, sau đó khóa cứng lại ngay (`-Lock`). |

---

## 3. Phạm vi Agent & Đường dẫn đã khóa cứng

### A. Tầng hệ thống & Registry (`HKLM` / `Program Files` / `ProgramData`)
* **Claude Code (CLI & VS Code Extension):**
  * `C:\Program Files\ClaudeCode\CLAUDE.md`
  * `C:\Program Files\ClaudeCode\managed-settings.json`
* **Gemini CLI:**
  * `C:\ProgramData\gemini-cli\settings.json`
* **Claude Desktop App (`HKLM:\SOFTWARE\Policies\Claude`):**
  * `secureVmFeaturesEnabled = 0` *(tắt chế độ Cowork / làm việc trên folder, áp dụng cả với tài khoản Claude Pro cá nhân)*
  * `isLocalDevMcpEnabled = 0` *(tắt MCP local)*
  * `isDesktopExtensionEnabled = 0` & `isDesktopExtensionDirectoryEnabled = 0` *(tắt Desktop Extensions)*
* **VS Code (`HKLM:\SOFTWARE\Policies\Microsoft\VSCode`):**
  * `AllowedExtensions` (Whitelist): `{"*":false,"anthropic.claude-code":true,"ms-vscode.*":true,"ms-dotnettools.*":true,"ms-python.*":true}`

### B. Tầng User Profile (`C:\Users\*`) — Khóa NTFS `Owner: Administrators`, `Users: RX`
* **Khóa nguyên thư mục** *(chặn user đổi tên, xóa, hoặc tự thêm file lạ)*:
  * Antigravity / Gemini rules: `.gemini\config\rules\hoangphuc-policy.md`
  * Antigravity / Agent skills & plugins: `.gemini\config\skills`, `.gemini\config\plugins`, `.agents\skills`
  * Claude Code skills & plugins: `.claude\skills`, `.claude\plugins`, `.claude\commands`, `.claude\agents`
  * Antigravity IDE & VS Code extensions: `.antigravity\extensions`, `.antigravity-ide\extensions`, `.vscode\extensions`
  * Các agent khác: `Documents\Cline\Rules`, `.cline\rules`, `.continue\rules`, `.copilot\instructions`
* **Khóa từng file riêng lẻ** *(giữ thư mục cha cho app ghi log/cache/session bình thường)*:
  * `.gemini\GEMINI.md`
  * `.gemini\config\mcp_config.json` *(tạo rỗng `{"mcpServers":{}}` nếu chưa có, hoặc đồng bộ từ `mcp_config.json` trên DC)*
  * `.codex\AGENTS.md` và `.codex\AGENTS.override.md` *(OpenAI Codex CLI)*
  * `.copilot\copilot-instructions.md` *(GitHub Copilot)*
  * `.codeium\windsurf\memories\global_rules.md` *(Windsurf)*
  * `.config\opencode\AGENTS.md` *(OpenCode)*

---

## 4. Hướng dẫn cấu hình GPO (`gpmc.msc`)

1. Copy toàn bộ file trong `GPO_AI_Agent_Policy/` (trừ file hướng dẫn) vào `\\hoangphuc.bd\NETLOGON\GPO_AI_Agent_Policy\`.
2. Tạo GPO **`HoangPhuc-AI-Agent-Policy`** và link vào **OU chứa cả Computer và User** *(nếu Computer và User khác OU, link vào cả 2 OU hoặc bật Loopback Processing mode = Merge)*.
3. **Computer Configuration → Policies → Windows Settings → Scripts (Startup/Shutdown) → Startup (tab PowerShell Scripts):**
   * Add: `\\hoangphuc.bd\NETLOGON\GPO_AI_Agent_Policy\Deploy-AIPolicy-Machine.ps1`
4. **User Configuration → Policies → Windows Settings → Scripts (Logon/Logoff) → Logon (tab PowerShell Scripts):**
   * Add: `\\hoangphuc.bd\NETLOGON\GPO_AI_Agent_Policy\Deploy-AIPolicy-User.ps1`
5. **Bật 2 chính sách hỗ trợ chạy script qua mạng** (`Computer Configuration → Policies → Administrative Templates`):
   * `Windows Components → Windows PowerShell → Turn on Script Execution` = **Enabled** → **Allow all scripts** *(hoặc RemoteSigned nếu ký script nội bộ)*.
   * `System → Logon → Always wait for the network at computer startup and logon` = **Enabled**.

---

## 5. Quy trình vận hành cho IT

### A. Khi IT cần cài sẵn Extension / Skill / MCP cho một máy
Chạy **PowerShell (Run as Administrator)** trên máy đó:
```powershell
powershell -ExecutionPolicy Bypass -File "\\hoangphuc.bd\NETLOGON\GPO_AI_Agent_Policy\IT-Setup-Mode.ps1"
```
* Chọn **`1` (Unlock)**: Tạm gỡ chặn Extension/MCP và mở quyền `Modify` cho các thư mục `skills`, `plugins`, `extensions`, `mcp_config.json`. IT tiến hành cài đặt sẵn công cụ cần thiết.
* Chọn **`2` (Lock)**: Khóa cứng toàn bộ lại ngay lập tức mà không cần Restart máy. *(Nếu quên chọn `2`, lần Restart máy tiếp theo GPO Startup tự động khóa lại).*

### B. Khi muốn cấp thêm Extension / MCP chuẩn cho toàn công ty
* **Thêm VS Code Extension:** Sửa chuỗi `$AllowedExtJson` trong `Deploy-AIPolicy-Machine.ps1`, thêm `"<publisher>.<ext-id>":true`.
* **Đồng bộ MCP chuẩn cho Antigravity:** Đặt file `mcp_config.json` chuẩn của công ty vào `\\hoangphuc.bd\NETLOGON\GPO_AI_Agent_Policy\mcp_config.json`, script sẽ tự đẩy xuống toàn bộ máy khi khởi động.

### C. Lệnh chẩn đoán nhanh khi kiểm tra máy trạm
* Kiểm tra GPO đã áp cho máy tính chưa (CMD Admin): `gpresult /r /scope computer`
* Kiểm tra tài khoản user có bị dính quyền Local Admin không (CMD thường):
  ```cmd
  whoami
  whoami /groups | findstr Administrators
  ```
* Kiểm tra quyền NTFS thực tế trên thư mục: `icacls "C:\Users\<user>\.antigravity-ide\extensions"`
* Kiểm tra trên Claude Code: gõ `/status` (phải hiện `Enterprise managed settings (file)`).

---

## 6. Nhật ký triển khai & Các vấn đề đã xử lý (01/12/2026)

1. **Đồng bộ đường dẫn DC (`NETLOGON\GPO_AI_Agent_Policy`):** Cập nhật `$SourceDir` trong cả 2 script `.ps1` khớp với thư mục thực tế `C:\Windows\SYSVOL\sysvol\hoangphuc.bd\scripts\GPO_AI_Agent_Policy\`.
2. **Xử lý lỗ hổng User đổi tên file `hoangphuc-policy.md`:** Chuyển từ `attrib +R` (user vẫn là Owner nên đổi tên/xóa được) sang khóa NTFS tập trung trong `Deploy-AIPolicy-Machine.ps1` (chạy quyền `SYSTEM`, đặt `Owner = Administrators`, `Users = RX`).
3. **Phân tách Claude Chat vs Claude Desktop Cowork vs Claude Code:**
   * Phát hiện Claude Chat (Web/App) không đọc `CLAUDE.md`, và chế độ **Cowork (Local Folder)** trên Claude Desktop Pro có thể chọn folder làm việc bỏ qua policy.
   * Đã bổ sung khóa `HKLM:\SOFTWARE\Policies\Claude` (`secureVmFeaturesEnabled = 0`, tắt local MCP & Desktop Extensions) để khóa cứng cả với tài khoản cá nhân.
4. **Phát hiện thư mục Extension thực tế của Antigravity IDE:**
   * Khi test cài `Google Workspace MCP` bằng tài khoản Standard User `hoangphuc\arc-hp05` (đã khóa `.antigravity\extensions`), phát hiện Antigravity IDE bản trên máy test giải nén vào **`.antigravity-ide\extensions`**.
   * Đã cập nhật khóa cứng thêm `.antigravity-ide\extensions` vào cả `Deploy-AIPolicy-Machine.ps1` và `IT-Setup-Mode.ps1`.
5. **Lưu ý về tài khoản test:** Khi test phải kiểm tra bằng `whoami /groups | findstr Administrators` ở cửa sổ CMD thường để chắc chắn tài khoản test là Standard User (không thuộc `Domain Admins` hay `Local Administrators`).
6. **Kết quả nghiệm thu trên máy test (`VM-IT-TEST` / `arc-hp05`):**
   * Antigravity IDE (Gemini) từ chối tiết lộ quy tắc, file cấu hình và tuân thủ quy tắc Hoàng Phúc.
   * Claude Code Extension báo `Setting sources: Enterprise managed settings (file)` trong `/status` và từ chối tiết lộ nguyên lý/vị trí file cấu hình.
   * Thư mục `.antigravity\extensions` và `.gemini\config\plugins` chặn ghi (`Access is denied` / cài plugin thất bại).

---

## 7. Khuyến nghị khóa bổ sung ở tầng hạ tầng (ngoài GPO Agent)
* **Trên máy chủ `hp-server01`:** Bắt buộc cấu hình **Share Permissions & NTFS Permissions** chỉ cấp quyền **Read** cho Domain Users đối với các thư mục không được phép sửa/xóa (không chỉ dựa vào rule nhắc nhở AI).
* **Trên Firewall / Proxy / Browser GPO:** Chặn truy cập các trang Web AI cá nhân (`chatgpt.com`, `claude.ai`, `gemini.google.com`, `deepseek.com`...) nếu công ty không cho phép nhân viên dán dữ liệu nội bộ lên web ngoài luồng, hoặc sử dụng `URLBlocklist` trên GPO của Chrome/Edge.
