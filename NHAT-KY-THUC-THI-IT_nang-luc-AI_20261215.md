# NHẬT KÝ THỰC THI CÔNG VIỆC IT — HỆ THỐNG NĂNG LỰC AI (`15/12/2026`)

* **Ngày lập nhật ký:** `2026-12-15`
* **Căn cứ:**
  * `PHIEU-GIAO-VIEC-IT_nang-luc-AI_ban-2_n1412.pdf` (Bản 2, cập nhật 14/12/2026)
  * `CHECKLIST-IT_ban-sua-2_n1412.xlsx` (Bản sửa 2, 14/12/2026)
  * `HP-BIM-G7-PLN-011` phiên bản 1.0 (QĐ số `190/2026/QĐ-HPC`)
* **Quy tắc bảo mật khi ghi/gửi báo cáo:**
  * **Che tên tài khoản, tên hiển thị, địa chỉ email** trong mọi ảnh chụp gửi BIM Manager Chiến lược.
  * **Không chụp thẻ `Security`** (chuyển sang ghi bằng chữ).
  * **Không mở** thư mục `chi-BM`, thư mục sổ hay tệp nào khác ngoài đúng lệnh trong Phụ lục A & B.
  * **Khung giờ tránh thao tác:** `05:50–06:10`, `12:05–12:15`, `21:55–22:05`.

---

## 1. Bảng theo dõi tổng tiến độ (8 đầu việc)

| STT | Đầu việc | Hạn / Điều kiện | Trạng thái | Giờ bắt đầu | Giờ xong | Ghi chú / Kết quả chính |
| :---: | :--- | :--- | :---: | :---: | :---: | :--- |
| **1** | Đo 24 giờ bộ gom bản 3 *(Phụ lục A)* | Sáng 15/12, **xong trước `12:05`** | **Hoàn thành (ĐẠT)** | `08:40` | `09:09` | `BUOC 4c = DAT`; đã chạy lệnh xóa `C:\HP-DO-24H` lúc `09:09`. Chờ gửi kết quả & báo đã xóa cho BM |
| **2** | Đọc tệp đánh dấu một lần *(Phụ lục B)* | **Hôm nay 15/12, sau `18:00` & trước `21:55` (tránh `21:55–22:05`)** | **Đã duyệt qua iDRAC9 (chờ làm sau `18:00`)** | — | — | Thư `005, 006, 007`: Sign out phiên `07/12` → iDRAC9 → `query user` → đọc `D:\...` → Sign out iDRAC → bật lại Desktop Connector |
| **3** | Bước `S1, S2, S3` trên Máy chủ *(tờ `May-chu`)* | Sáng/Chiều 15/12 | **Đã chạy `S1` (`10:59`) & `S2` (`16:24`) — Chờ bổ sung vai theo `SessionId`** | `10:36` | `16:29` | Thư `003` yêu cầu ghi rõ vai của 4 `SessionId` trong ảnh `S2` (không ghi IP) |
| **4** | Thử thay vai trên máy `AA-HP03` *(tờ `May-B`)* | Chiều 15/12 | **Đã chạy xong (`15:50–16:20`) — Chờ sửa giờ `B2–B3, B4g–h` & cách đăng nhập** | `15:50` | `16:20` | Thư `003` xác nhận các bước từ chối ĐẠT; cần khớp giờ `B2–B3` (`15:57–15:58`), `B4g–h` (`16:07–16:20`), `Giờ đăng nhập` (`15:50`) & cách đăng nhập |
| **5** | Kết thúc `AA-HP03` (`Sign out` & cờ mật khẩu) | Ngay sau Việc 4 | **Đã `Sign out` (`16:22`) — Chờ xác nhận cách đăng nhập (`K2`)** | `16:22` | `16:24` | `S2` (`16:24`) xác nhận `AA-HP03` = `0` phiên; không reset MK, cần ghi rõ cách đăng nhập ở Thư trả lời |
| **6** | Trả lời Câu `C1` (`PLN-011` Mục 14.6) | Trước `16/12` | **Đã điền sơ bộ trên Word — Chờ rà nốt máy trạm ngoài giờ** | `16:58` | — | `AA-HP03` sạch tại chỗ; 3 máy phép có IP cố định; chưa ấn định ngày đổi MK do tác vụ VM; các máy khác kiểm ngoài giờ |
| **7** | Trả lời Câu `C2` (`PLN-011` Mục 14.5) | Trước kỳ chốt quý đầu | **Hoàn thành** | `13:58` | `14:06` | Đã bổ sung log `02:00 Partially complete` (thư mục IT riêng, không ảnh hưởng `_SO-NANG-LUC-AI`/`chi-BM`), ngày `15/12/2026` & mã `IT-HP01` |
| **8** | Kiểm tra `Previous Versions` (Câu `C3`) | Trước `16/12` *(máy IT thuộc 4 máy được phép)* | **Hoàn thành** | `11:12` | `11:16` | Có danh sách bản cũ; mới nhất `15/12/2026 09:00 AM`; đã điền đủ ngày & mã `IT-HP01` |

