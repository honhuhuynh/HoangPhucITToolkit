# SỔ TAY IT: TRIỂN KHAI GPO TRUY CẬP `http://navigator.hoangphuc.bd` (DNS, VPN ROUTE, CHROME/EDGE)

* **Ngày lập / cập nhật:** 07/12/2026
* **Domain:** `hoangphuc.bd` — Domain Controller / Web Server: `HP-SERVER-01` (`192.168.20.20`)
* **Phạm vi áp dụng:** Máy trạm Windows trong domain `hoangphuc.bd` (bao gồm máy bật HMA VPN ở VLAN 10 `192.168.10.x`)
* **Thư mục mã nguồn GPO trên máy IT:** `c:\Users\HP\Desktop\TEST antigravity\01_Projects\HP-Navigator\GPO\`
* **GPO liên quan trên AD:**
  * `GPO_HP_Navigator_AutoOpen` (`{80ed4b41-dede-442b-a6dc-c4b52d29ea0f}`)
  * `HP-DNS-NoiBo` (`{67723cf5-b27b-4338-9708-d785f835ce77}`)

---

## 1. Bối cảnh & Nguyên nhân sự cố đã xử lý

1. **Máy bật HMA VPN không vào được IP nội bộ VLAN 20 (`192.168.20.20`):**
   * Khi HMA VPN kết nối, VPN chiếm DNS (`100.123.0.1`) và kéo lưu lượng mặc định qua tunnel, làm truy vấn tên nội bộ `navigator.hoangphuc.bd` thất bại hoặc gói tin đi tới `192.168.20.20` bị timeout.
   * **Giải pháp:**
     * Bổ sung route tĩnh bền vững `192.168.20.0 mask 255.255.255.0 -> 192.168.10.1` (`metric 1`) chỉ cho card mạng vật lý VLAN 10 (`192.168.10.*`), tự bỏ qua máy thuộc VLAN 20 (`192.168.20.*`) và không đụng dải `192.168.10.0`.
     * Cấu hình **NRPT DNS** (`.hoangphuc.bd` và `hoangphuc.bd` → `192.168.20.20`) + ghi dự phòng `192.168.20.20 navigator.hoangphuc.bd` vào `hosts`.
2. **Chrome / Edge tự chuyển `navigator.hoangphuc.bd` thành `https://` (`ERR_TIMED_OUT`):**
   * Server `HP-SERVER-01` chỉ chạy IIS HP Navigator trên HTTP cổng `80` (`navigator.hoangphuc.bd`) và `8080`, cổng `443` bị firewall drop. Chrome hiện đại (v158) tự nâng cấp lên `https://` gây `ERR_TIMED_OUT`.
   * **Giải pháp:** Thêm policy **`HttpAllowlist`** (`REG_SZ`) cho Chrome và Edge (`navigator.hoangphuc.bd`, `[*.]hoangphuc.bd`, `192.168.20.20`) và tắt Secure DNS (`DnsOverHttpsMode = off`).
3. **Lỗi trong `GPO_HP_Navigator_AutoOpen` cũ:**
   * `Edge\URLAllowlist\1` bị dư ký tự Tab (`0x09`) trước `hpnav:*`.
   * `AutoLaunchProtocolsFromOrigins` bị đặt `Delete` và sai Key Path / Value Name nên không tự mở giao thức `hpnav:`.
   * **Giải pháp:** Xóa ký tự Tab ẩn, sửa `AutoLaunchProtocolsFromOrigins` về `Update` (`Key Path`: `SOFTWARE\Policies\Google\Chrome`, `Value Name`: `AutoLaunchProtocolsFromOrigins`, JSON hợp lệ với 1 cặp `[...]`).
