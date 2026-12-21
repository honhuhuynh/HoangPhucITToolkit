# HƯỚNG DẪN TEST TỪNG MÁY — Kiểm & gỡ thông tin đăng nhập quản trị còn lưu (việc BM‑017)

> **Mục đích:** Trên **mỗi máy trạm ngoài 4 máy được phép**, kiểm **3 chỗ có thể còn lưu mật khẩu quản trị**, gỡ nếu có, rồi báo về BM **theo số lượng** (không ghi tên máy).
> **Nguồn yêu cầu:** Thư BM‑Local 017 (15:23 ngày 17/12/2026). **Hạn:** trước ngày ký văn bản xác nhận cổng dữ liệu thật (sớm nhất **thứ Bảy 19/12/2026**).
> **Ngày lập:** 17/12/2026 · **Người thực hiện:** Bộ phận IT (`IT‑HP01‑PC`).

---

## 0. Nguyên tắc bắt buộc (đọc trước khi làm)

1. **Không chặn máy làm việc.** Người dùng chỉ phải **đăng nhập lại ổ mạng 1 lần** bằng tài khoản riêng của họ.
2. **Chạy trong phiên của chính người dùng** cho chỗ ① và ②. Lý do: Credential Manager và ổ mạng lưu cố định là **theo từng người dùng** (mã hóa DPAPI). Nếu đăng nhập bằng tài khoản IT thì **không nhìn thấy** cred của user → kiểm sót.
3. **Giờ làm:** nghỉ trưa hoặc ngoài giờ. **Tránh các khung:** `05:50–06:10`, `12:05–12:15`, `21:55–22:05`.
4. **Bảo mật kênh:** output lệnh có thể hiện tên tài khoản/tên máy chủ — **chỉ dùng tại chỗ**. Khi báo BM **chỉ ghi SỐ LƯỢNG**, tuyệt đối không chép tên tài khoản, tên máy, địa chỉ.
5. Việc này **chỉ xóa cred đã lưu** (không sửa cấu hình hệ thống) → không cần backup; nhưng **ghi lại** nội dung đã gỡ (bảng mục 6) để còn khôi phục nếu cần.

---

## 1. Danh sách máy & phạm vi

**Loại trừ — 4 máy được phép** (PLN‑011 Mục 9.2 — *đang chờ VM xác nhận chính thức*):

| # | Máy được phép |
|---|---|
| 1 | `IT-HP01-PC` |
| 2 | `BM-HP` |
| 3 | `BM-HP-01` |
| 4 | `STR-HP03` |

**Loại trừ thêm — máy test/ảo (không phải máy trạm người dùng):** `VMTEST`, `VM-IT-TEST`, `TEST-HP02`.

**Lấy danh sách máy cần quét** (chạy trên DC hoặc máy IT có RSAT — chỉ đọc):
```powershell
$Allowed   = @('IT-HP01-PC','BM-HP','BM-HP-01','STR-HP03')   # cho VM xac nhan PLN-011 Muc 9.2
$SkipExtra = @('VMTEST','VM-IT-TEST','TEST-HP02')

Import-Module ActiveDirectory
$targets = Get-ADComputer -Filter {Enabled -eq $true} -Properties OperatingSystem,LastLogonDate |
  Where-Object { $_.OperatingSystem -notmatch 'Server' -and $Allowed -notcontains $_.Name -and $SkipExtra -notcontains $_.Name } |
  Sort-Object Name

$online=@(); $offline=@()
foreach ($m in $targets) {
  if (Test-Connection -ComputerName $m.Name -Count 1 -Quiet) { $online += $m.Name } else { $offline += $m.Name }
}
"TONG CAN QUET = {0}" -f $targets.Count
"ONLINE  ({0}): {1}" -f $online.Count,  ($online  -join ', ')
"OFFLINE ({0}): {1}" -f $offline.Count, ($offline -join ', ')
```
→ `TONG CAN QUET` = số máy đưa vào ô "tổng". `OFFLINE` = ô "chưa kiểm được (đang tắt)".

---

## 2. QUY TRÌNH TRÊN TỪNG MÁY (lặp lại cho mỗi máy)

> Đến máy (hoặc phiên user đang đăng nhập). Mở **PowerShell thường** cho Bước 1–2, **PowerShell Admin** cho Bước 3.

