# CHECKLIST & HƯỚNG DẪN THỰC THI CÔNG VIỆC IT — THỨ BA 16/12/2026

> **Mục đích:** Danh sách việc kèm hướng dẫn thực thi từng bước cho anh (Trợ lý IT, máy `IT-HP01-PC`), tổng hợp từ các thư BM-Local còn `SENT` trong sổ đồng bộ `H:\00. FILE TAM\_KENH-IT-BM-LOCAL\00_QUY-UOC-VA-SO-DONG-BO.md` (tới STT 015).
> **Lập lúc:** 16/12/2026 (nối tiếp phiên Antigravity sáng nay dừng do hết quota).
> **Ẩn danh:** File này là tài liệu **nội bộ IT** — ghi đầy đủ tên máy / IP / đường dẫn / lệnh để anh làm. Khi **gửi thư trả lời** sang `01_IT-gui-BM-Local\` thì phải **ẩn danh** (không tên tài khoản, mật khẩu, địa chỉ, tên máy, họ tên).
> **Backup:** Mọi thao tác **thay đổi cấu hình** (DNS, GPO, Server, Registry, FortiGate) đều phải **backup trước**.

---

## ⏰ MỐC HẠN

| Hạn | Việc | Thư |
|---|---|---|
| **⚠️ TRƯỚC 17:30 hôm nay 16/12** | Xác nhận Desktop Connector phiên 07/12 có đồng bộ ACC không | BM-012 Việc 1 |
| **Trong ngày 16/12** | Tra Security log → IP ngoài 4 máy (16/11 & 23/11) | BM-008 |
| **Tối nay 16/12 (18:00–21:55, tránh 21:55–22:05)** | Đọc tệp đánh dấu qua iDRAC9 | BM-005/006/007/010/011 |
| **TRƯỚC 17:00 ngày 17/12** | Kiểm GPO Advanced Audit Policy (chỉ đọc) | BM-012 Việc 2 |
| Không gấp (trong 16/12) | Đề xuất ngày đổi mật khẩu quản trị dùng chung | BM-010 |

**Thông tin hạ tầng dùng chung:** Máy chủ `HP-SERVER-01` = `192.168.20.20` (DC + DNS + File Server, domain `hoangphuc.bd`). Máy VM `HP-REVIT-01` = `192.168.20.30`. Máy IT = `IT-HP01-PC` = `192.168.10.37`. Ổ mạng: `H:` = `\\192.168.20.20\ProjectHP`.

---

## NHÓM 1 — GIỜ HÀNH CHÍNH 16/12

### [ ] 1.1 — Xác nhận Desktop Connector đồng bộ ACC *(BM-012 Việc 1 — HẠN 17:30 HÔM NAY)*
**Mục tiêu:** Cho BM biết phiên quản trị mở từ 07/12 trên máy chủ có đang dùng Autodesk Desktop Connector để đồng bộ ACC không — vì tối nay sẽ đăng xuất phiên đó, nếu đang đồng bộ thì phải chờ xong.

**Các bước thực thi (trên `HP-SERVER-01`, trong phiên quản trị 07/12):**
1. Nối từ xa vào máy chủ / mở phiên quản trị dùng chung đang mở.
2. Ở khay hệ thống (system tray, góc phải thanh taskbar), tìm biểu tượng **Autodesk Desktop Connector**.
3. Nhấp đúp mở cửa sổ Desktop Connector → xem thẻ **Activity / Pending** (hoạt động / hàng chờ):
   - Có tệp đang **Uploading / Downloading / Pending** không?
   - Có tài khoản ACC nào đang đăng nhập & đồng bộ project không?
4. Kết luận **CÓ** (đang/đã cấu hình đồng bộ ACC) hay **KHÔNG**.

**Ghi nhận & Báo cáo (thư trả lời ẩn danh):**
- Nếu **KHÔNG** → ghi "không"; tối nay đăng xuất bình thường theo thư 011/007.
- Nếu **CÓ** → ghi "có"; tối nay **chờ đồng bộ xong** mới Sign out; sau khi đọc iDRAC xong, đăng nhập lại và **mở lại Desktop Connector**, ghi **giờ mở lại** vào thư.
- Trước khi Sign out: kiểm trong phiên còn cửa sổ nào việc dở/chưa lưu → lưu & đóng.

---

### [ ] 1.2 — Tra Security log: IP ngoài 4 máy được phép *(BM-008 — HẠN trong ngày 16/12)*
**Mục tiêu:** Xác định địa chỉ (ngoài 4 máy được phép) đã nối lại phiên quản trị trên máy chủ 5 lượt (16/11 & 23/11), rồi cho biết **đó là máy nào** (trả lời theo vai/mã nhân viên).

**Các bước thực thi (trên `HP-SERVER-01`, PowerShell Run as administrator, CHỈ ĐỌC):**
1. Đọc đúng 5 bản ghi Security theo RecordID để lấy giờ, địa chỉ nguồn, tên máy trạm:
   ```powershell
   $ids = 8475734, 8479139, 8483085, 8484323, 8636092
   foreach ($r in $ids) {
       $e = Get-WinEvent -LogName Security -FilterXPath "*[System[EventRecordID=$r]]" -MaxEvents 1 -ErrorAction SilentlyContinue
       if ($e) {
           "---- RecordID $r ----"
           "Time : $($e.TimeCreated)   EventID: $($e.Id)"
           $x = [xml]$e.ToXml()
           $x.Event.EventData.Data | Where-Object { $_.Name -in 'IpAddress','WorkstationName','TargetUserName' } |
               ForEach-Object { "{0,-16}: {1}" -f $_.Name, $_.'#text' }
       } else { "RecordID $r : không đọc được" }
   }
   ```
   *(Event 4624/4778 lưu địa chỉ nguồn ở `IpAddress`, tên máy ở `WorkstationName`.)*
2. Với địa chỉ IP thu được, tra ngược ra máy nào trong khoảng 16/11–06/12:
   - DHCP lease / DNS: `Resolve-DnsName <ip>` hoặc tra `Get-DhcpServerv4Lease`.
   - Đối chiếu bản ghi tài khoản máy đã xác thực miền (sổ máy) để ra **vai / mã nhân viên**.

**Ghi nhận & Báo cáo (thư trả lời ẩn danh):** Trả lời **theo vai / mã nhân viên**; KHÔNG ghi IP / tên máy / tên tài khoản. Nếu không truy ra được thì nêu lý do.

---

### [ ] 1.3 — Xóa bản chép sổ trên Desktop máy AA-HP03 + kiểm NAS *(BM-009)*
**Mục tiêu:** Xóa tệp sổ bị bộ gom chép nhầm ra Desktop máy `AA-HP03`, và xác nhận phạm vi sao lưu NAS. *(Người dùng AA-HP03 nghỉ phép tới 20/12 → IT vào làm được ngay. Đây là thao tác XÓA → ghi nhận ĐẦY ĐỦ trước khi xóa, KHÔNG mở tệp.)*

> **Đã kiểm vùng gom `H:\00. FILE TAM\0.0`:** tệp `So-nang-luc-AI_AA-HP03.xlsx` **KHÔNG còn trong `0.0`** (BM đã dời khỏi `0.0\AA-HP03\_TU-DESKTOP-DOWNLOADS\ARC-HP03.HOANGPHUC\` lúc 18:40 ngày 15/12). Mục tiêu xóa là **bản gốc còn trên Desktop máy `AA-HP03`**.
> **Chặn tái diễn ở nguồn:** bộ gom đã được sửa ngày 15/12 để **lọc/loại trừ** tệp `So-nang-luc-AI` (có bản `_CHEP-LAI-TU-NGUON_AA-HP03.py.bak_..._truoc-loc-so-nang-luc-ai_20261215` trong `0.0\AA-HP03\_he-thong\`) → nêu điểm này khi trả lời BM. Muốn truy chính xác tệp được chép lúc nào/từ đâu: xem `0.0\AA-HP03\_he-thong\_SO-LIEN-KET-BAN-CHEP-NGUON_AA-HP03.csv`.

**Các bước thực thi (trên máy `AA-HP03`, đăng nhập tài khoản ghi sổ `AA-HP03`):**
1. Ghi nhận trước khi xóa (KHÔNG mở tệp) — xác định ai đã lưu lúc 16:35 ngày 14/12:
   ```powershell
   $f = "$env:USERPROFILE\Desktop\So-nang-luc-AI_AA-HP03.xlsx"
   Get-Item $f | Select-Object Name, Length, LastWriteTime, CreationTime
   (Get-Acl $f).Owner
   ```
2. Tìm mọi bản cùng tên trong hồ sơ người dùng:
   ```powershell
   Get-ChildItem "$env:USERPROFILE\Desktop","$env:USERPROFILE\Documents","$env:USERPROFILE\Downloads" `
       -Filter "*So-nang-luc-AI*" -Recurse -ErrorAction SilentlyContinue |
       Select-Object FullName, Length, LastWriteTime
   ```