4. **Lỗi font tiếng Việt & điều kiện bookmark trong `Set-HPNavigator.ps1`:**
   * Dùng escape JSON `Ho\u00e0ng Ph\u00fac`, lưu file `.ps1` chuẩn **UTF-8 BOM (`EF BB BF`)** tương thích PowerShell 5.1, bỏ qua giá trị rỗng `'[]'`, và bỏ ghi file log CSV theo yêu cầu.
5. **Lưu ý về Google Workspace Cloud Policy (`@hoangphuclighting.com`):**
   * Các profile Chrome đăng nhập `@hoangphuclighting.com` nhận Cloud User Policy từ Google Workspace Admin (`asia.edu.vn`, ID `C03padzer`) chặn các trang nội bộ `chrome://policy`, `chrome://net-internals`, `chrome://flags`...
   * Khi kiểm tra GPO trên máy trạm, dùng **Microsoft Edge (`edge://policy`)**, **Chrome chế độ Khách (Guest)**, hoặc lệnh `reg query "HKLM\SOFTWARE\Policies\Google\Chrome" /s`.

---

## 2. Thành phần cấu hình & Script

### A. Script cục bộ (`01_Projects\HP-Navigator\GPO\`)

| Tệp | Vai trò | Ghi chú |
| :--- | :--- | :--- |
| `New-HPDnsGpo.ps1` | Tạo/cập nhật GPO `HP-DNS-NoiBo` trên DC (NRPT `.hoangphuc.bd`, `hoangphuc.bd -> 192.168.20.20`; Chrome & Edge `DnsOverHttpsMode = off`, `HttpAllowlist`). | UTF-8 BOM, hỗ trợ `-WhatIf`. |
| `Set-HPNavigator.ps1` | Startup Script chạy dưới quyền `SYSTEM`: cập nhật `hosts`, thêm route LAN `192.168.20.0/24` qua gateway VLAN 10, gắn `ManagedBookmarks`/`ManagedFavorites` (`Hoàng Phúc / HP Navigator`) và `HttpAllowlist`. | UTF-8 BOM, hỗ trợ `-CheckOnly`, `-SkipBrowser`; đã bỏ ghi log CSV. |
| `_backup_20261207\` | Lưu bản gốc trước khi chỉnh sửa (`New-HPDnsGpo.ps1`, `Set-HPNavigator.ps1`, `Set-HPNavigator.ps1.bak_1515`). | Không xóa thư mục backup. |

### B. Trạng thái hai GPO trên `HP-SERVER-01` (kiểm tra lúc 15:25 ngày 07/12/2026)

1. **`GPO_HP_Navigator_AutoOpen`** (`{80ed4b41-dede-442b-a6dc-c4b52d29ea0f}`, `Version: C=179/U=0`)
   * **Startup Script:** đã gắn `Set-HPNavigator.ps1` (tham số chạy: `-NoProfile -ExecutionPolicy Bypass -File Set-HPNavigator.ps1`).
   * **Preferences → Registry (`HKLM`):**
     * `SOFTWARE\Policies\Google\Chrome` → `AutoLaunchProtocolsFromOrigins` (`REG_SZ`):
       `[{"allowed_origins":["http://navigator.hoangphuc.bd","http://192.168.20.20","http://192.168.20.20:8080"],"protocol":"hpnav"}]`
     * `Chrome\URLAllowlist` & `Edge\URLAllowlist`: `1 = hpnav:*`, `2 = hpnav://*`, `3 = zalo:*`, `4 = zalo://*` (đã sạch ký tự Tab).
     * `Chrome\HttpAllowlist` & `Edge\HttpAllowlist`: `1 = navigator.hoangphuc.bd`, `2 = [*.]hoangphuc.bd`, `3 = 192.168.20.20`.
   * **OU đang link (4 OU):**
     * `hoangphuc.bd/HoangPhuc/Test` *(vừa thêm để thí điểm)*
     * `hoangphuc.bd/HoangPhuc/PhongThietKe`
     * `hoangphuc.bd/HoangPhuc/PhongThietKe-BIM`
     * `hoangphuc.bd/HoangPhuc/PhongDuAn-BIM`