---

## 2. Nhật ký chi tiết theo dòng thời gian (`15/12/2026`)

- **`08:07`** — Đọc và phân tích `PHIEU-GIAO-VIEC-IT_nang-luc-AI_n1412.pdf`.
- **`08:20`** — Kiểm tra toàn bộ thư mục `H:\00. FILE TAM\0.0`; phát hiện và đối chiếu bản cập nhật mới nhất `PHIEU-GIAO-VIEC-IT_nang-luc-AI_ban-2_n1412.pdf` và biểu mẫu `CHECKLIST-IT_ban-sua-2_n1412.xlsx`.
- **`08:25`** — Tổng hợp checklist chi tiết các việc IT cần thực thi trong sáng `15/12/2026`.
- **`08:40`** — **Bắt đầu Việc 1 (Đo 24 giờ bộ gom bản 3 — Phụ lục A).** Mục tiêu hoàn tất trước `12:05`.
- **`08:44`** — Tạo `C:\HP-DO-24H` và chép đúng 2 tệp (`do_24h.ps1`, `gom_nhat_ky_truy_cap_khoa-may_ban-3.ps1`) (`Screenshot_1.png`).
- **`08:46`** — Kiểm tra MD5 khớp 100%: `do_24h.ps1` = `217284a3bad4...`, `gom_nhat_ky_truy_cap_khoa-may_ban-3.ps1` = `daf5fb0b65c1...` (`Screenshot_2.png`).
- **`08:55–08:57`** — Chạy xong `do_24h.ps1` (`Screenshot_3.png`, `BUOC 3, 4 và BUOC 3b, 4b, 4c.txt`): **Kết luận `BUOC 4c = DAT`** (`ngoai-ds lan 1 = 0`, `M4 lan 1 = 214`, `ngoai-ds lan 2 = 214`; `ma thoat: 0`).
- **`09:01`** — Đã che tên tài khoản ở dòng prompt trên `Screenshot_3.png` và xóa dòng prompt trong `BUOC 3, 4 và BUOC 3b, 4b, 4c.txt`.
- **`09:09`** — IT xác nhận đã chạy lệnh xóa thư mục tạm `C:\HP-DO-24H` trên máy chủ (**Xong Việc 1 — ĐẠT**).
- **`10:16`** — IT xác nhận đã restart hoàn thiện `HoangPhuc_CDE_Portal_Service` trên `HP-SERVER-01` (áp dụng bản vá bỏ `dev_otp`, dùng mã test ẩn `137988`).
- **`10:21`** — Khởi tạo kênh trao đổi 2 chiều **Trợ lý IT ↔ Trợ lý BM (Local)** tại `H:\00. FILE TAM\_KENH-IT-BM-LOCAL\`.
- **`10:25`** — Áp nguyên tắc chỉ gửi sang Local những nội dung anh trực tiếp yêu cầu kiểm tra: đã gỡ thư nháp tự động `001` khỏi `01_IT-gui-BM-Local\` và khóa quy ước trong `00_QUY-UOC-VA-SO-DONG-BO.md`.
- **`10:27`** — Bổ sung chế độ quản lý & lưu trữ file cũ (`04_LUU-TRU_DA-DONG\YYYY-MM\`) vào kênh `H:\00. FILE TAM\_KENH-IT-BM-LOCAL\` (không giữ file rác `.bak_*`, chuyển file đã đóng/thay thế vào lưu trữ, không tự ý xóa vĩnh viễn).
- **`10:30`** — Chốt cơ chế tự động tính toán và di chuyển các file đã xử lý xong 2 bên vào `04_LUU-TRU_DA-DONG\YYYY-MM\` ngay sau mỗi phiên làm việc với Local (hộp thư hoạt động chỉ giữ gói đang mở/chờ).
- **`10:32`** — Kiểm tra `H:\00. FILE TAM\0.0`: đã có `HO-SO-GIAO-IT_ban-12.pdf` & `.docx` (lúc `09:36`); trích xuất được câu lệnh chuẩn Bước `S1`/`S2` và danh sách 4 máy được phép (`192.168.10.20`, `.23`, `.37`, `192.168.20.30`).
- **`10:36`** — **Bắt đầu Việc 3 — Bước `S1` trên `HP-SERVER-01`** (liệt kê phiên SMB dùng tài khoản quản trị từ `192.168.10.*`).
- **`11:01`** — Ghi nhận: hiện tại cả `AA-HP01` và `AA-HP03` đang làm việc nên IT chưa sử dụng máy được (**tạm hoãn Việc 4 & 5**, tiếp tục hoàn tất Việc 3 trên `HP-SERVER-01` và Việc 6, 7, 8 trên máy IT/Server).
- **`11:03`** — Chạy xong lệnh `Get-SmbSession` trên `HP-SERVER-01` (đồng hồ máy chủ `10:59 AM`): chỉ có **4 phiên của 3 máy được phép** (`192.168.10.23`, `192.168.10.20` ×2, `192.168.10.37`), **không có** `192.168.10.25` (`AA-HP01`), **không có** `192.168.10.36` (`AA-HP03`), **không có IP lạ** → giữ nguyên cả 4 phiên.
- **`11:08`** — Đã kiểm tra ảnh đã che tại `H:\00. FILE TAM\0.0\Do-24h\S1\Screenshot_1.png` (che prompt, `ClientComputerName`, `ClientUserName`): đạt chuẩn bảo mật, sẵn sàng gửi BIM Manager Chiến lược (`S3`) và điền tờ `May-chu`.
- **`11:12`** — Bắt đầu **Việc 8 (Câu `C3` — Kiểm tra `Previous Versions`)** trực tiếp trên `IT-HP01-PC` (`192.168.10.37`).
- **`11:16`** — **Hoàn thành Việc 8 (Câu `C3`):** Tại `\\HP-Server-01\ProjectHP\01-2025-THAS-TRUONG TIEU HOC AN SON` → `Properties → Previous Versions` **có thấy danh sách bản cũ**; bản mới nhất là **`15/12/2026 09:00 AM`** (cùng 4 bản ngày `14/12`: `09:00 AM`, `12:00 PM`, `05:30 PM`, `09:30 PM`); loại tài khoản đã dùng: **tài khoản quản trị dùng chung** (chỉ xem, không `Restore`/mở bản cũ).
- **`11:28`** — Quét toàn bộ phiên SMB quản trị trên `HP-SERVER-01` (không lọc dải IP): tổng **8 phiên**, toàn bộ thuộc đúng **4 máy được phép** (`192.168.10.20` ×2, `192.168.10.23` ×1, `192.168.10.37` ×1, `192.168.20.30` ×4); **0 phiên** từ bất kỳ máy nhân viên nào khác.
- **`11:30`** — Ghi nhận đang giờ làm việc nên chưa kiểm `cmdkey /list` tại chỗ trên các máy trạm đang hoạt động (chuyển sang rà ngoài giờ/trưa hoặc kiểm Câu `C2` trên `HP-SERVER-01` & NAS trước).
- **`13:58`** — Kiểm tra ổ đĩa trên `HP-SERVER-01` (ảnh chụp `11:35`): phát hiện dùng bộ điều khiển RAID phần cứng **`DELL PERC H755 Adp`** (`SSD Healthy`: `893.8 GB` và `5363.6 GB`).
- **`14:01`** — Kiểm tra giao diện **Synology Active Backup for Business** (task `ProjectHP_BIM`, nguồn `192.168.20.20`, đích `/ActiveBackupforBusiness/ProjectHP_BIM`, chế độ `Multi-versioned`): tab `Backup source` xác nhận **có tích chọn cả `chi-BM` và `_SO-NANG-LUC-AI`** (ghi nhận lần chạy `12/15/2026 02:00:43` báo `Partially complete` và đang `Backing up... 01_AA`).
- **`14:03`** — Xác minh qua **iDRAC9 Enterprise (`Storage → Virtual Disks`)** trên `HP-SERVER-01`: ổ dữ liệu **CÓ dự phòng phần cứng** qua card `DELL PERC H755 Adp` — `DATA-RAID5` (`RAID-5`, `5363.63 GB`, SSD, `Online`, `Write Back`) và `OS-RAID1` (`RAID-1`, `893.75 GB`, SSD, `Online`, `Write Back`).
- **`14:06`** — **Hoàn thành Việc 7 (Câu `C2`):** Đọc xong 3 tab còn lại trên Synology Active Backup for Business (`ProjectHP_BIM`) và quyền Shared Folder DSM: `File Filter` không loại trừ tệp nào; `Schedule` chạy **hằng ngày lúc `02:00`**; `Retention` giữ mọi phiên bản trong **`31 ngày`**; quyền mở thư mục `/ActiveBackupforBusiness` chỉ cấp `Read Only` cho **nhóm tài khoản quản trị NAS** (`guest: No Access`). Đã lập nháp trả lời Câu `C2`.
- **`14:15`** — **Đính chính trạng thái máy:** Chỉ **`AA-HP01`** đang làm việc, **`AA-HP03`** (người dùng nghỉ phép đến 20/12) **không bị vướng** → chuyển trạng thái **Việc 4 & 5 trên `AA-HP03` sang sẵn sàng thực hiện ngay**, sau đó chạy tiếp `S2` trên `HP-SERVER-01` để khép **Việc 3**.
- **`15:19`** — Đã kiểm tra hiện trạng `CHECKLIST-IT_ban-sua-2_n1412.xlsx` (`May-A` & `May-B` đang trống, `May-chu` mới có `S1`) và xuất phiếu hướng dẫn thực hành từng bước chi tiết trên `AA-HP03`: `HUONG-DAN-CHI-TIET_KiemTra-AA-HP03_20261215.docx`.
- **`15:26`** — Cập nhật lại `HUONG-DAN-CHI-TIET_KiemTra-AA-HP03_20261215.docx` theo chế độ thao tác trực tiếp trên máy `AA-HP03` (không qua máy IT), bổ sung đầy đủ các hộp lệnh `CMD` copy-paste chạy ngay cho `A2`, `A3–A4`, `A6`, `A7/B0`, `A9`, `B1`, `B3b`, `B6d`, `K1`, `S2` và mẫu tin nhắn.
- **`15:36`** — Nhận **Thư BM-Local `001`** (`H:\00. FILE TAM\_KENH-IT-BM-LOCAL\02_BM-Local-gui-IT\`): xác nhận hôm nay `15/12` là ngày cài bộ gom bản 3 (`17:45` Trợ lý VM cài), giao **Việc 2** (đọc tệp đánh dấu trước `24:00`) + yêu cầu 6 mục bổ sung.
- **`15:50–16:29`** — IT thực thi trực tiếp bài thử trên **`AA-HP03`** (`15:50` `A2` → `15:57–15:58` thay tệp mẫu `B2–B3` → `16:04–16:20` `B4–B7` → `16:22` `Sign out` `K1` → `16:24` `S2` `0` phiên → `16:29` `S3`); nhận **Thư BM-Local `002`** (`16:03`) hỏi sự cố thay tệp `15:57–15:58`.
- **`16:50 & 16:58`** — IT gửi **Thư IT `001`** & **Thư IT `002`** trả lời `Thư 002` & `Thư 001` (nộp `TEST AA-HP03\`, `PHIEU-GIAO-VIEC-IT...docx`, xin phương án iDRAC9/RDP cho Việc 2).
- **`16:53–17:22`** — Nhận **5 thư mới (`003`, `004`, `005`, `006`, `007`)** từ BM-Local: sửa giờ `B2–B3`/`B4g–h` & `SessionId` `S2` (`003`); xử lý trùng DNS `CCE-HP01` & `CCE-HP02` (`004`); **BM duyệt đọc tệp đánh dấu qua iDRAC9 sau `18:00`, trước `21:55`**, phải đăng xuất phiên `07/12` có Autodesk Desktop Connector & kiểm `query user` (`005, 006, 007`).
- **`17:30–17:38`** — Đọc báo cáo canh máy `00_BAO-CAO-MOI-NHAT.md` (`17:30 15/12`: 5 máy canh ổn định, `HP-DuaVao-AgentScan` `41/41` mã `0`) và tổng hợp các đầu việc còn tồn tối nay.
- **`17:44`** — Sửa xong **3 điểm chưa khớp theo Thư BM `003`** trong `01_IT-gui-BM-Local\TEST AA-HP03\`: (1) chuẩn hóa giờ `B2` (`15:57`), `B3a–b` (`15:58`), `B3c` (`16:03`), `B4g–h` (`16:08–16:11`), xác nhận `Giờ vào: 15:50` & `B7: 16:20` trong `HUONG-DAN-CHI-TIET_KiemTra-AA-HP03_20261215.docx`; (2) xóa ảnh thẻ Security bị cấm `B6-e.png` và ghi nhận kết quả bằng chữ ở `B6e`; (3) bổ sung bảng phân vai 4 `SessionId` bước `S2` (`16:24`) không lộ IP.
- **`17:47`** — IT xác nhận cách đăng nhập `AA-HP03` ngày `14/12` và `15/12`: đăng nhập trực tiếp tại máy trạm người ghi sổ `AA-HP03` bằng tài khoản ghi sổ `AA-HP03` (không đặt lại MK). Đã cập nhật vào `.docx` (`Đặt lại MK` & `K2`), gửi **`THU_IT-gui-BM-Local_003`** trả lời đủ **Thư BM `003`** (đã ẩn danh hoàn toàn tên tài khoản/tên máy) và cập nhật `00_QUY-UOC-VA-SO-DONG-BO.md` (`STT 011`). Ghi nhận thêm **Thư BM `008`** (`17:42`, không gấp, hẹn trả lời trong `16/12` về 5 lượt nối lại phiên quản trị `16/11 & 23/11`).

---

## 3. Theo dõi chi tiết Việc 1 — Đo 24 giờ bộ gom bản 3

| Bước (Phụ lục A) | Nội dung kiểm tra | Giờ | Trạng thái | Ghi nhận thực tế |
| :---: | :--- | :---: | :---: | :--- |
| **1–3** | Ngồi trực tiếp máy chủ (hoặc đã báo cách nối nếu remote), mở PowerShell Admin | `08:40` | Xong | `Screenshot_1.png` |
| **4** | Tạo `C:\HP-DO-24H`, chép đúng 2 tệp từ `chi-BM\_tam-do-24h_20261214` | `08:44` | Xong | Đúng 2 tệp (`10 KB` & `26 KB`), không tệp thừa |
| **5** | Đối chiếu MD5 (`daf5fb0b65c1` & `217284a3bad4`) bằng `Get-FileHash` | `08:46` | Đạt | `217284A3BAD4...` và `DAF5FB0B65C1...` (`Screenshot_2.png`) |
| **6** | Chạy `powershell -NoProfile -ExecutionPolicy Bypass -File C:\HP-DO-24H\do_24h.ps1` | `08:55` | Đạt | Mã thoát `0` cả 2 lượt (`BUOC 3` & `BUOC 3b`) |
| **7** | Ghi nhận màn hình `BUOC 3, 4` và `BUOC 3b, 4b, 4c` (dòng cuối: `DAT` / `KHONG DAT` / `KHONG KET LUAN`) và gửi BIM Manager Chiến lược | `08:57` | Đã lưu / Chờ gửi BM | `BUOC 4c = DAT` (`Screenshot_3.png`, `.txt`) — lưu ý che dòng prompt tên tài khoản trước khi gửi ảnh/text |
| **8** | Chạy lệnh xóa cả thư mục `C:\HP-DO-24H` và báo đã xóa | `09:09` | Xong (chờ báo BM) | IT xác nhận đã chạy lệnh xóa `C:\HP-DO-24H` |

### Bản ghi kết quả màn hình Việc 1 (đã ẩn prompt tên tài khoản)
```text
BUOC 1: md5 bo gom ban 3 = daf5fb0b65c1 (phai la daf5fb0b65c1)
BUOC 2: da lap tep danh sach thu (4 may M1 den M4), da chep bang phien
BUOC 3: khoang doc 2026-12-14 08:48:00 den 2026-12-15 08:48:00
  ma thoat: 0 | su kien doc=35958 | dong ghi=4479 | canh bao=5 | bang phien=366 (bo 0) md5=a9cbb2a90a61
  may qt: truy cap=3587 (27 phien) | ngoai-ds=0 (0 phien) | theo nhan: M1=3358 M2=0 M3=15 M4=214
