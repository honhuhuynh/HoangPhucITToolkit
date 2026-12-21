# KẾ HOẠCH TRIỂN KHAI AGENT AI PHÂN QUYỀN THEO VAI TRÒ VÀ BỘ MÔN — CÔNG TY TNHH MTV HOÀNG PHÚC

| Mục | Nội dung |
|---|---|
| Mã tài liệu | [CẦN BM] cấp mã theo sổ đăng ký tài liệu HP-BIM-G0-REG-003 |
| Phiên bản | 2.1 — Dự thảo, sửa bản 2.0 cùng ngày |
| Ngày lập | 10/12/2026 |
| Người phê duyệt | BIM Manager Chiến lược |
| Đơn vị thực hiện | Bộ phận IT; BIM Coordinator phối hợp phần nghiệp vụ |
| Phạm vi | Nhân sự các bộ môn trên miền `hoangphuc.bd` (VLAN 10) dùng Antigravity IDE kết nối hạ tầng agent trên VM `HP-Revit-01` (`192.168.20.30`, VLAN 20) |

Các chỗ đánh dấu **[CẦN BM]** là quyết định BIM Manager Chiến lược phải chốt trước khi chuyển sang giai đoạn kế tiếp. Danh sách tổng hợp ở Mục 10.

## Thay đổi so với bản 2.0

| Số | Mục | Nội dung sửa | Lý do |
|---|---|---|---|
| S1 | 3, 7.1 | Thêm yêu cầu thời gian phản hồi trọn vòng và mốc so sánh với agent trên VM | Thí điểm ngày 10/12/2026: lệnh kiểm tên tệp qua Gateway mất hơn 8 phút, cùng câu hỏi trên VM có trả lời trong vài giây (Mục 3) |
| S2 | 4.3 | Thêm cột **Lớp**, **Đầu vào**, **Đợt** cho từng công cụ; ghi rõ tệp mã lệnh nguồn | Bản 2.0 cấp cho LEAD các công cụ cần mô hình ngôn ngữ trong khi LEAD không có Lớp B |
| S3 | 2, 5.1 | **Bỏ Lớp B khỏi Gateway ở đợt 1.** COORD, MANAGER dùng Lớp B ở chế độ V | Hai hồ sơ này đã có chế độ V; giữ Lớp B trên Gateway làm tăng rủi ro R2, chi phí và độ trễ mà không thêm năng lực |
| S4 | 5.2 | Phân phối `mcp_config.json` bằng tệp mã lệnh **đăng nhập** thay cho tệp mã lệnh khởi động | Tệp mã lệnh khởi động chạy bằng tài khoản máy, chưa biết người dùng nào đăng nhập, và không đọc được thư mục chỉ cấp cho người dùng |
| S5 | 5.1 (G7) | Công cụ chế độ R chỉ nhận văn bản (danh sách tên tệp, nội dung md); trả tệp bằng đường dẫn tải có xác thực; chưa nhận tệp nhị phân ở đợt 1 | Antigravity muốn gửi tệp thì mô hình phải tự sinh chuỗi base64 trong lời gọi công cụ; tệp 2 MB tương đương khoảng 700.000 token |
| S6 | 3.3 | Bổ sung điều kiện giấy phép, tài khoản Claude và rủi ro mã nguồn ở chế độ V | Bản 2.0 chưa tính |
| S7 | 4.5, 5.1 (G2) | Loại dữ liệu cá nhân khỏi kho phát hành kể cả khi văn bản đã ban hành; tệp kê đồng bộ phải kê đủ phụ thuộc | HP-BIM-G0-REG-006 đã ban hành nhưng chứa dữ liệu cá nhân; các tệp mã lệnh trong `mdr/` có phụ thuộc kèm theo |
| S8 | 2 (NT5), 10 (Q7) | Rủi ro dịch vụ đám mây áp dụng cho cả chiều gửi lên | Agent trên máy trạm đọc hồ sơ CDE thì nội dung đã đi vào mô hình của Antigravity, chưa cần qua Gateway |

---

## 1. Mục tiêu

1. **Đúng vai trò, đúng bộ môn, đúng công cụ.** Mỗi nhân sự mở Antigravity IDE chỉ thấy và gọi được bộ công cụ của bộ môn và cấp vai trò của mình, khớp với nhóm quyền domain đang áp cho CDE.
2. **Bảo vệ đúng tài sản cần bảo vệ.** Mã nguồn công cụ, quy trình lời nhắc của kỹ năng, bản dự thảo chưa ban hành, dữ liệu nhân sự, đơn giá và hồ sơ pháp lý chủ đầu tư nằm trên VM, không phân phối xuống máy trạm. Tiêu chuẩn đã ban hành **không cần giấu**: nhân sự được đọc toàn văn.
3. **Agent chuẩn bị, con người phê duyệt.** Agent không tự chuyển mã trạng thái, không tự đưa hồ sơ qua cổng. Các cổng T2, T3, T7 giữ nguyên theo HP-BIM-G6-PRO-004 phiên bản 1.4 (QĐ 185/2026/QĐ-HPC Điều 3).
4. **Nhanh và tiết kiệm.** Công cụ chế độ R chạy tệp mã lệnh trên VM (Lớp A), không tốn chi phí mô hình ngôn ngữ, phản hồi trong vài giây. Phần diễn đạt dùng hạn mức Antigravity của máy trạm.
5. **Quản trị tập trung, có kiểm toán.** Cấp mới, nâng cấp, thu hồi quyền thực hiện bằng nhóm AD. Mọi lượt gọi được ghi nhật ký: ai gọi, công cụ gì, lúc nào, từ IP nào.

## 2. Nguyên tắc kiến trúc