2. **`HP-DNS-NoiBo`** (`{67723cf5-b27b-4338-9708-d785f835ce77}`, `Version: C=6/U=0`)
   * **NRPT DNS (`Machine\Registry.pol`):** `.hoangphuc.bd` và `hoangphuc.bd` → `192.168.20.20`.
   * **Chrome & Edge (`Machine\Registry.pol`):** `DnsOverHttpsMode = off`, `HttpAllowlist\1 = navigator.hoangphuc.bd`.
   * **OU đang link:** *(chưa link — sẵn sàng link vào `OU=Test` và các OU phòng ban)*.

---

## 3. Nhật ký kiểm tra & triển khai (07/12/2026)

| Thời gian | Hạng mục | Kết quả / Ghi nhận |
| :--- | :--- | :--- |
| 13:21 – 13:23 | Backup & cập nhật `Set-HPNavigator.ps1`, `New-HPDnsGpo.ps1` | Lưu backup vào `_backup_20261207\`. Bổ sung `Ensure-LanRoute20`, `HttpAllowlist`, UTF-8 BOM (`EF BB BF`), AST `ParseErrors = 0`. |
| 13:49 – 13:52 | Kiểm tra sức khỏe server `HP-SERVER-01` (`192.168.20.20`) | CPU `8%`, RAM trống `50.32/127.53 GB`, `C:` trống `85.3%`, `D:` trống `45.9%`; 34 phiên SMB đang mở; tất cả dịch vụ (`NTDS`, `DNS`, `LanmanServer`, `W3SVC`, `Netlogon`, `DFSR`, `Kdc`) `Running`; web `/`, `/drive/`, `:8080` đều trả `200`. Không restart server trong giờ làm việc. |
| 13:59 – 14:29 | Chỉnh sửa `GPO_HP_Navigator_AutoOpen` | Xóa byte `09` (Tab) ở `Edge\URLAllowlist\1`; sửa `AutoLaunchProtocolsFromOrigins` (Chrome); thêm `HttpAllowlist` (`1..3`) cho Chrome & Edge. Xác nhận `versionNumber = 178`, `GPT.INI Version = 178`, `BadWhitespaceCount = 0`. |
| 14:35 – 14:52 | Kiểm tra trên máy IT (`IT-HP01-PC`) | Giải mã Cloud Policy `Profile 27` phát hiện Google Workspace Admin chặn `chrome://policy`, `chrome://net-internals`. Chạy `Set-HPNavigator.ps1` quyền Admin trên `IT-HP01-PC`: `Http = 200`, `DnsAnswer = 192.168.20.20`, `Hosts = ok`, `Route = ok`, `Chrome = ok`, `Edge = ok`. |
| 15:15 | Cập nhật `Set-HPNavigator.ps1` bỏ tạo log CSV | Backup `Set-HPNavigator.ps1.bak_1515`, bỏ `-LogDir`, `-LocalLogDir`, `Export-Csv`. Kiểm tra `-CheckOnly`: không ghi CSV mới, `Http = 200`. |
| 15:19 – 15:21 | Tạo GPO `HP-DNS-NoiBo` trên `HP-SERVER-01` | Chạy `powershell -NoProfile -ExecutionPolicy Bypass -File .\New-HPDnsGpo.ps1 -WhatIf` rồi chạy thật; xác nhận tạo `{67723cf5-b27b-4338-9708-d785f835ce77}` với 2 NRPT rule và `Registry.pol` chuẩn. |
| 15:25 | Gắn Startup Script & link `OU=Test` | Đã gắn `Set-HPNavigator.ps1` vào `GPO_HP_Navigator_AutoOpen` (`C=179`) và link vào `OU=Test`. |

---

## 4. Việc cần làm tiếp & Cách kiểm tra nghiệm thu