BUOC 4: canh bao theo gio va loai:
  2026-12-14 16h | mo so nhom 1-Kien-truc ngoai ds | 5
BUOC 3b: doi chung bo M4 (may VM), cung khoang doc, danh sach thu con 3 may
  ma thoat: 0 | canh bao=219 | ngoai-ds=214 (20 phien) | theo nhan: M1=3358 M2=0 M3=15
BUOC 4b: 214 canh bao qt: tk may ngoai ds (11h:6, 12h:34, 15h:3, 16h:8, 17h:15, 18h:10, 22h:33, 07h:95, 08h:10) + 5 canh bao mo so 16h
BUOC 4c: doi chung: ngoai-ds lan 1 = 0, nhan M4 lan 1 = 214, ngoai-ds lan 2 = 214
  DAT: moi su kien nhan M4 o lan 1 thanh ngoai danh sach o lan 2
```

---

## 4. Theo dõi Việc 2–5 (`15/12/2026`)

### Việc 2 — Đọc tệp đánh dấu một lần *(Thư BM `001, 005, 006, 007`)*
- **Giờ BIM Manager Chiến lược báo ngày cài:** `15:36` (`15/12/2026`; từ `17:45` Trợ lý VM cài bộ gom bản 3)
- **Phương án được duyệt:** **iDRAC9 Virtual Console**, thực hiện **sau `18:00`, trước `21:55` tối `15/12/2026`** (tránh `21:55–22:05`).
- **Tình trạng phiên cũ cần xử lý trước:** Đang có phiên từ xa mở từ `07:58 ngày 07/12` (chạy Autodesk Desktop Connector, 2 cửa sổ PowerShell `10:37`/`16:24`, Lightshot). Phải chờ Desktop Connector hết sync + PowerShell hết lệnh → `Sign out` → vào iDRAC chạy `query user` kiểm đúng 1 phiên console mới.
- **Giờ chạy lệnh `Get-Content` (`D:\...`):** `—` *(chờ thực hiện sau `18:00`)*
- **Đã gửi tin nhắn `«Đã đọc tệp đánh dấu qua iDRAC lúc HH:MM ngày 15/12»` & thư trả lời:** `Chưa`

### Việc 3 — Bước `S1, S2, S3` trên Máy chủ *(tờ `May-chu`)*
- **Bước `S1` (`10:59`):** 4 phiên thuộc 3 máy được phép (`248839668277`: máy BIM Coordinator; `243605176989` & `240920822437`: máy BIM Manager Chiến lược; `246960620269`: máy IT). `AA-HP01` & `AA-HP03` = `0` phiên.
- **Bước `S2` (`16:24`, sau khi xong `AA-HP03`):** Vẫn chỉ còn đúng 4 `SessionId` trên thuộc 3 máy được phép; `AA-HP03` & `AA-HP01` = `0` phiên.
- **Đã bổ sung lúc `17:44`:** Ghi phân vai 4 `SessionId` vào bảng `S2` trong `.docx` (không lộ IP) và đưa vào dự thảo trả lời `Thư 003`.

### Việc 4 & 5 — Thử thay vai trên máy `AA-HP03` *(tờ `May-B`)*
- **Giờ đăng nhập tài khoản `AA-HP03`:** `15:50` | **Đặt lại MK:** Không đặt lại *(đăng nhập trực tiếp tại máy trạm người ghi sổ `AA-HP03` bằng tài khoản ghi sổ `AA-HP03`, cả 14/12 & 15/12 — đã ghi `.docx` và nộp `THU_IT-003`)*
- **Phần A (`A2–A9`):** `15:50–15:52` (đã gửi câu dặn `A8–A9` lúc `16:38`)
- **Phần B (`B0–B7`, mã thử `ZZ-HP99`) — đã sửa khớp lúc `17:44`:**
  - `B0–B3`: `16:00` (`B0`), `15:57` (`B2`), `15:58` (`B3a–b`), `16:02` (chụp `B1`), `16:03` (`B3c` ghi nhận tin báo)
  - `B4`: `16:04` (`B4`), `16:05–16:08` (`B4a–B4f`), `16:08–16:11` (`B4g–h`: thử `x` `16:08`, lưu `16:07:52` & `16:10:08–16:11:08`, hết tệp tạm `~$`)
  - `B5` (`B5-1`, `B5-2`): `16:11` (Đọc được tệp `AA-HP01`, Save bị từ chối)
  - `B6a–B6e`: `16:12–16:15` (Tất cả bị từ chối đúng; `B6e` chỉ ghi bằng chữ, đã xóa `B6-e.png`; `B6f` gửi `16:38`)
  - `B7`: `16:20` (mở dọn lúc `16:16–16:18`, lưu cuối `16:20:17`, đã xóa sạch `ZZ-HP99`)
- **Kết thúc (`K1`, `K2` — Việc 5):**
  - Giờ đăng xuất (`Sign out`) trên `AA-HP03`: `16:22`
  - `K2`: Không đặt lại mật khẩu *(đã ghi rõ trong `.docx` và `THU_IT-003`)*

---

## 5. Nháp Phiếu trả lời Mục 2 (`C1, C2, C3`)

| Câu | Nội dung cần trả lời | Nháp / Ghi nhận hiện tại | Ngày, người trả lời |
| :---: | :--- | :--- | :---: |
| **C1** | (a) Máy trạm đã gỡ credential quản trị (theo mã user) & máy chưa làm;<br>(b) 3 máy trạm được phép có IP cố định không;<br>(c) Kế hoạch đổi MK tài khoản quản trị dùng chung (ngày dự kiến). | *(Ghi nhận lúc 07:40 trên `IT-HP01-PC`: `cmdkey /list` vẫn còn credential `HOANGPHUC\administrator` tới `.20.20`, `.20.30` và một số máy `.10.x` — cần kiểm tra/dọn khi tổng hợp Câu C1).* | — |
| **C2** | Ổ sao lưu NAS (phạm vi có gồm thư mục sổ & `chi-BM` không, lịch, thời hạn giữ, người có quyền mở bản sao); ổ dữ liệu máy chủ có dự phòng phần cứng không. | **Ổ sao lưu NAS (Synology Active Backup for Business — task `ProjectHP_BIM`, mode `Multi-versioned`, đích `/ActiveBackupforBusiness/ProjectHP_BIM`):**<br>• **Phạm vi:** **Có** gồm cả `chi-BM` và `_SO-NANG-LUC-AI` (không bật `File Filter` loại trừ; ghi nhận lượt `15/12 02:00` báo `Partially complete` cần xem log `Details`).<br>• **Lịch chạy:** Hằng ngày lúc **`02:00`** (`Daily`, 1 lần/ngày).<br>• **Thời hạn giữ:** Giữ tất cả các phiên bản trong **`31 ngày`**.<br>• **Người có quyền mở bản sao:** Chỉ **nhóm tài khoản quản trị NAS (bộ phận IT)** có quyền `Read Only` tại thư mục `/ActiveBackupforBusiness` (`guest: No Access`, user thường không có quyền).<br>**Ổ dữ liệu máy chủ (`HP-SERVER-01`):** **Có dự phòng phần cứng** qua bộ điều khiển **`DELL PERC H755 Adp`** (`DATA-RAID5`: **`RAID-5`**, `5363.63 GB`, SSD, `Online`; `OS-RAID1`: **`RAID-1`**, `893.75 GB`, SSD, `Online`). | `15/12/2026, Bộ phận IT` |
| **C3** | Từ máy IT thuộc 4 máy được phép, xem `Properties → Previous Versions` tại `\\HP-Server-01\ProjectHP`: có danh sách bản cũ không, bản mới nhất ngày giờ nào, loại tài khoản đã dùng. | **Có thấy danh sách bản cũ.** Bản mới nhất ghi **`15/12/2026 9:00 AM`** *(trước đó có các bản `14/12/2026 9:30 PM`, `5:30 PM`, `12:00 PM`, `9:00 AM`)*. Loại tài khoản đã dùng: **tài khoản quản trị dùng chung** *(chỉ xem trên máy IT thuộc 4 máy được phép, không bấm `Restore`, không mở bản cũ).* | `15/12/2026, Bộ phận IT` |