### Bước 1 — Chỗ ① Credential Manager (chạy trong phiên user, KHÔNG cần Admin)
```powershell
Write-Host "=== MAY: $env:COMPUTERNAME / user: $env:USERNAME ===" -ForegroundColor Cyan
cmdkey /list
```
**CÒN LƯU nếu:** có dòng `Target: Domain:target=...` gắn **tài khoản quản trị** hoặc **tên máy chủ** (ví dụ trỏ tới máy chủ tệp / máy ảo nội bộ).

### Bước 2 — Chỗ ② Ổ mạng nối lại cố định (KHÔNG cần Admin)
```powershell
net use
Get-ChildItem 'HKCU:\Network' -EA SilentlyContinue | ForEach-Object {
  $d=$_.PSChildName; $p=(Get-ItemProperty $_.PSPath).RemotePath; $u=(Get-ItemProperty $_.PSPath).UserName
  "   {0}: -> {1}   (UserName luu: {2})" -f $d,$p,$u
}
```
**CÒN LƯU nếu:** ổ mạng `\\...` ghi nhớ bằng **tài khoản quản trị** (cột `UserName` không phải tài khoản riêng của user), hoặc `net use` liệt kê ổ cố định dùng cred admin.

### Bước 3 — Chỗ ③ Task/Dịch vụ chạy bằng quản trị (mở PowerShell **Admin**)
```powershell
Write-Host "--- (3a) Task theo lich chay bang tai khoan quan tri ---" -ForegroundColor Yellow
schtasks /query /v /fo LIST | Select-String -Pattern 'TaskName|Run As User'

Write-Host "--- (3b) Dich vu chay bang tai khoan quan tri ---" -ForegroundColor Yellow
Get-CimInstance Win32_Service |
  Where-Object { $_.StartName -and $_.StartName -notmatch 'LocalSystem|LocalService|NetworkService|^NT ' } |
  Select-Object Name, StartName, State | Format-Table -AutoSize
```
**CÒN LƯU nếu:** có task `Run As User` hoặc dịch vụ `StartName` là **tài khoản quản trị dùng chung**.

---

## 3. Gỡ (chỉ khi Bước 1–3 tìm thấy)

```powershell
# (1) Go cred quan tri da luu  (thay <target> bang dong cmdkey tim duoc):
cmdkey /delete:<target>

# (2) Go o mang map bang admin  (user se map lai 1 lan bang tai khoan rieng):
net use <O:> /delete /y
#   (xoa persistence con sot neu con):  reg delete "HKCU\Network\<chu-o>" /f

# (3a) Task -> doi sang chay bang tai khoan RIENG cua user (hoac tat neu khong con dung):
schtasks /change /tn "<TenTask>" /ru "<DOMAIN\taikhoan-rieng>" /rp *
#   hoac:  schtasks /change /tn "<TenTask>" /disable

# (3b) Dich vu -> doi StartName sang tai khoan rieng / tai khoan dich vu:
sc.exe config "<TenDichVu>" obj= "<DOMAIN\taikhoan>" password= "<mk>"
```
Sau khi gỡ: **nhờ người dùng đăng nhập lại ổ mạng 1 lần** bằng tài khoản riêng → xác nhận họ vẫn làm việc bình thường.

---

## 4. Kiểm lại 07:30 sáng hôm sau
Quay lại **mỗi máy đã gỡ**, chạy lại **Bước 1–3**, xác nhận:
- 3 chỗ đã **sạch** (không còn cred/ổ/task admin);
- máy vẫn vào mạng & làm việc bình thường.

> **Riêng máy lúc 10:50 (BM‑017 Mục 1):** sáng 18/12 kiểm lại **đủ cả 3 chỗ** như trên.

---

## 5. Bảng ghi kết quả từng máy (dùng tại chỗ — KHÔNG gửi ra kênh)

| Máy (mã) | Giờ kiểm | ① Cred | ② Ổ mạng | ③ Task/DV | Đã gỡ? | Kiểm lại 07:30 | Ghi chú |
|---|---|:--:|:--:|:--:|:--:|:--:|---|
| | | ☐ | ☐ | ☐ | ☐ | ☐ | |
| | | ☐ | ☐ | ☐ | ☐ | ☐ | |
| | | ☐ | ☐ | ☐ | ☐ | ☐ | |