1. **Link `HP-DNS-NoiBo` vào `OU=Test`** (trong `gpmc.msc` → chuột phải `OU=Test` → *Link an Existing GPO...* → chọn `HP-DNS-NoiBo`).
2. **Test trên 1 máy trong `OU=Test` (`VM-IT-TEST` hoặc `VM-TEST`):**
   * Chạy `gpupdate /force`, **khởi động lại máy 1 lần** để chạy Startup Script `Set-HPNavigator.ps1`.
   * Kiểm tra:
     * `Get-DnsClientNrptPolicy` → thấy `.hoangphuc.bd` và `hoangphuc.bd` trỏ `192.168.20.20`.
     * `route print 192.168.20.*` → thấy `192.168.20.0 255.255.255.0 192.168.10.1` (`Metric 1` persistent).
     * Mở **Edge → `edge://policy`** (hoặc **Chrome Khách → `chrome://policy`**) → thấy `DnsOverHttpsMode`, `HttpAllowlist`, `ManagedBookmarks`, `AutoLaunchProtocolsFromOrigins`.
     * Bật **HMA VPN**, gõ thẳng `navigator.hoangphuc.bd` → mở thẳng `http://navigator.hoangphuc.bd/` và bấm mở thư mục `hpnav:` không lỗi.
3. **Mở rộng sang các OU phòng ban:**
   * Sau khi `OU=Test` đạt, link cả **`HP-DNS-NoiBo`** và **`GPO_HP_Navigator_AutoOpen`** sang các OU còn thiếu (`PhongKeToan`, `PhongDuAn`, `Phong_KeToan_PhapLys_BIM`, `TEST1`) và link `HP-DNS-NoiBo` vào `PhongThietKe`, `PhongThietKe-BIM`, `PhongDuAn-BIM`.
   * **Tuyệt đối không link** lên `OU=Domain Controllers` hoặc gốc `DC=hoangphuc,DC=bd`.
   * Các máy ở `CN=Computers` (`BM-HP`, `BM-HP-01`, `ES-HP03-PC`, `IT-HP01-PC`) cần chuyển vào đúng OU hoặc chạy tay script quyền Admin.

---

## 5. Bảo trì server ngoài giờ làm việc (Ghi chú riêng)

Khi kiểm tra `HP-SERVER-01` ghi nhận 2 điểm nền không gây gián đoạn user hiện tại nhưng nên xử lý ngoài giờ:
1. Event `NETLOGON 5774` lặp lại mỗi 4 giờ do DNS zone `hoangphuc.bd` và `_msdcs.hoangphuc.bd` vẫn còn bản ghi `NS` cũ trỏ về `hp-revit-01.hoangphuc.bd` (`192.168.20.30`).
2. NIC `vEthernet (vSwitch-External-10Gbps)` trên `HP-SERVER-01` đang có DNS phụ `8.8.8.8` (`{192.168.20.20, 8.8.8.8}`) — nên chỉ giữ DNS nội bộ trên NIC của DC (`8.8.8.8`/`8.8.4.4` đã có sẵn ở DNS Forwarders).

---

## 6. Lệnh quay lui (Rollback)

* **Tắt GPO khẩn cấp:** Trong `gpmc.msc`, chuột phải link `HP-DNS-NoiBo` (hoặc `GPO_HP_Navigator_AutoOpen`) dưới OU tương ứng → bỏ chọn **Link Enabled**.
* **Khôi phục `hosts` trên máy trạm:** File `hosts` gốc được tự động sao lưu tại `C:\Windows\System32\drivers\etc\hosts.hp-backup`.
* **Chạy kiểm tra cục bộ không sửa máy:**
  ```powershell
  powershell -NoProfile -ExecutionPolicy Bypass -File "c:\Users\HP\Desktop\TEST antigravity\01_Projects\HP-Navigator\GPO\Set-HPNavigator.ps1" -CheckOnly
  ```