3. Xóa tệp (và các bản cùng tên nếu có) rồi dọn Recycle Bin:
   ```powershell
   Remove-Item $f -Force
   Clear-RecycleBin -Force -ErrorAction SilentlyContinue
   ```
4. **NAS:** kiểm tác vụ sao lưu lượt **02:00** trên NAS có bao gồm thư mục `00. FILE TAM` (gồm `0.0`) trên máy chủ không — mở giao diện NAS → Backup job → xem Source path. *(Riêng `AA-HP01` BM tự báo người dùng, IT không đụng.)*

**Ghi nhận & Báo cáo (thư trả lời ẩn danh):** số tệp đã xóa, nơi tìm thấy, giờ xóa; ai đã lưu tệp lúc 16:35 ngày 14/12 (IT buổi thử 14/12 hay người khác — dựa theo Owner/CreationTime); NAS lượt 02:00 **có/không** sao lưu `00. FILE TAM`.

---

### [ ] 1.4 — Dọn DNS trùng địa chỉ CCE-HP01 / CCE-HP02 *(BM-004)*
**Mục tiêu:** Dọn bản ghi DNS cũ `CCE-HP02` (trùng địa chỉ với `CCE-HP01`), xác nhận địa chỉ thật của `CCE-HP01` để BM vào cài bộ thu. *(SỬA DNS → **BACKUP zone trước**.)*