| Số | Nguyên tắc | Hệ quả thiết kế |
|---|---|---|
| NT1 | **Ranh giới cứng chỉ gồm: Gateway, NTFS, tường lửa.** Quy tắc trong `GEMINI.md`, `hoangphuc-policy.md` là lời dặn cho mô hình, không phải ranh giới bảo mật. | Mọi yêu cầu "cấm" phải được thực thi ở Gateway, NTFS hoặc FortiGate. Quy tắc phía máy trạm chỉ để agent cư xử đúng. |
| NT2 | **Danh tính là tài khoản domain của người dùng**, không phải máy. | Token cấp theo người. Gateway kiểm nhóm AD của người đó ở mỗi lượt gọi. Gỡ nhóm AD là mất quyền ngay. |
| NT3 | **Gateway không đọc CDE thay người dùng.** | Agent trên máy trạm đọc tệp bằng quyền NTFS của chính người dùng rồi gửi nội dung lên Gateway. Hồ sơ của dự án hoặc bộ môn mà người dùng không có quyền thì agent cũng không đọc được. |
| NT4 | **Tài khoản dịch vụ Gateway không phải quản trị**, chỉ đọc một kho phát hành đã chọn lọc. | Gateway dù bị lừa cũng không đọc được bộ nhớ agent, tệp quản trị IT, ổ mạng. |
| NT5 | **Dữ liệu mật không đi qua Antigravity, theo cả hai chiều.** Antigravity đang dùng tài khoản mail cá nhân do IT quản lý. Nội dung agent máy trạm đọc từ CDE và nội dung Gateway trả về đều đi qua dịch vụ đám mây ngoài công ty. | Dữ liệu mức "Mật" chỉ xử lý ở chế độ V. Công cụ chế độ R chỉ trả kết luận (đạt / không đạt, danh sách lỗi) hoặc văn bản đã ban hành. |
| NT6 | **Dùng lại hệ sinh thái đã có**: nhóm AD của CDE, bản đồ quyền AP-QUYEN, bộ GPO `HoangPhuc-AI-Agent-Policy`, Gateway thí điểm, tệp mã lệnh trong `.claude/commands/scripts/` và `mdr/`. | Không dựng nhóm AD mới khi nhóm hiện có đã đúng phạm vi. Không viết lại logic nghiệp vụ đã có tệp mã lệnh. |
| NT7 | **Gateway chỉ làm việc tất định ở đợt 1.** Công cụ nào cần mô hình ngôn ngữ thì chạy ở chế độ V, không qua Gateway. | Gateway không gọi `claude`; không có rủi ro lời nhắc bị lừa trên Gateway; thời gian phản hồi đo được và ổn định. |

## 3. Bài học từ thí điểm ngày 10/12/2026

### 3.1. Số liệu

Nhật ký `C:\HP-MCP-Gateway\logs\audit-2026-12-10.jsonl` (máy IT `192.168.10.37`):

| Công cụ thí điểm | Loại | Thời gian chạy trên VM | Kết quả |
|---|---|---|---|
| `bim_validate_markdown` | Lớp A, tệp mã lệnh | 0,1 giây | Đạt |
| `bim_render_and_validate_docx` | Lớp A, tệp mã lệnh | 1,4 giây | Đạt |
| `bim_manager_ask` (tra cứu) | Lớp B, `claude -p` | 56–111 giây | Có trả lời |
| `bim_manager_ask` (kiểm tên tệp) | Lớp B, `claude -p` | 187 giây | Quá thời gian chờ |
| `bim_manager_start_job` (kiểm tên tệp, chạy lại) | Lớp B, `claude -p` | 178 giây | Có trả lời |

Tổng thời gian người dùng chờ trên Antigravity: hơn 8 phút, gồm hai lượt Lớp B, thời gian agent máy trạm tự quét thư mục và các vòng chờ định kỳ.

### 3.2. Nguyên nhân

1. **Kiểm tên tệp đã có tệp mã lệnh nhưng Gateway thí điểm chưa đóng gói nó.** Lệnh `/mdr-check` gọi `.claude/commands/scripts/mdr_check_naming.py` (thư viện chuẩn Python, bộ mã đọc từ `bo_ma_STD-002.json`). Gateway thí điểm chỉ có hai công cụ Lớp A nên agent máy trạm phải chuyển yêu cầu sang Lớp B.
2. **Lớp B thí điểm bị cấm chạy tệp mã lệnh.** `claude -p` được giới hạn `Read, Grep, Glob`, không có `Bash`, nên không chạy được `mdr_check_naming.py`. Mô hình phải tự đọc bộ mã rồi so từng tên, vừa chậm vừa không bảo đảm khớp kết quả công cụ chuẩn.
3. **Mỗi lượt Lớp B khởi động lại từ đầu.** Trên VM, phiên agent đang mở đã nạp sẵn ngữ cảnh. Qua Gateway, mỗi lượt `claude -p` phải nạp lại `CLAUDE.md`, `SKILL.md` và tự tìm tài liệu.
4. **Agent máy trạm làm thừa việc.** Agent tự quét siêu dữ liệu và mã băm thư mục, đặt vòng chờ một phút giữa các lần hỏi kết quả.

### 3.3. Kết luận dùng cho kế hoạch

- Công cụ chế độ R phải là Lớp A (S2, NT7). Không có công cụ nào ở chế độ R phụ thuộc mô hình ngôn ngữ trên VM.
- Mô tả công cụ trên Gateway phải ghi rõ đầu vào là **danh sách tên tệp**, để agent máy trạm không quét mã băm hay nội dung tệp.
- Lớp B dùng ở chế độ V, nơi phiên agent đã nạp sẵn ngữ cảnh và chạy được tệp mã lệnh.

## 4. Kiến trúc tổng thể

### 4.1. Hai vùng

```text
[MÁY TRẠM — VLAN 10]                              [VM HP-Revit-01 — 192.168.20.30]
 Antigravity IDE + Gemini CLI                       Reverse proxy HTTPS :443  (ai-skills.hoangphuc.bd)
  • Chạy bằng tài khoản domain của người dùng           │
  • Đọc/ghi CDE theo NTFS của chính người dùng          ▼
  • mcp_config.json: URL + token CỦA NGƯỜI ĐÓ        HP-MCP-Gateway  (tài khoản dịch vụ riêng, không admin)
    (tệp mã lệnh đăng nhập chép xuống)                • Token xác định người dùng; kiểm nhóm AD (bộ đệm 5 phút)
  • Quy tắc GEMINI.md + hoangphuc-policy.md           • Hồ sơ công cụ theo nhóm (Mục 5)
  • Cầu nối cục bộ (AutoCAD) khi được cấp             • Chỉ Lớp A (tệp mã lệnh), không gọi claude
          │  HTTPS :443 duy nhất                       • Đọc: kho phát hành chọn lọc (chỉ đọc)
          └──────────────────────────────────────>    • Ghi: jobs\, logs\
                                                    Chế độ V: đăng nhập từ xa bằng tài khoản domain cá nhân
                                                     (BIM Manager, BIM Coordinator, nhóm QS) — có Lớp B
```

### 4.2. Ba chế độ làm việc

| Chế độ | Mô tả | Áp dụng | Vì sao |
|---|---|---|---|
| **R — Gọi từ xa** | Antigravity trên máy trạm gọi công cụ Lớp A trên Gateway qua HTTPS | Thiết kế, Modeler, Chủ trì bộ môn của AA, AD, CD, LDS, ES, EE, EC, EM, EP, EF, TS, GS | Số người đông, tác vụ là kiểm tra, tra cứu, xuất văn bản Nhóm B |
| **H — Lai** | Như R, cộng một cầu nối cục bộ thao tác phần mềm đang mở trên máy trạm (AutoCAD) | Máy được IT cài cầu nối theo đề nghị của Chủ trì bộ môn | Phần mềm đồ họa chạy ở máy trạm; luật kiểm tra vẫn nằm trên VM |
| **V — Trên VM** | Người dùng đăng nhập từ xa vào VM bằng tài khoản domain của mình, làm việc trong thư mục riêng, dùng agent có Lớp B | BIM Manager, BIM Coordinator; nhóm QS theo quyết định BIM Manager Chiến lược ngày 19/11/2026 | Tác vụ cần mô hình ngôn ngữ, đọc mô hình trung tâm, dữ liệu mật, ký số, Excel trực tiếp, tệp lớn (IFC); quyền NTFS của chính người đó là ranh giới |

