# NHẬT KÝ THỰC THI CÔNG VIỆC IT — HỆ THỐNG NĂNG LỰC AI (`16/12/2026`)

* **Ngày lập nhật ký:** `2026-12-16`
* **Bối cảnh:** Tiếp nối phiên làm việc **Antigravity** sáng 16/12 (phiên `52bfd6ab…` chết do **hết quota tài khoản Google** `RESOURCE_EXHAUSTED 429`, không phải hết ngữ cảnh). Yêu cầu dở dang của phiên đó: *"tạo file checklist các việc cần làm"* → đã hoàn tất.
* **Căn cứ công việc:** các thư tồn trong `H:\00. FILE TAM\_KENH-IT-BM-LOCAL\02_BM-Local-gui-IT\` (BM-004, 005, 006, 007, 008, 009, 010, 011, 012) + checklist `CHECKLIST-CONG-VIEC-IT_16-12-2026.md`.
* **Quy tắc bảo mật (khi GỬI thư sang kênh Local):** che tên tài khoản, mật khẩu, địa chỉ IP, tên máy đầy đủ (`-PC`), tên policy/nhóm VPN, tên miền, không chụp thẻ `Security`. *(Nhật ký nội bộ này giữ chi tiết kỹ thuật để IT thao tác; thư gửi kênh đã ẩn danh.)*
* **Khung giờ tránh thao tác:** `05:50–06:10`, `12:05–12:15`, `21:55–22:05`.

---

## 1. Bảng theo dõi tổng tiến độ

| STT | Đầu việc | Thư BM | Hạn | Trạng thái | Kết quả chính |
| :---: | :--- | :--- | :--- | :---: | :--- |
| **1.1** | Xác nhận Desktop Connector phiên 07/12 có đồng bộ ACC | BM-012 V1 | 17:30 16/12 | ✅ **Xong** | **KHÔNG đồng bộ** (Autodesk Docs "No projects are connected") → tối nay đăng xuất bình thường |
| **1.2** | Xác định địa chỉ ngoài 4 máy nối lại phiên quản trị (16/11, 23/11) | BM-008 | 16/12 | ✅ **Xong** | Nguồn = **địa chỉ cổng VLAN20 do tường lửa NAT khi có phiên VPN vào máy chủ** → là **VPN từ xa**, không phải máy LAN. FortiGate **mất log** 16/11 → không định danh được |
| **1.3a** | Xóa bản chép sổ trên Desktop máy AA-HP03 | BM-009 | — | ✅ **Xong** | Desktop/Documents/Downloads + Recycle Bin **đã sạch** (0 tệp xóa thêm). Tệp do **IT lưu (14/12)** và **IT xóa** |
| **1.3b** | NAS lượt 02:00 có lấy `00. FILE TAM\0.0` không | BM-009 | — | ✅ **Xong** | **CÓ** sao lưu (Daily 02:00); nhưng **2 bản chép nằm giữa 2 lượt** (07:51–18:40 ngày 15/12) → **không lượt nào lấy được** |
| **1.4** | Dọn DNS trùng địa chỉ CCE-HP01/CCE-HP02 | BM-004 | — | ✅ **Xong** | Đã sao lưu vùng + **xóa bản ghi rác CCE-HP02-PC** (động 2025, 10.29). CCE-HP01-PC (tĩnh, 10.29) đúng → giữ nguyên. **Scavenging đang tắt** |
| **3.1** | Kiểm GPO Advanced Audit Policy (chỉ đọc) | BM-012 V2 | 17:00 17/12 | ✅ **Xong (chờ gửi thư)** | **KHÔNG** GPO nào đặt Advanced Audit / Force subcategory → lệnh cục bộ VM97 tối 17/12 sẽ có hiệu lực |
| **3.2** | Đề xuất ngày đổi mật khẩu quản trị dùng chung | BM-010 | — | ⏳ **Chờ anh chốt ngày** | Gợi ý CN 21/12 (cuối tuần, ít ảnh hưởng) |
| **2.1** | Đọc tệp đánh dấu qua iDRAC9 + báo giờ | BM-005/006/007/010/011 | Tối nay 18:00–21:55 | ✅ **Xong** | **Đọc lúc 18:48 16/12** tại console qua iDRAC (nhánh máy chủ). Dòng in ra: «…cảnh báo thử (PLN-011 9.2). Lập 14/12/2026. Không có dữ liệu.» → đã gửi **IT-008** (STT 022) |

---

## 2. Nhật ký chi tiết theo dòng thời gian (`16/12/2026`)

- **Sáng** — Đọc log các phiên Antigravity (`C:\Users\HP\.gemini\antigravity\conversations`), xác định phiên sáng 16/12 chết do hết quota tài khoản (reset 15:19). Tổng hợp việc tồn, **tạo `CHECKLIST-CONG-VIEC-IT_16-12-2026.md`** (có hướng dẫn thực thi từng việc) và xuất bản `.docx`. Nhận thêm 2 thư mới đến sau khi phiên sáng chết: **BM-011** (09:34) và **BM-012** (10:26).
- **`13:18`** — **Việc 1.1:** Ảnh phiên RDP máy chủ cho thấy **Autodesk Docs báo "No projects are connected"** + Autodesk Access chỉ là trình cập nhật → **Desktop Connector KHÔNG đồng bộ ACC**. Chốt trả lời BM-012 V1 = "KHÔNG".
- **`13:42 → 13:51`** — **Việc 1.3a** (trên máy ARC-HP03, đã bật): chạy script xác minh bằng **đường dẫn nội bộ `C:\Users\ARC-HP03.HOANGPHUC\...`** (không mở tệp). Kết quả: **không còn tệp `So-nang-luc-AI`** ở Desktop/Documents/Downloads; **Recycle Bin không có bản 55.383 byte**. `So tep da xoa = 0`. (Lần chạy đầu dùng `\\...\C$` vẫn hợp lệ — `Lan truoc vao duoc C$ = True` — nên "0" là thật, không phải âm tính giả.) Anh xác nhận: tệp do **IT lưu ra Desktop buổi thử 14/12** và **IT xóa**.
- **`13:46`** — **Việc 1.3b:** NAS Synology `192.168.20.40`, **Active Backup for Business**, task **`ProjectHP_BIM`** (nguồn `192.168.20.20`). Tab *Backup source*: `ProjectHP → 00. FILE TAM → 0.0` **được tích chọn** (gồm AA-HP03). Tab *Schedule*: **Daily, First run 02:00**. → Lượt 02:00 **CÓ** lấy `0.0`, nhưng 2 bản chép chỉ tồn tại 07:51–18:40 ngày 15/12 (giữa 2 lượt 02:00) → **không lượt nào lấy được**.
- **`14:00`** — **Việc 1.4** (liệt kê trên HP-SERVER-01): `CCE-HP01-PC` A **192.168.10.29 tĩnh**; `CCE-HP02-PC` A **192.168.10.29 động, mốc 09/08/2025** (TRÙNG); `CCE-HP03-PC` A 192.168.10.30. **Scavenging = False**. Reverse chỉ có zone `20.168.192.in-addr.arpa` (không có PTR của CCE). Đối chiếu AD: CCE-HP01-PC đăng nhập cuối **15/12 07:58** (đang dùng, IP thật 10.29); CCE-HP02-PC đăng nhập cuối **02/06/2026** (đã nghỉ).
- **`14:04`** — **Việc 1.4 sửa:** `Export-DnsServerZone` sao lưu vùng → `Remove-DnsServerResourceRecord` xóa **đúng 1 bản ghi CCE-HP02-PC** → kiểm lại: chỉ còn CCE-HP01-PC (tĩnh) + CCE-HP03-PC; `Resolve CCE-HP01-PC → 192.168.10.29` sạch. **Giờ sửa ~14:04.**
- **`14:10 → 14:25`** — **Soạn & gửi 4 thư trả lời** (đã anh duyệt) vào `01_IT-gui-BM-Local\`, cập nhật Sổ đồng bộ **STT 016–019**:
  - IT-004 → BM-004 (DNS); IT-005 → BM-008 (VPN); IT-006 → BM-009 (tệp + NAS); IT-007 → BM-012 V1 (Desktop Connector).
- **`14:35`** — **Soát trước Sign out** (trên máy chủ): `query user` → **đúng 1 phiên** `administrator` ID 2, **LOGON TIME 12/7/2026 07:58** = phiên 07/12 (dấu `>` = phiên hiện tại). Cửa sổ có tiêu đề: chỉ Windows Terminal (không tài liệu chưa lưu). Job copy/Revit: trống. → **Sign out an toàn** (để tối nay làm).
- **`~14:45`** — **Việc 3.1** (chỉ đọc, trên máy chủ): quét toàn bộ GPO → **KHÔNG** GPO nào đặt Advanced Audit Policy hay `SCENoApplyLegacyAuditPolicy`. `auditpol` hiệu lực: 3 mục VM97 định bật (**Kerberos Service Ticket Operations, File Share, Other Logon/Logoff**) đang **No Auditing**; các mục đang bật cục bộ: Logon=Success, File System=Success+Failure, Audit Policy Change=Success.
- **`~17:30`** — Phát sinh ngoài lề năng lực AI: xử lý **"chỉ cho Claude trên Antigravity"** (seed Claude + khóa RX trong `Deploy-AIPolicy-Machine.ps1`), stage 301MB, test STR-HP05. *(Chi tiết ở `NHAT_KY_TONG_NGU_CANH_AI.md` Mục A — không thuộc chuỗi thư BM-Local.)*
- **`18:40 → 19:04`** — **Việc 2.1 (iDRAC):**
  - `~18:40` soát lại trước Sign out: 1 cửa sổ (Windows Terminal), không job copy/Revit, không tệp chưa lưu.
  - `~18:42` **Sign out phiên 07/12** (phiên `administrator` mở từ 07:58 07/12). Màn khóa hiện 18:42.
  - `~18:45` vào **iDRAC9 (`192.168.20.10`) → Virtual Console → đăng nhập mới** tại console.
  - `~18:46` `query user` → **đúng 1 phiên, SESSIONNAME = console** (không rdp-tcp), ID 1.
  - **`18:48`** chạy `Get-Content -LiteralPath 'D:\ProjectHP\_CONG-KET-NOI-DU-AN-HP\HP-Navigator\chi-BM\_DANH-DAU_thu-canh-bao-bo-gom.txt'` → in **một dòng, không lỗi**: «Tệp đánh dấu cho lượt gom có cảnh báo thử (PLN-011 Mục 9.2). Lập 14/12/2026. Không có dữ liệu.». Chỉ chạy đúng 1 lệnh, không mở chi-BM/tệp khác, không sửa/xóa.
  - `~18:52` **Sign out phiên console** qua iDRAC (màn khóa 18:52).
  - `~19:04` **RDP lại từ máy IT** như thường lệ (desktop máy chủ bình thường). Không phải mở lại Desktop Connector (nhánh không đồng bộ).
- **`19:05`** — Gửi **IT-008** (STT 022) trả lời BM-005/006/007/010(Mục 1)/011; cập nhật Sổ đồng bộ (007/008/009/011 → ACKED; 010 giữ SENT vì Mục 2 ngày đổi mật khẩu còn chờ). Nhắn BIM Manager: «Đã đọc tệp đánh dấu qua iDRAC lúc 18:48 ngày 16/12.»

---

## 3. Chi tiết Việc 1.2 — phân tích địa chỉ ngoài 4 máy (VPN/NAT)

- 5 bản ghi Security BM cung cấp (`8475734, 8479139, 8483085, 8484323, 8636092`): đều EventID 4624, tài khoản quản trị dùng chung, **IpAddress = `192.168.20.1`** (16/11 09:36/11:41/14:06/14:59, 23/11 08:25).
- `192.168.20.1` = **cổng FortiGate VLAN20** (không phải máy trạm).
- Cấu hình FortiGate: chỉ 2 policy đi **vào** máy chủ có `nat enable` → **`edit 8 "ssl-vpn to server"`** và **`edit 18 "ipsec-vpn to server"`** → NAT nguồn thành địa chỉ cổng `192.168.20.1`. Không policy user→server nào bật NAT. ⇒ 5 lượt là **phiên VPN từ xa vào máy chủ**, không phải máy LAN.
- Nhóm `users vpn` = **2 tài khoản**: `ad` (dùng chung) + `huynhhn` (cá nhân IT). `diagnose vpn ssl list` trống (không phiên đang chạy).
- **FortiGate-80F không lưu log tới 16/11** (bộ nhớ nhỏ, ghi đè; không có FortiAnalyzer/syslog) + anh không nhớ chắc → **không định danh được** máy/người gốc. Nhiều khả năng là phiên quản trị từ xa của IT (không khẳng định).
- Phơi nhiễm ghi nhận: **SSL-VPN mở ra Internet** (`source-address all`); tồn tại **tài khoản VPN dùng chung `ad`**.

---

## 4. Thư đã gửi & việc còn lại

### Thư đã gửi (kênh IT → BM-Local, đã ẩn danh)
| File | STT sổ | Trả lời | Nội dung |
| :--- | :---: | :--- | :--- |
| `THU_IT-gui-BM-Local_004_...don-DNS...` | 016 | BM-004 | DNS: sao lưu + xóa rác CCE-HP02; CCE-HP01 đúng, giữ nguyên; máy tắt nên thử lại khi bật; scavenging tắt |
| `THU_IT-gui-BM-Local_005_...VPN-tu-xa` | 017 | BM-008 | Nguồn = VPN từ xa (NAT); 2 tài khoản VPN; log mất → không định danh; 4 đề xuất |
| `THU_IT-gui-BM-Local_006_...NAS...` | 018 | BM-009 | Desktop sạch (IT lưu & IT xóa); NAS không lấy được 2 bản chép; đề xuất loại `00. FILE TAM` khỏi tác vụ |
| `THU_IT-gui-BM-Local_007_...Desktop-Connector...` | 019 | BM-012 V1 | KHÔNG đồng bộ ACC → tối nay đăng xuất; Việc 2 (GPO) trả lời thư riêng trước 17:00 17/12 |

### Thư đã gửi — bổ sung đợt tối
| File | STT sổ | Trả lời | Nội dung |
| :--- | :---: | :--- | :--- |
| `THU_IT-gui-BM-Local_008_...da-doc-tep-danh-dau-qua-iDRAC-luc-1848` | 022 | BM-005/006/007/010(Mục 1)/011 | Đọc tệp đánh dấu tại console qua iDRAC lúc **18:48**; đủ mốc giờ; điều kiện thư 005/006 đã thỏa; ngày đổi mật khẩu để thư riêng |

### Việc còn lại (cập nhật ~19:05)
- **GPO (BM-012 V2) — CHƯA gửi thư:** nội dung = **KHÔNG** có GPO đặt Advanced Audit / Force subcategory (đã kiểm 3.1). Hạn **17:00 17/12**. Sẽ là **IT-009**. *(Bản thảo đã có; chờ tạo file.)*
- **3.2 — Ngày đổi mật khẩu quản trị (BM-010 Mục 2):** chờ anh chốt ngày (gợi ý **CN 21/12**, ngoài giờ) → soạn thư riêng: khung giờ, nơi phải nhập lại MK (theo loại), cách kiểm sau đổi, **thống nhất lịch với Trợ lý VM** (tác vụ hẹn giờ 12:10/22:00).
- **BM-013 (STT 020) — CHƯA trả lời, hạn trước 17:00 17/12:** NAS có lấy `HP-Navigator` không + có lượt chạy tay 15/12 không; IT báo lịch 4 biện pháp để BM duyệt.
- **BM-014 (STT 021) — CHƯA trả lời, trong 17/12:** xác định máy ngoài 4 máy đăng nhập quản trị **10:50:25 hôm nay** (Security 9675138–9675141, logon type 3 NTLM); việc gì; còn lưu thông tin đăng nhập quản trị không.
- **(Tùy chọn)** Xem **Version** tác vụ NAS ngày 15/12 để khẳng định tuyệt đối không có lượt chạy thủ công (củng cố câu trả lời NAS + BM-013).

---

*Nhật ký lập ~14:50, cập nhật ~19:05 ngày 16/12/2026. Việc iDRAC đã xong; còn 4 việc trả lời/soạn thư (GPO, ngày đổi MK, BM-013, BM-014).*