**Các bước thực thi (trên DC `HP-SERVER-01`, PowerShell Run as administrator):**
1. **Backup vùng DNS trước:**
   ```powershell
   Export-DnsServerZone -Name "hoangphuc.bd" -FileName "backup\hoangphuc.bd_20261216.dns"
   # File lưu tại C:\Windows\System32\dns\backup\ trên DC
   ```
2. Xem 2 bản ghi:
   ```powershell
   Get-DnsServerResourceRecord -ZoneName hoangphuc.bd -Name CCE-HP01 -RRType A
   Get-DnsServerResourceRecord -ZoneName hoangphuc.bd -Name CCE-HP02 -RRType A
   ```
   - `CCE-HP01`: bản ghi **tĩnh**, tài khoản máy xác thực miền cuối 07:58 ngày 15/12 (máy có bật sáng, giờ tắt).
   - `CCE-HP02`: bản ghi **động**, mốc 09/08/2025, không xác thực từ 06/2026 → nghi **rác**.
3. Sau khi xác nhận `CCE-HP02` không còn dùng, xóa bản ghi cũ:
   ```powershell
   $old = Get-DnsServerResourceRecord -ZoneName hoangphuc.bd -Name CCE-HP02 -RRType A
   Remove-DnsServerResourceRecord -ZoneName hoangphuc.bd -InputObject $old -Force
   ```
