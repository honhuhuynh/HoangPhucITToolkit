# Sổ Tay IT Hoàng Phúc: Mở Cổng 445 Máy User & Tường Lửa Máy VM

Tài liệu hướng dẫn chuẩn để:
1. **Máy User (`192.168.10.x`)** không bị chặn cổng `445` (SMB) khi sử dụng **Kaspersky Free** và **HMA VPN**.
2. **Máy VM / Server (`192.168.20.x`)** không bị tường lửa chặn khi nhận kết nối từ lớp mạng `192.168.10.0/24`.

---

## Phần 1: Cấu hình máy User (không chặn cổng 445)

### 1. Cấu hình Kaspersky Free (thêm địa chỉ tin tưởng)
*(Lưu ý: Kaspersky Free không có module Firewall/Packet rules, nhưng cần đưa địa chỉ nội bộ vào danh sách tin tưởng để không can thiệp kết nối.)*

1. Mở **Kaspersky Free** → **Thiết lập bảo mật** → **Thiết lập mạng**.
2. Kéo xuống phần **Quét kết nối được mã hóa** (ngay phía trên mục *Máy chủ proxy*), tìm 3 dòng chữ màu xanh liền nhau:
   - *Tên miền có lỗi quét*
   - **`Cấu hình địa chỉ được tin tưởng`** ← **Bấm vào dòng này**
   - *Cấu hình ứng dụng được tin tưởng*
3. Trong cửa sổ **Cấu hình địa chỉ được tin tưởng**:
   - Bấm **Thêm** → nhập `192.168.20.30` (có thể thêm luôn `*.hoangphuc.bd` và `192.168.20.*` / `192.168.10.*`).
   - Bấm **Lưu**.

*(Nếu dùng bản Kaspersky trả phí có **Firewall**: vào `Firewall → Packet rules`, thêm rule `Allow` cho `192.168.20.30`, `192.168.10.0/24`, `192.168.20.0/24` cổng TCP `445` và đưa lên **trên cùng** danh sách.)*

---

### 2. Cấu hình HMA VPN (`Tùy chọn / Preferences`)
1. Vào mục **Quyền riêng tư (Privacy)**:
   - **Tắt** `Activate Kill Switch` (bỏ tick).
   - **Tắt** `App Kill Switch` (bỏ tick).
2. Vào mục **Kết nối (Connection)**:
   - Đặt mạng `hoangphuc.bd` ở trạng thái **`RIÊNG TƯ`** (Private).
   - Nếu dùng chế độ tự động kết nối ngoài văn phòng: tick **`Loại trừ mạng riêng`** để HMA không tự bật khi cắm mạng công ty.

---

### 3. Thêm Route tĩnh (Static Route) trên máy User
Giúp lưu lượng nội bộ (`192.168.10.x` và `192.168.20.x`) luôn đi thẳng qua card mạng LAN của công ty thay vì bị kéo vào đường hầm VPN, đồng thời tránh lỗi lệch đường đi/về (asymmetric routing).

Mở **Command Prompt (Run as Administrator)** và chạy (nhớ gõ **địa chỉ IP Gateway thật**, **không** gõ dấu ngoặc nhọn `< >`, nếu không `cmd` sẽ báo lỗi *"The system cannot find the file specified"*):
```cmd
:: Kiểm tra Default Gateway của card LAN trước nếu cần (thường là 192.168.10.1)
ipconfig

:: Thêm route vĩnh viễn (-p = Persistent) sang VLAN Server qua Gateway LAN (CHỈ add 192.168.20.0, KHÔNG add 192.168.10.0 để tránh mất kết nối nội bộ cùng VLAN 10)
route -p add 192.168.20.0 mask 255.255.255.0 192.168.10.1 metric 1
```
*(Nếu Default Gateway của máy khác `192.168.10.1`, thay bằng đúng IP Gateway trên card mạng dây; hoặc chạy nhanh bằng **PowerShell (Admin)** để tự động lấy Gateway không cần gõ tay:)*
```powershell
$gw = (Get-NetRoute -DestinationPrefix '0.0.0.0/0' | Where-Object { $_.NextHop -ne '0.0.0.0' } | Sort-Object RouteMetric | Select-Object -First 1).NextHop
route -p add 192.168.20.0 mask 255.255.255.0 $gw metric 1
```

---

### 4. Đảm bảo Windows Firewall & dịch vụ SMB trên máy User đang mở
Mở **PowerShell (Run as Administrator)** nếu máy User vẫn bị Windows chặn 445:
```powershell
# Đổi profile mạng từ Public sang Private (nếu bị nhảy sang Public)
Get-NetConnectionProfile | Where-Object { $_.NetworkCategory -eq 'Public' } | Set-NetConnectionProfile -NetworkCategory Private

# Bật File and Printer Sharing trên Domain và Private
netsh advfirewall firewall set rule group="File and Printer Sharing" new enable=Yes profile=domain,private

# Đảm bảo dịch vụ LanmanServer (SMB) đang chạy
Set-Service LanmanServer -StartupType Automatic
Start-Service LanmanServer
```

---

## Phần 2: Cấu hình tường lửa máy VM (`192.168.20.x`) nhận kết nối từ `192.168.10.0/24`