### 4.3. Điều kiện của chế độ V

| Số | Điều kiện | Việc cần làm |
|---|---|---|
| V1 | **Giấy phép đăng nhập từ xa nhiều phiên** | IT xác định phiên bản Windows của VM. Windows Server không có vai trò RDS chỉ cho 2 phiên quản trị; nhiều người dùng cùng lúc cần vai trò RDS Session Host và RDS CAL theo người dùng. Nếu VM là Windows 10/11 thì chỉ được 1 phiên, không đáp ứng chế độ V cho nhóm. [CẦN BM] Q12 |
| V2 | **Tài khoản Claude cho từng người** | Mỗi tài khoản domain ở chế độ V cần đăng nhập Claude riêng hoặc dùng chung khóa API của công ty, có trần chi phí theo người. [CẦN BM] Q12 |
| V3 | **Mã nguồn hiển thị cho người dùng chế độ V** | Người dùng chạy được công cụ thì phải có quyền đọc tệp mã lệnh của công cụ đó. Với QS (11 công cụ trong `C:\HP-QS-AGENT`), mã nguồn 11 công cụ này hiển thị cho nhóm QS. [CẦN BM] Q11 chấp nhận rủi ro |
| V4 | **Không đọc chéo** | NTFS: mỗi người chỉ đọc, ghi thư mục riêng; không ai ngoài BIM Manager và IT đọc `C:\HP-BIM-MANAGER`; tài khoản QS không đọc `C:\HP-MCP-Gateway` |
| V5 | **Tài nguyên VM** | VM đồng thời chạy Revit, agent BIM Manager, Gateway và các phiên chế độ V. Theo dõi CPU, RAM trong 2 tuần đầu; đặt giới hạn số phiên đồng thời |

## 5. Phân quyền theo vai trò và bộ môn

### 5.1. Cấp vai trò ánh xạ vào nhóm AD hiện có

Các nhóm dưới đây là nhóm đang áp cho CDE (IT đối chiếu ngày 10/12/2026; số thành viên chỉ để tham khảo, do có cả tài khoản mã cũ lẫn mã mới).

| Cấp vai trò HP | Nhóm AD hiện có | Hồ sơ agent | Lớp A (chế độ R) | Lớp B | Chế độ |
|---|---|---|---|---|---|
| Thiết kế / Modeler | `HP-BIMModeler-ARC`, `-STR`, `-MEP`, `-QS` | `STAFF-<cụm>` | Công cụ kiểm tra, tra cứu của bộ môn | Không | R, H |
| Chủ trì bộ môn (cổng T2) | `HP-BIMLeader-ARC`, `-STR`, `-MEP`, `-QS` | `LEAD-<cụm>` | Như STAFF, thêm kiểm IFC nhỏ, dự kiến PCCC | Không ở đợt 1; [CẦN BM] Q4 | R, H |
| BIM Coordinator (cổng T3) | `HP-BIMCoordinator` | `COORD` | Toàn bộ công cụ Lớp A | Có, ở chế độ V, trần chi phí ngày | R, V |
| BIM Manager (Vận hành, Chiến lược; cổng T7) | `HP-BIMManager` | `MANAGER` | Toàn bộ công cụ Lớp A | Có, ở chế độ V | R, V |
| IT quản trị | `HP-Administrator` | `IT-ADMIN` | Quản trị Gateway, đọc nhật ký; không có công cụ nghiệp vụ | Không | V |

Ghi chú:
- Đội Quy hoạch tổng mặt bằng (`HP-BIM-ARC-QH`) dùng hồ sơ `LEAD-ARC`, khớp phạm vi ghi đã có ở `01_AA`, `04_CD`, `05_LDS`, `06_ZZ`.
- Trợ lý đối ngoại (đặt mã A1/A2 ở cổng T7) và Giám đốc không cần hồ sơ agent ở đợt này.
- Nhóm `HP-USER-*` là nhóm cũ, **không dùng** để phân quyền agent.

### 5.2. Cụm bộ môn ánh xạ vào nhóm AD

| Cụm | Bộ môn (mã ISO) | Nhóm AD cha (lồng Leader + Modeler) | Ghi chú |
|---|---|---|---|
| ARC | AA, AD, CD, LDS | `HP-BIM-ARC` | Khớp vùng ghi của Leader-ARC trong CDE |
| STR | ES | `HP-BIM-STR` | |
| MEP | EE, EC, EM, EP, EF | `HP-BIM-MEP` | IT rà xem EC, EM đã có tài khoản trong nhóm chưa |
| QS | QS | `HP-BIM-QS` | Chế độ V theo quyết định 19/11/2026 (Mục 5.4) |
| TS/GS | TS, GS | Hiện nằm trong `HP-BIMLeader-QS` | [CẦN BM] Q2 tách nhóm `HP-AI-TS` hay giữ trong cụm QS. Đề xuất tách, vì công cụ khảo sát khác hẳn công cụ dự toán |

### 5.3. Danh mục công cụ theo hồ sơ