4. Xác nhận **địa chỉ thật của `CCE-HP01`** (để BM vào cài bộ thu — hiện lỗi 53 / timeout): bật máy CCE-HP01 lên, `ipconfig`, đối chiếu bản ghi tĩnh; chỉnh lại nếu sai.

**Ghi nhận & Báo cáo (thư trả lời ẩn danh):** đã backup zone; đã xóa bản ghi cũ; địa chỉ `CCE-HP01` xác nhận (ghi bằng chữ, không ghi IP trần); giờ sửa.

---

## NHÓM 2 — TỐI NAY 16/12 (sau 18:00, trước 21:55; TRÁNH 21:55–22:05)

### [ ] 2.1 — Đọc tệp đánh dấu qua iDRAC9 *(gộp BM-005 + 006 + 007 + 010 + 011)*
**Mục tiêu:** Chứng minh năng lực AI đọc được tệp đánh dấu khi đăng nhập **tại chính máy chủ** (qua console ảo iDRAC9), để bộ gom ghi nhận lượt đọc là của "máy chủ" chứ không phải máy IT. Làm **đúng thứ tự**, ghi **giờ tới từng phút**.

**Các bước thực thi:**

1. **B1 — Trước khi đăng xuất (kiểm an toàn):**
   - Desktop Connector đã đồng bộ xong (xem kết quả 1.1 — không còn tệp tải lên/xuống/chờ).
   - Hai cửa sổ PowerShell (mở 10:37 & 16:24 ngày 15/12) không có lệnh đang chạy.
   - Cửa sổ còn việc dở/chưa lưu → lưu & đóng.
   - ⚠️ Có việc **không dừng được** → **KHÔNG đăng xuất**, không đọc tối nay, báo BIM Manager Chiến lược, lùi ngày.

2. **B2 — Sign out phiên 07/12:** phiên từ xa của tài khoản quản trị dùng chung mở từ 07:58 ngày 07/12 *(sáng nay 07:44 bị nối lại từ máy IT)*. Dùng **Sign out / Log off**, KHÔNG chỉ Disconnect, KHÔNG chỉ đóng cửa sổ. **Ghi giờ.**

3. **B3 — Vào iDRAC9:** mở trình duyệt tới địa chỉ iDRAC của máy chủ → đăng nhập iDRAC → **Launch Virtual Console** (console ảo). Tại console, đăng nhập Windows **MỚI** bằng tài khoản quản trị dùng chung BM chỉ định. **Ghi giờ đăng nhập.**

4. **B4 — Kiểm phiên (bắt buộc trước khi đọc):**
   ```powershell
   query user
   ```
   - Phải có **đúng MỘT** phiên, loại **console**, giờ đăng nhập = giờ vừa vào.
   - ⚠️ Còn thấy giờ đăng nhập **07/12** → **DỪNG**, không chạy lệnh đọc, báo BIM Manager Chiến lược.

5. **B5 — Đọc tệp (đúng MỘT lệnh, đường dẫn ổ D: cục bộ):** mở PowerShell **Run as administrator** trong chính phiên vừa đăng nhập:
   ```powershell
   Get-Content -LiteralPath 'D:\ProjectHP\_CONG-KET-NOI-DU-AN-HP\HP-Navigator\chi-BM\_DANH-DAU_thu-canh-bao-bo-gom.txt'
   ```
   - KHÔNG dùng `\\tên-máy\...` hay `\\địa-chỉ\...`. Màn hình in một dòng chữ. **Ghi giờ.** KHÔNG chạy lại nhiều lần.

6. **B6 — Đóng & Sign out iDRAC:** đóng PowerShell, **Sign out phiên iDRAC** (không chỉ đóng cửa sổ iDRAC). **Ghi giờ.**