Các rule mặc định của Windows trên máy VM (dải `192.168.20.x`) thường chỉ cho phép **`Local subnet`** (`192.168.20.0/24`), nên mặc định sẽ chặn gói tin từ lớp `192.168.10.x`.

### 1. Mở cổng trên Windows Defender Firewall của máy VM
Chạy trên máy VM bằng **PowerShell / CMD (Run as Administrator)**:
```powershell
netsh advfirewall firewall add rule name="Allow-VLAN10-To-VLAN20" dir=in action=allow protocol=TCP localport=445,135,5985 remoteip=192.168.10.0/24,192.168.20.0/24 profile=any
```
Hoặc chỉnh bằng giao diện `wf.msc`:
1. Mở **Windows Defender Firewall with Advanced Security** (`wf.msc`) → **Inbound Rules**.
2. Tìm rule **File and Printer Sharing (SMB-In)** → **Properties** → tab **Scope**.
3. Ở mục **Remote IP address**, chọn *These IP addresses* → **Add** → nhập `192.168.10.0/24` (giữ cả `Local subnet`).

### 2. Nếu máy VM có cài Kaspersky
- **Kaspersky Free:** Thêm `192.168.10.*` vào **Cấu hình địa chỉ được tin tưởng** (giống Phần 1 mục 1).
- **Kaspersky bản có Firewall:** Thêm Packet Rule **Allow** cho `Remote address = 192.168.10.0/24` và đẩy lên **trên cùng** danh sách.

### 3. Kiểm tra Policy trên Router / Firewall trung tâm (giữa VLAN 10 và VLAN 20)
Đảm bảo Firewall mạng (FortiGate/Router) có policy cho phép:
- **Source:** `192.168.10.0/24` ↔ **Destination:** `192.168.20.0/24`
- **Service:** `SMB (TCP 445)`, `RPC (TCP 135)`, `WinRM (TCP 5985)`, `RDP (TCP 3389)` (hoặc `ALL` nội bộ).

### 4. Lệnh kiểm tra nhanh từ máy `192.168.10.x` sang máy VM
```powershell
Test-NetConnection 192.168.20.30 -Port 445
```
- `PingSucceeded: True` nhưng `TcpTestSucceeded: False` → đang bị chặn ở **Windows Firewall** hoặc **Kaspersky** trên máy VM.
- Cả hai đều `False` → kiểm tra **Policy trên Router / Firewall trung tâm**.

---

## Phần 3: Cách kiểm tra & mở port 445 trên 1 máy bất kỳ

### 1. Kiểm tra ngay trên chính máy cần kiểm tra
Mở **PowerShell** hoặc **CMD (Admin)** trên máy đó:
```powershell
# 1. Kiểm tra máy có đang lắng nghe cổng 445 không (phải có LISTENING ở 0.0.0.0:445)
netstat -ano | findstr ":445"

# 2. Kiểm tra dịch vụ LanmanServer (SMB Server) có đang Running không
Get-Service LanmanServer

# 3. Kiểm tra Network Profile (nếu đang là Public thì sẽ bị chặn 445)
Get-NetConnectionProfile

# 4. Kiểm tra các Inbound Rule liên quan đến SMB-In (445) có đang bật không
Get-NetFirewallRule -DisplayGroup "File and Printer Sharing" | Select-Object DisplayName, Enabled, Profile, Action
```

### 2. Kiểm tra từ máy khác (ví dụ từ máy IT quét sang máy nhân viên/VM)
Mở **PowerShell** trên máy kiểm tra và thay `<IP_MAY_DICH>` (ví dụ `192.168.10.38`):
```powershell
# Cách 1: Dùng PowerShell chuẩn
Test-NetConnection 192.168.10.38 -Port 445

# Cách 2: Quét nhanh (timeout 1.5 giây, không phải chờ lâu nếu bị drop)
$t = New-Object Net.Sockets.TcpClient
$ar = $t.BeginConnect("192.168.10.38", 445, $null, $null)
if ($ar.AsyncWaitHandle.WaitOne(1500, $false) -and $t.Connected) { "445 OPEN" } else { "445 CLOSED/FILTERED" }
$t.Close()
```
*(Nếu `445 OPEN` nhưng `Test-Path \\<IP>\D$` báo `Access is denied`, thử bằng FQDN `\\<TenMay>.hoangphuc.bd\D$` hoặc lưu tài khoản `HOANGPHUC\administrator` trong Credential Manager.)*

### 3. Lệnh mở nhanh port 445 nếu thấy đang đóng
Chạy bằng **PowerShell (Run as Administrator)** trên máy cần mở:
```powershell
Get-NetConnectionProfile | Where-Object { $_.NetworkCategory -eq 'Public' } | Set-NetConnectionProfile -NetworkCategory Private
Set-Service LanmanServer -StartupType Automatic
Start-Service LanmanServer
netsh advfirewall firewall set rule group="File and Printer Sharing" new enable=Yes profile=domain,private
netsh advfirewall firewall add rule name="Allow-SMB-445-LAN" dir=in action=allow protocol=TCP localport=445 remoteip=192.168.10.0/24,192.168.20.0/24 profile=any
```