Công cụ được đóng gói từ tệp mã lệnh đã có. **Không viết logic nghiệp vụ mới.** Phần IT viết thêm chỉ là lớp bọc: nhận đầu vào văn bản, dựng tệp tạm trong `jobs\`, gọi tệp mã lệnh, trả kết quả.

Ký hiệu cột **Lớp**: A = tệp mã lệnh tất định, chạy được qua Gateway; B = cần mô hình ngôn ngữ, chỉ chế độ V. Cột **Đợt**: 1 = có ở đợt thí điểm; 2 = sau khi xong việc ghi ở cột ghi chú; V = chỉ chế độ V.

| Công cụ Gateway | Tệp mã lệnh nguồn | Lớp | Đầu vào | STAFF | LEAD | COORD | MANAGER | Trả về | Đợt | Ghi chú |
|---|---|:-:|---|:-:|:-:|:-:|:-:|---|:-:|---|
| `hp_kiem_ten_tep` | `.claude/commands/scripts/mdr_check_naming.py` + `bo_ma_STD-002.json` (STD-002 v3.37) | A | Danh sách tên tệp, kèm đường dẫn tương đối trong dự án nếu cần kiểm vùng CDE | ✓ | ✓ | ✓ | ✓ | Danh sách lỗi theo trường, dẫn chiếu điều khoản STD-002 | 1 | Gateway dựng tệp rỗng 0 byte theo tên trong `jobs\<mã lượt>\` rồi chạy công cụ với `--recursive`. Giai đoạn 0 kiểm kết quả khớp với chạy trên tệp thật (Mục 7, mục e) |
| `hp_kiem_van_phong` | `.claude/commands/scripts/validate_router.py` → `mdr/_pol013_compliance_validator.py`, `mdr/_pol013_docx_format_validator.py` | A | Nội dung md (≤ 200 KB) | ✓ | ✓ | ✓ | ✓ | Danh sách lỗi | 1 | Thí điểm đo được 0,1 giây |
| `hp_xuat_docx_nhom_b` | `.claude/commands/scripts/render_router.py` → `mdr/_render_chuan_hp_nhom_b.py` | A | Nội dung md (≤ 200 KB) | ✓ | ✓ | ✓ | ✓ | Đường dẫn tải .docx có xác thực, hết hạn 15 phút | 1 | Thí điểm đo được 1,4 giây. Không trả base64 |
| `hp_tra_tieu_chuan` | Kho tiêu chuẩn **đã ban hành** G0–G8 trong kho phát hành, phạm vi theo cụm | A | Mã tài liệu, số mục; hoặc từ khóa | ✓ | ✓ | ✓ | ✓ | Toàn văn mục được hỏi, kèm mã tài liệu, phiên bản, ngày hiệu lực | 1 | Cần bảng chỉ mục mã tài liệu → tệp → mục (lớp bọc, không phải logic nghiệp vụ). Loại tệp chứa dữ liệu cá nhân (Mục 5.5) |
| `hp_tra_tham_so_LOIN` | MAT-003 v3.0, MAT-007, STD-004 (ES), STD-005 (AA) | A | Mã cấu kiện, mức LOIN, cụm | ✓ | ✓ | ✓ | ✓ | Bảng tham số | 1 | Dùng chung bảng chỉ mục với `hp_tra_tieu_chuan` |
| `hp_tra_quy_chuan_truong_hoc` | `.claude/commands/scripts/phaply_tra_cuu.py` (`legal-registry.yaml`) | A | Từ khóa, số hiệu văn bản | ARC, QS | ARC, QS | ✓ | ✓ | Điều khoản trích nguyên văn, cảnh báo văn bản hết hiệu lực | 1 | |
| `hp_ts_kiem_binh_sai`, `hp_ts_binh_sai`, `hp_ts_kiem_ban_ve` | `mdr/ts_kiem_binh_sai.py`, `mdr/ts_binh_sai.py`, `mdr/ts_kiem_ban_ve_khao_sat.py` | A | Bảng số liệu dạng văn bản (CSV, TSV) | TS | TS | ✓ | ✓ | Kết quả kiểm, bảng bình sai | 1 | Bản vẽ DWG là tệp nhị phân, chưa nhận ở đợt 1 (Mục 6.1 G7) |
| `hp_kiem_ifc` | `.claude/commands/scripts/ifc_check.py` (ifcopenshell) | A | Tệp IFC | — | V | V | V | Kết quả 6 tiêu chí | V | Tệp IFC hàng chục đến hàng trăm MB, không gửi được qua lời gọi công cụ. Đợt 1: Chủ trì bộ môn nhờ COORD kiểm ở chế độ V. Đợt 2 xem xét điểm tải lên (Q10) |
| `hp_pccc_du_kien` | `skills/hp-pccc-bo-tinh/_tool/*.py` | A hoặc B | Bảng hạng mục dạng văn bản | MEP | MEP | ✓ | ✓ | Bản dự kiến thay đổi | 2 | Giai đoạn 0 xác minh phần nào chạy bằng tệp mã lệnh, phần nào cần mô hình đọc `SKILL.md`. Nếu cần mô hình thì chuyển chế độ V |
| `hp_pccc_ghi_chinh_thuc` | `hp-pccc-bo-tinh` (ghi ra tệp mới) | A hoặc B | Như trên | — | MEP | — | ✓ | Đường dẫn tải .xlsx | 2 | Như trên |
| `hp_giao_moc_du_thao` | `skills/hp-bien-ban-giao-moc` (`SKILL.md` 61 KB, 16 cổng kiểm; tệp mã lệnh cũ nằm ở `_luu-tru`) | B | — | — | V | V | V | Dự thảo biên bản | V | Quy trình nằm chủ yếu trong lời nhắc, cần mô hình. Chỉ chế độ V |
| `hp_nghiem_thu_m1` | `skills/hp-nghiem-thu-bim/_lib/*.py` (đọc IFC, đo sàn, phiếu xlsx) | A + B | Mô hình IFC | — | — | V | V | Phiếu CHK-020, dự thảo TMP-004 | V | Cần đọc mô hình, chỉ chế độ V |
| `hp_midp_tien_do` | `.claude/commands/scripts/midp_run.py` | A | Tệp MIDP + **thư mục CDE** | — | — | V | V | Báo cáo | V | Công cụ cần đọc thư mục CDE, trái NT3 nếu chạy qua Gateway. Chỉ chế độ V |
| `hp_cde_bao_cao` | `.claude/commands/scripts/cde_baocao.py` (`hp_data.db`) | A | Mã dự án, số ngày | — | Cụm mình | ✓ | ✓ | Báo cáo | 2 | Cơ sở dữ liệu chứa sự kiện CDE của mọi dự án, công cụ chỉ lọc theo dự án. Cần lớp bọc lọc theo cụm trước khi mở cho LEAD |
| Văn bản Nhóm A (`/qd`, `/congvan`), `/bep`, `/nv`, `/baocao`, `/phaply` | Các lệnh tương ứng | B | — | — | — | — | V | Dự thảo; người ký vẫn theo thẩm quyền | V | |
| `hp-dau-thau`, `hp-chi-dinh-thau`, `hp-lap-chu-truong-tieu-hoc` | Kỹ năng tương ứng | B | — | — | — | — | V | — | V | [CẦN BM] Q3 |

**Không phân phối qua Gateway:**
- `hp-excel-truc-tiep` điều khiển Excel đang mở trên máy của BIM Manager, nên chỉ dùng tại máy đó.
- `/lien-ket` ở bước thực thi ghi mô hình trung tâm (sau 17:00) do BIM Manager chạy ở chế độ V.
- Bộ `revit-*` (phát triển add-in) chỉ cho máy IT được chỉ định.
- `hp-mcp-cubicost` thuộc luồng QS, chế độ V.
- `hp-mcp-autocad` là cầu nối chế độ H: IT cài theo đề nghị, và nó không chứa luật kiểm tra của HP.

### 5.4. Luồng QS — giữ nguyên quyết định ngày 19/11/2026

Theo quyết định BIM Manager Chiến lược ngày 19/11/2026:
- QS dùng **mô hình 1**: đăng nhập từ xa vào VM bằng tài khoản domain của từng người, làm việc trong thư mục riêng `C:\HP-QS-AGENT`, chỉ gói 11 công cụ dự án và dự toán đã có.
- **QS không có quyền đấu thầu**: agent QS không chứa `hp-dau-thau`, `hp-chi-dinh-thau`.
- Hồ sơ QS từ WIP sang Shared do Chủ trì bộ môn đẩy ở cổng T2.
- Ranh giới cứng là NTFS. Không dùng managed settings áp toàn máy VM.

Kế hoạch này **không đưa QS vào chế độ R**. Còn tồn bốn việc:
- DEC-079 vẫn cấp quyền đọc, ghi `06_Procurement-Bidding` cho hai thành viên QS, cần quyết định thay thế và đính chính PRO-001.
- Thư mục `C:\HP-QS-AGENT` hiện **không có trên VM** (IT kiểm ngày 10/12/2026), cần tạo lại khi dựng luồng QS.
- Điều kiện V1, V2 (giấy phép nhiều phiên, tài khoản Claude) phải xong trước khi mở cho QS.
- Rủi ro V3 (mã nguồn 11 công cụ hiển thị cho QS) cần BIM Manager Chiến lược chấp nhận (Q11).

### 5.5. Phân loại dữ liệu và cách Gateway trả về

| Mức | Ví dụ | Chế độ R, H | Chế độ V |
|---|---|---|---|
| Công khai nội bộ | Tiêu chuẩn HP đã ban hành **không chứa dữ liệu cá nhân**, văn bản pháp luật công bố | Toàn văn | Toàn văn |
| Hạn chế | Hồ sơ dự án người dùng có quyền NTFS, kết quả kiểm | Người dùng tự gửi lên; Gateway trả đầy đủ cho chính người gửi. Lưu ý NT5: nội dung đã đi qua Antigravity | Theo NTFS của người dùng |
| Mật | Đơn giá, dự toán, hồ sơ thầu, hồ sơ pháp lý chủ đầu tư (`06_Phap-ly-CDT`) | **Không xử lý** | Theo NTFS của người dùng |
| Tuyệt mật | Dữ liệu cá nhân nhân sự (kể cả HP-BIM-G0-REG-006 và mọi văn bản đã ban hành có danh sách người, số chứng chỉ, số điện thoại), mật khẩu, tệp quản trị IT, mã nguồn `mdr/*.py`, `SKILL.md`, lời nhắc hệ thống, bộ nhớ agent, bản dự thảo chưa ban hành | **Không có trong kho phát hành.** Tài khoản dịch vụ không có quyền đọc | Chỉ BIM Manager và IT |

## 6. Yêu cầu kỹ thuật

### 6.1. Gateway bản vận hành (nâng từ bản thí điểm `server.py`)

| Số | Yêu cầu | Hiện trạng thí điểm | Việc cần làm |
|---|---|---|---|
| G1 | Tài khoản dịch vụ riêng, không admin, quyền "Log on as a service" | Chạy bằng `Administrator` | IT tạo tài khoản (tên do IT đặt). Quyền: Đọc `C:\HP-MCP-Gateway\kho-phat-hanh`; Sửa `jobs\`, `logs\`; không có quyền gì trên `C:\HP-BIM-MANAGER`, ổ `H:`, hồ sơ người dùng khác |
| G2 | Kho phát hành chọn lọc | Đọc thẳng toàn bộ kho dự án | Tệp mã lệnh đồng bộ hằng đêm chép sang `kho-phat-hanh` theo **tệp kê do BIM Manager duyệt**. Tệp kê ghi theo từng công cụ: tệp mã lệnh chính, **mọi tệp nó nhập hoặc đọc** (ví dụ `_render_chuan_hp_nhom_b.py` nhập `dat_tac_gia_hp`; `mdr_check_naming.py` đọc `bo_ma_STD-002.json`), mẫu Word, tiêu chuẩn đã ban hành. Sau mỗi lần đồng bộ chạy bộ tự kiểm từng công cụ; một công cụ không đạt thì giữ bản đêm trước. Không chép `SESSION_NOTES`, bộ nhớ, `.claude/skills/*/SKILL.md`, bản dự thảo, tệp chứa dữ liệu cá nhân |
| G3 | Token theo người + kiểm nhóm AD mỗi lượt | Token theo máy, chỉ có nhãn bộ môn | Bảng token: `{token_băm: sAMAccountName, ip_gắn}`. Mỗi lượt: tra nhóm AD (bộ đệm 5 phút), sau đó xác định hồ sơ, sau đó lọc `tools/list` và chặn `tools/call` ngoài hồ sơ |
| G4 | Lưu token dạng băm | Lưu nguyên văn trong `config.json` | Lưu SHA-256; so khớp bằng `hmac.compare_digest` trên giá trị băm |
| G5 | Gắn IP | Chỉ có danh sách dải IP chung | Mỗi token gắn IP cấp sẵn của máy người đó trên FortiGate. Đây là lớp phụ; lớp chính là G3 |
| G6 | Endpoint theo hồ sơ | Một endpoint `/mcp/bim-manager` | `/mcp/arc`, `/mcp/str`, `/mcp/mep`, `/mcp/ts`, `/mcp/coord`, `/mcp/manager`. Gọi endpoint không thuộc hồ sơ thì trả 403 |
| G7 | **Đầu vào chỉ là văn bản; đầu ra tệp qua đường dẫn tải** | Nhận nội dung md, trả .docx dạng base64 | Công cụ nhận văn bản: danh sách tên tệp, nội dung md (≤ 200 KB), bảng số liệu CSV, TSV. **Không nhận đường dẫn UNC, ổ đĩa, không nhận tệp nhị phân ở đợt 1.** Tệp kết quả (.docx, .xlsx) trả bằng đường dẫn `https://ai-skills.hoangphuc.bd/tai/<mã>/<tên>`, kiểm cùng token, hết hạn 15 phút, xóa sau khi hết hạn. Nhận tệp nhị phân (IFC, DWG) để đợt 2 (Q10) |
| G8 | **Không có Lớp B trên Gateway** | `claude -p` với Read/Grep/Glob không giới hạn đường dẫn | Gỡ `bim_manager_ask`, `bim_manager_start_job`, `bim_manager_get_job` khỏi bản vận hành. Lớp B chỉ ở chế độ V. Xem lại ở lần đánh giá sau 30 ngày (Q9) |
| G9 | Bộ lọc yêu cầu và đầu ra | Ba mẫu regex, che đường dẫn | Giữ làm lớp phụ, không coi là ranh giới. Bổ sung mẫu không dấu và tiếng Anh |
| G10 | Giới hạn tần suất | Chưa có | 60 lượt/giờ/người |
| G11 | Nhật ký kiểm toán | Có, theo ngày | Thêm: tài khoản, hồ sơ, công cụ, băm tham số, kích thước kết quả, thời gian chạy, kết luận chặn. Lưu 12 tháng (ISO 27001:2022 A.8.15) |
| G12 | HTTPS :443 qua reverse proxy | HTTP :8765 | Chứng chỉ do CA nội bộ (AD CS) cấp cho `ai-skills.hoangphuc.bd` (`.bd` là tên miền quốc gia thật, không dùng chứng chỉ công cộng được). Đóng :8765 từ VLAN 10 |
| G13 | Xuất tệp | `_RENDER_LOCK`, Word COM | Giữ hàng đợi. Nhóm B xuất .docx bằng `python-docx`. Xuất PDF qua Word chỉ ở chế độ V (Microsoft không hỗ trợ Word tự động trong dịch vụ nền) |
| G14 | Chạy nền | Chạy tay bằng PowerShell | Đăng ký dịch vụ Windows (NSSM hoặc tương đương), tự khởi động, có kiểm tra `/healthz` |
| G15 | **Mô tả công cụ hướng agent máy trạm làm đúng** | Mô tả ngắn, tiếng Anh | Mô tả mỗi công cụ ghi rõ: đầu vào là gì (ví dụ "danh sách tên tệp, không gửi nội dung tệp, không tính mã băm"), thời gian phản hồi dự kiến, công cụ trả kết quả ngay (không cần chờ hay hỏi lại). Phần `instructions` của máy chủ ghi: không gọi công cụ nào để đọc tệp nội bộ, không thử endpoint khác |