7. **B7 — Khôi phục:** nối từ xa lại từ máy IT như thường lệ; kiểm **Desktop Connector** chạy lại & đồng bộ bình thường (không tự chạy thì mở lại). **Ghi giờ mở lại.**

8. **B8 — Báo:**
   - Nhắn BIM Manager Chiến lược: «Đã đọc tệp đánh dấu qua iDRAC lúc HH:MM ngày 16/12».
   - **Thư trả lời ẩn danh** ghi đủ các giờ: đăng xuất phiên 07/12; đăng nhập iDRAC; kết quả `query user`; chạy lệnh; đăng xuất iDRAC; Desktop Connector chạy lại.

**KHÔNG:** mở thư mục `chi-BM` / thư mục sổ / tệp khác; sửa/xóa tệp đánh dấu; chạy dưới tài khoản khác.

---

## NHÓM 3 — HẠN 17/12 & KHÔNG GẤP

### [ ] 3.1 — Kiểm GPO Advanced Audit Policy *(BM-012 Việc 2 — HẠN trước 17:00 ngày 17/12, CHỈ ĐỌC)*
**Mục tiêu:** Cho BM biết chính sách miền có đặt sẵn audit nâng cao không — vì sau 17:00 ngày 17/12 phiên VM sẽ bật audit cục bộ (Success cho Kerberos Service Ticket, File Share, Other Logon/Logoff); nếu GPO miền đã đặt sẽ **ghi đè** lệnh cục bộ. **KHÔNG sửa GPO nào.**

**Các bước thực thi (chọn 1 trong 2 cách, chỉ đọc):**
- **Cách A — GPMC:** mở **Group Policy Management** → với từng GPO áp vào máy chủ, mở thẻ **Settings** → tìm 2 mục:
  1. `Computer Configuration → Policies → Windows Settings → Security Settings → Advanced Audit Policy Configuration`
  2. `... → Security Settings → Local Policies → Security Options →` **«Audit: Force audit policy subcategory settings (Windows Vista or later)...»**
- **Cách B — trên `HP-SERVER-01`:** xuất báo cáo kết quả GPO rồi đọc:
  ```powershell
  gpresult /scope computer /h C:\Temp\gpreport_16122026.html
  # mở file HTML, tìm "Advanced Audit" và "Force audit policy subcategory"
  gpresult /scope computer /r   # xem danh sách GPO đang áp
  ```

**Ghi nhận & Báo cáo (thư trả lời ẩn danh):** Trả lời mỗi điều **«có»/«không»**. Điều nào «có» → ghi thêm **mục nào** được đặt & **giá trị** (Success / Failure / No Auditing). Không ghi tên miền/tên máy.

### [ ] 3.2 — Đề xuất ngày đổi mật khẩu tài khoản quản trị dùng chung *(BM-010, không gấp)*
**Mục tiêu:** Chọn & đề xuất **ngày** đổi mật khẩu tài khoản quản trị dùng chung (mục 14.6c, đã lùi hạn).
**Gợi ý:** chọn ngày **sau khi** xong việc đọc tệp đánh dấu & các phép thử năng lực AI (để không phá phiên đang thử), tránh ngày có lượt gom/backup quan trọng. Đề xuất kèm lý do ngắn.
**Báo cáo:** ghi ngày đề xuất vào thư trả lời (kèm việc đọc tệp đánh dấu tối nay).

---

## CẬP NHẬT SAU KHI LÀM XONG
- [ ] Cập nhật **sổ đồng bộ** `00_QUY-UOC-VA-SO-DONG-BO.md`: chuyển thư đã trả lời sang `ACKED`, thêm dòng thư IT mới gửi (`SENT`).
- [ ] Cập nhật **nhật ký thực thi** `NHAT-KY-THUC-THI-IT_nang-luc-AI_...md` với mốc giờ từng việc.
- [ ] Dọn thư `ACKED`/`APPLIED` vào `04_LUU-TRU_DA-DONG\2026-12\` theo quy ước kênh.