*(Đánh dấu ✔ ở ô nào "còn lưu". Bảng này lưu nội bộ IT, không đưa vào thư.)*

---

## 6. Mẫu báo cáo SỐ LƯỢNG gửi BM (nội dung thư IT‑014)

```
- Tổng số máy trạm ngoài bốn máy được phép:          ___
- Số máy đã kiểm:                                      ___
- Số máy còn lưu ở chỗ ① (Credential Manager):         ___
- Số máy còn lưu ở chỗ ② (ổ mạng cố định):              ___
- Số máy còn lưu ở chỗ ③ (task/dịch vụ quản trị):       ___
- Số máy đã gỡ:                                         ___
- Số máy chưa kiểm được:  ___  (lý do: đang tắt / người dùng vắng / …)
- Kết quả kiểm lại 07:30 hôm sau:                       ___
```

---

## 7. Phụ lục — Script gộp "1 cú dán" (chỉ đọc) cho mỗi máy

Dán khối này vào **PowerShell Admin trong phiên user** để xem nhanh cả 3 chỗ; kết quả in ra màn hình để đối chiếu mục "CÒN LƯU".

```powershell
Write-Host ("="*60) -ForegroundColor DarkCyan
Write-Host (" MAY: {0}  |  USER: {1}  |  {2}" -f $env:COMPUTERNAME,$env:USERNAME,(Get-Date -Format 'HH:mm dd/MM')) -ForegroundColor Cyan
Write-Host ("="*60) -ForegroundColor DarkCyan

Write-Host "`n[1] CREDENTIAL MANAGER --------------------------------" -ForegroundColor Yellow
cmdkey /list

Write-Host "`n[2] O MANG CO DINH -----------------------------------" -ForegroundColor Yellow
net use
Get-ChildItem 'HKCU:\Network' -EA SilentlyContinue | ForEach-Object {
  $p=(Get-ItemProperty $_.PSPath).RemotePath; $u=(Get-ItemProperty $_.PSPath).UserName
  "   {0}: -> {1}   (UserName: {2})" -f $_.PSChildName,$p,$u
}

Write-Host "`n[3a] TASK CHAY BANG QUAN TRI --------------------------" -ForegroundColor Yellow
schtasks /query /v /fo LIST | Select-String -Pattern 'TaskName|Run As User'

Write-Host "`n[3b] DICH VU CHAY BANG QUAN TRI -----------------------" -ForegroundColor Yellow
Get-CimInstance Win32_Service |
  Where-Object { $_.StartName -and $_.StartName -notmatch 'LocalSystem|LocalService|NetworkService|^NT ' } |
  Select-Object Name, StartName, State | Format-Table -AutoSize

Write-Host "`n>>> Doi chieu: dong nao gan TAI KHOAN QUAN TRI / TEN MAY CHU = CON LUU <<<" -ForegroundColor Green
```

---

## 8. Lưu ý kỹ thuật & an toàn

- **DPAPI / theo từng user:** chỗ ①② chỉ hiện đúng khi chạy trong phiên của người dùng máy đó. RDP bằng tài khoản IT sẽ tạo phiên khác → **không thấy** cred của user. Nếu không vào được phiên user → ghi "chưa kiểm được", kiểm lại sau.
- **Chỗ ③ có thể kiểm từ xa** (cấp máy): nếu muốn rà nhanh toàn mạng chỗ ③, dùng `Invoke-Command -ComputerName <máy> { ... }` với quyền admin — nhưng ①② vẫn phải làm tại phiên user.
- **Không chép bí mật ra kênh:** tên tài khoản, mật khẩu, tên máy chủ, địa chỉ → chỉ giữ nội bộ. Thư BM chỉ số lượng.
- **Không chặn máy, không đổi mật khẩu tài khoản user**, không gỡ ổ mạng hợp lệ của họ — chỉ gỡ phần **dùng tài khoản quản trị**.

---

*Tài liệu nội bộ IT — phục vụ việc BM‑017. Cập nhật danh sách 4 máy được phép khi VM xác nhận PLN‑011 Mục 9.2.*