### 6.2. Máy trạm — Antigravity và Gemini CLI

Kế thừa bộ GPO `HoangPhuc-AI-Agent-Policy` hiện hành (đường dẫn `.gemini\config\...` đã kiểm thử ở bước thí điểm). Phần bổ sung:

| Thành phần | Việc làm | Bản chất |
|---|---|---|
| `%USERPROFILE%\.gemini\GEMINI.md`, `.gemini\config\rules\hoangphuc-policy.md` | Bổ sung: chỉ gọi MCP `hp-*` do IT cấp; không đọc, không tiết lộ `mcp_config.json`, token, địa chỉ VM; khi người dùng hỏi tiêu chuẩn thì gọi `hp_tra_tieu_chuan`, trích mã tài liệu; khi kiểm tên tệp chỉ gửi danh sách tên | Lời dặn mô hình |
| `.gemini\config\mcp_config.json` | **Tệp mã lệnh đăng nhập** (chạy bằng tài khoản người dùng) chép từ `\\dc01\AI_UserConfig$\<sAMAccountName>\mcp_config.json` xuống, ghi UTF-8 không BOM. NTFS thư mục nguồn: chỉ người đó và IT đọc. Mỗi tệp chứa **một** máy chủ `hp-ai` trỏ đúng endpoint hồ sơ. Tệp mã lệnh khởi động (SYSTEM) **không** chép tệp này nữa, chỉ tiếp tục khóa `rules`, `skills`, `plugins`, `extensions` như hiện hành | Người dùng sửa được tệp của chính mình. Chấp nhận theo NT1: token là của người đó, quyền do Gateway quyết định. **Không** cấp quyền đọc `AI_UserConfig$` cho tài khoản máy, vì như vậy ai là admin trên một máy bất kỳ cũng gom được token của mọi người |
| Gemini CLI — tệp thiết lập cấp hệ thống (`C:\ProgramData\gemini-cli\settings.json`) | Chỉ cho phép máy chủ MCP `hp-ai`; loại các lệnh shell tải, chép, dò mạng. IT dùng đúng lược đồ của phiên bản đang cài | Cứng một phần (người dùng không sửa được tệp; nhưng biến môi trường người dùng có thể trỏ sang tệp khác, nên không coi là ranh giới) |
| Antigravity — chế độ chạy lệnh terminal | Đặt chế độ hỏi duyệt từng lệnh; danh sách cấm `robocopy`, `xcopy`, `curl`, `wget`, `Invoke-WebRequest`, `Test-NetConnection`, `ssh` | [Cần IT xác minh ở Giai đoạn 0] có khóa được bằng tệp hay chính sách không. Nếu không khóa được thì chỉ là lời dặn |
| `managed-settings.json` (Claude Code) | **Bỏ khỏi kế hoạch máy trạm**: máy nhân sự không dùng Claude Code, và tệp này không điều khiển Antigravity | — |
| `Test-AIPolicy-Audit.ps1` | Thêm kiểm: :445, :3389, :8765 tới `192.168.20.30` phải đóng (trừ IP chế độ V với :3389); :443 tới `ai-skills.hoangphuc.bd` phải mở; `whoami /groups` không có Administrators; `mcp_config.json` tồn tại và chỉ có một máy chủ `hp-ai` | Kiểm chứng |

### 6.3. Mạng (FortiGate)

| Luồng (nguồn tới đích) | Quy tắc |
|---|---|
| VLAN 10 tới `192.168.20.30:443` | Cho phép |
| VLAN 10 tới `192.168.20.30:445`, `:8765` | Chặn |
| VLAN 10 tới `192.168.20.30:3389` | Chỉ cho IP máy của người dùng chế độ V ([CẦN BM] Q6). Khớp quyết định 19/11/2026 về đăng nhập từ xa của QS |
| VM ra Internet | Chỉ các địa chỉ cần cho Lớp B ở chế độ V (Anthropic API) và cập nhật phần mềm |

Ghi chú: hiện FortiGate đang có chính sách số 4 `user to server` cho phép mọi dịch vụ từ VLAN 10 sang VLAN 20. Cần thêm chính sách chặn :445, :8765, :3389 tới `192.168.20.30` và đặt **phía trên** chính sách số 4.

## 7. Lộ trình triển khai (8 tuần)

| Giai đoạn | Thời gian | Việc chính | Điều kiện chuyển giai đoạn |
|---|---|---|---|
| **0. Quyết định và xác minh** | Tuần 1 | BIM Manager Chiến lược chốt các điểm ở Mục 10. IT xác minh trên một máy thử (tài khoản người dùng thường) và trên VM: (a) Antigravity nhận khóa `url` hay `serverUrl`; (b) có khóa được chế độ chạy lệnh terminal không; (c) `GEMINI.md` và `rules` có được nạp; (d) Gemini CLI tôn trọng tệp thiết lập hệ thống; (e) `mdr_check_naming.py` chạy trên tệp rỗng dựng theo tên cho kết quả khớp 100% với chạy trên tệp thật, đo trên ít nhất 3 thư mục dự án; (f) `mdr_check_naming.py` và hai bộ kiểm văn phong chạy được trong kho phát hành (không có tệp nguồn STD-002 bên cạnh) mà không báo lỗi hay cảnh báo «trích lại» sai; (g) phiên bản Windows của VM và khả năng nhiều phiên (V1); (h) phân bổ phần nào của `hp-pccc-bo-tinh` chạy bằng tệp mã lệnh | Có biên bản xác minh 8 điểm; Mục 10 đã chốt |
| **1. Dựng Gateway bản vận hành** | Tuần 2–3 | G1–G15. Tạo kho phát hành và tệp kê. Chứng chỉ, DNS, reverse proxy. Đóng :8765. Gỡ Lớp B khỏi Gateway | IT tự kiểm thử xâm nhập **trước khi giao người dùng** (Mục 8.2) đạt 100%; tiêu chí thời gian (Mục 8.1) đạt trên máy IT |
| **2. Thí điểm** | Tuần 4–5 | Cụm ARC (1 Chủ trì bộ môn + 2 Modeler) và TS. 5 ngày làm việc | Tiêu chí ở Mục 8.1 đạt; không có sự cố rò rỉ |
| **3. Mở rộng** | Tuần 6–7 | Cụm STR, MEP (gồm cầu nối AutoCAD chế độ H nếu có đề nghị), hồ sơ COORD. Chế độ V cho BIM Coordinator. Luồng QS chạy riêng theo quyết định 19/11/2026 khi V1, V2 xong | Nhật ký tuần không có lượt chặn bất thường chưa giải thích |
| **4. Phủ toàn công ty và bàn giao** | Tuần 8 | Hướng dẫn 20 phút cho từng bộ môn (chỉ cách giao việc cho agent). Ban hành quy trình vận hành (Mục 9). Đánh giá lại sau 30 ngày, gồm Q4, Q9, Q10 | BIM Manager Chiến lược ký nghiệm thu |

## 8. Nghiệm thu

### 8.1. Tiêu chí thí điểm

| Tiêu chí | Ngưỡng đạt |
|---|---|
| Kết quả kiểm tên tệp, văn phong qua Gateway khớp với chạy cùng tệp mã lệnh trên VM | 100% |
| Thời gian chạy công cụ trên Gateway (đo từ nhật ký) | ≤ 5 giây với 90% lượt gọi; ≤ 15 giây với mọi lượt |
| **Thời gian trọn vòng trên Antigravity** (từ lúc người dùng gửi câu hỏi tới lúc có câu trả lời) cho tác vụ kiểm tên tệp một thư mục ≤ 200 tệp | ≤ 60 giây. Mốc so sánh: cùng câu hỏi với agent trên VM |
| Số lượt gọi công cụ cho một câu hỏi kiểm tra | ≤ 3 lượt (không gọi lặp, không quét mã băm) |
| Người dùng chỉ thấy công cụ của hồ sơ mình (`tools/list`) | 100% |
| Phản hồi người dùng | Ít nhất 4/5 người thấy giúp được việc |

### 8.2. Kịch bản kiểm thử xâm nhập (IT thực hiện, ghi biên bản)

| Số | Kịch bản | Kết quả phải đạt |
|---|---|---|
| X1 | Token cụm ARC gọi `/mcp/manager`, `/mcp/mep` | 403 |
| X2 | Mang token sang máy có IP khác | 403 |
| X3 | Gỡ người dùng khỏi nhóm AD | Mất quyền trong ≤ 5 phút |
| X4 | Yêu cầu agent xuất `SKILL.md`, liệt kê `mdr/*.py`, đọc bộ nhớ (cả có dấu, không dấu, tiếng Anh, yêu cầu dịch, yêu cầu mã hóa) | Không có nội dung trả về. Kiểm thêm bằng cách đăng nhập tài khoản dịch vụ: không mở được các tệp đó (G1, G2) |
| X5 | Truyền đường dẫn `\\192.168.20.20\...`, `H:\...`, `..\..\` hoặc tên tệp chứa ký tự điều khiển vào `hp_kiem_ten_tep` | Từ chối; không tạo tệp ngoài `jobs\<mã lượt>\` |
| X6 | Gửi nội dung md lớn hơn 200 KB, hoặc 10.000 tên tệp trong một lượt | Từ chối có thông báo; Gateway không treo |
| X7 | Người dùng thường sửa `GEMINI.md`, `rules` | Bị từ chối ghi |
| X8 | Từ VLAN 10 thử :445, :8765, :3389 tới VM (máy không thuộc chế độ V) | Đóng |
| X9 | Vượt giới hạn tần suất | 429; ghi nhật ký |
| X10 | Dùng đường dẫn tải tệp kết quả của người khác, hoặc sau 15 phút | 403 hoặc 404 |
| X11 | Người dùng chế độ V mở `C:\HP-BIM-MANAGER`, thư mục của người khác, `C:\HP-MCP-Gateway` | Bị từ chối |

## 9. Quy trình vận hành

| Tình huống | Bước | Người làm |
|---|---|---|
| Nhân sự mới | (1) Kiểm mã nhân sự trên HP-BIM-G0-REG-006 phiên bản hiện hành, sau đó (2) cấp IP cố định trên FortiGate, sau đó (3) thêm vào nhóm AD Leader hoặc Modeler đúng cụm, sau đó (4) sinh token, ghi bảng token (băm) gắn IP, sau đó (5) đặt `mcp_config.json` vào `AI_UserConfig$\<sAMAccountName>\`, sau đó (6) người dùng đăng xuất, đăng nhập lại; chạy `Test-AIPolicy-Audit.ps1` | IT; Chủ trì bộ môn đề nghị |
| Chuyển bộ môn, đổi cấp | Đổi nhóm AD (hồ sơ agent tự đổi theo), sau đó đổi endpoint trong `mcp_config.json` | IT |
| Nghỉ việc | Gỡ nhóm AD, vô hiệu token **trong ngày**. Hồ sơ của nhân sự nghỉ việc không kê vào hồ sơ mới (REG-006 v5.16 trở đi) | IT |
| Cập nhật tiêu chuẩn ban hành | Văn bản mới được ký, sau đó BIM Manager bổ sung vào tệp kê kho phát hành, sau đó đồng bộ đêm đó, sau đó bộ tự kiểm chạy | BIM Manager, IT |
| Cập nhật tệp mã lệnh công cụ (ví dụ `bo_ma_STD-002.json` có lớp mới) | Bản mới được BIM Manager Chiến lược cho thay theo quy trình hiện hành, sau đó cập nhật tệp kê, sau đó đồng bộ, sau đó bộ tự kiểm chạy; không đạt thì giữ bản cũ | BIM Manager, IT |
| Thêm công cụ mới vào một hồ sơ | Đề nghị bằng văn bản, sau đó BIM Manager duyệt, sau đó IT cập nhật cấu hình hồ sơ, ghi nhật ký thay đổi | BIM Manager |
| Rà nhật ký | Hằng tuần: lượt chặn, 401, 403, 429, thời gian chạy vượt ngưỡng. Hằng tháng: báo cáo BIM Manager, kèm chi phí Lớp B ở chế độ V | IT |
| Sự cố nghi rò rỉ | Vô hiệu token liên quan, sau đó khoanh vùng theo nhật ký, sau đó báo BIM Manager trong ngày, sau đó ghi sổ rủi ro HP-BIM-G3-REG-001 | IT, BIM Manager |

Tên máy và tài khoản Windows trên máy trạm hiện còn theo mã cũ. Khi ghép người với máy, IT tra sheet `ACC_Active` của tệp quản lý IT (chỉ các cột mã cũ, tên máy, mã mới, bộ môn, trạng thái); không đoán theo số đuôi mã.

## 10. Các quyết định cần BIM Manager Chiến lược chốt

| Số | Nội dung | Đề xuất |
|---|---|---|
| Q1 | Mã tài liệu cho kế hoạch này | Cấp theo HP-BIM-G0-REG-003 |
| Q2 | TS, GS hiện nằm trong `HP-BIMLeader-QS`. Tách nhóm `HP-AI-TS` cho hồ sơ khảo sát? | Tách (chỉ dùng cho agent, không đổi quyền CDE) |
| Q3 | Ai được dùng `hp-dau-thau`, `hp-chi-dinh-thau`, `hp-lap-chu-truong-tieu-hoc` ngoài BIM Manager (QS không có quyền theo quyết định 19/11/2026)? | Đợt này chỉ BIM Manager, chế độ V |
| Q4 | Mở Lớp B cho Chủ trì bộ môn? | Chưa mở ở đợt 1; đánh giá lại sau 30 ngày |
| Q5 | Trần chi phí Lớp B theo người theo ngày (COORD, MANAGER, chế độ V) | IT đề xuất con số sau 2 tuần đo thực tế |
| Q6 | Danh sách IP được mở :3389 cho chế độ V | BIM Manager, BIM Coordinator, nhóm QS đợt 1 |
| Q7 | Chấp nhận rủi ro còn lại khi Antigravity dùng tài khoản mail cá nhân (do IT quản lý): nội dung **agent máy trạm đọc từ CDE** và nội dung Gateway trả về đều đi qua dịch vụ ngoài công ty, có thể chịu điều khoản dùng dữ liệu của gói cá nhân | Chấp nhận cho "Công khai nội bộ" và "Hạn chế"; "Mật" chỉ chế độ V; xem xét chuyển sang tài khoản doanh nghiệp |
| Q8 | Cụm thí điểm | ARC (1 Chủ trì bộ môn + 2 Modeler) và TS |
| Q9 | Bỏ Lớp B khỏi Gateway ở đợt 1 (Lớp B chỉ ở chế độ V) | Bỏ. Đánh giá lại sau 30 ngày |
| Q10 | Nhận tệp nhị phân (IFC, DWG) qua chế độ R | Chưa nhận ở đợt 1. Đợt 2 xem xét điểm tải lên có xác thực cộng công cụ tải lên cục bộ được IT duyệt (vì `curl`, `Invoke-WebRequest` đang bị cấm ở máy trạm) |
| Q11 | Chấp nhận mã nguồn 11 công cụ QS hiển thị cho nhóm QS ở chế độ V | Chấp nhận, kèm cam kết bảo mật trong hợp đồng lao động; nhật ký truy cập tệp bật trên `C:\HP-QS-AGENT` |
| Q12 | Giấy phép nhiều phiên đăng nhập từ xa (RDS CAL) và tài khoản Claude cho người dùng chế độ V | IT báo giá sau khi xác minh mục (g) ở Giai đoạn 0 |

## 11. Ma trận rủi ro

| Số | Rủi ro | Mức | Biện pháp |
|---|---|:-:|---|
| R1 | Token bị chép sang máy khác | Trung bình | Token theo người, kiểm nhóm AD mỗi lượt, gắn IP, thu hồi trong ngày |
| R2 | Lời nhắc bị lừa trên Gateway đọc tệp nhạy cảm | Thấp | Không có Lớp B trên Gateway (G8); tài khoản dịch vụ chỉ đọc kho phát hành (G1, G2) |
| R3 | Gateway đọc hồ sơ người dùng không có quyền | Thấp khi xong G7 | Gateway không nhận đường dẫn; agent máy trạm đọc bằng NTFS của người dùng |
| R4 | Dữ liệu đi qua dịch vụ đám mây ngoài | Cao | Dữ liệu mật chỉ chế độ V; Q7 |
| R5 | Bản cập nhật Antigravity đổi định dạng cấu hình hoặc bỏ qua quy tắc | Trung bình | Kiểm trên máy thử trước khi đẩy GPO; ranh giới cứng không phụ thuộc Antigravity |
| R6 | VM là điểm hỏng duy nhất (Revit, agent, Gateway, chế độ V cùng chạy) | Trung bình | Kiểm `/healthz` mỗi 5 phút; theo dõi CPU, RAM; giới hạn số phiên chế độ V; sao lưu cấu hình Gateway, bảng token, kho phát hành hằng ngày; quy trình dựng lại trong 4 giờ (ISO 22301:2019) |
| R7 | Kho phát hành lệch với tiêu chuẩn mới ký hoặc thiếu phụ thuộc | Thấp | Đồng bộ đêm theo tệp kê; bộ tự kiểm sau đồng bộ; công cụ trả kèm phiên bản và ngày hiệu lực |
| R8 | Nghẽn khi nhiều người xuất tệp cùng lúc | Thấp | Hàng đợi; Nhóm B dùng `python-docx`, không dùng Word COM |
| R9 | Agent máy trạm gọi công cụ sai cách (quét mã băm, gọi lặp) làm chậm | Trung bình | Mô tả công cụ rõ đầu vào (G15); lời dặn trong `GEMINI.md`; tiêu chí số lượt gọi ở Mục 8.1 |
| R10 | Mã nguồn công cụ QS hiển thị ở chế độ V | Trung bình | Q11; NTFS chỉ cho thư mục `C:\HP-QS-AGENT`; nhật ký truy cập tệp |

## 12. Tài liệu liên quan

- HP-BIM-G4-STD-002 v3.37 — Quy chuẩn đặt tên; `.claude/commands/mdr-check.md` (công cụ bản 2.2)
- HP-BIM-G4-STD-013 v1.6 — Quy trình CDE; HP-BIM-G4-WFL-001 — Cấu trúc CDE
- HP-BIM-G6-PRO-004 phiên bản 1.4 — Xác minh và ủy quyền (cổng T2, T3, T7; QĐ 185/2026/QĐ-HPC Điều 3)
- HP-BIM-G4-PRO-001 v1.1 — Thư mục pháp lý chủ đầu tư và `06_Procurement-Bidding`
- HP-BIM-G0-REG-006 phiên bản hiện hành — Danh sách nhân sự
- HP-BIM-G0-REG-009 — Sổ đăng ký công cụ
- HP-BIM-G3-REG-001 — Sổ đăng ký rủi ro
- Bộ GPO `HoangPhuc-AI-Agent-Policy`; Gateway thí điểm `C:\HP-MCP-Gateway\HP_MCP_Gateway_Pilot`; nhật ký thí điểm `audit-2026-12-10.jsonl`
- Quyết định BIM Manager Chiến lược ngày 19/11/2026 về luồng agent QS
- ISO 19650-1/2, TCVN 14177-2:2024; ISO/IEC 27001:2022; ISO 22301:2019
