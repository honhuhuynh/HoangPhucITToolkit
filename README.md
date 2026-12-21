# HoangPhucITToolkit

**Ứng dụng Desktop quản trị IT hàng ngày** tại Công ty TNHH MTV Hoàng Phúc (Bình Dương).

## ✨ Tính năng

### 1. Thông tin Hệ thống
- Thông tin CPU, RAM, Motherboard, Disk, GPU
- Thông tin hệ điều hành, Domain, hostname
- Uptime máy, tên đăng nhập hiện tại
- Copy thông tin ra clipboard

### 2. Kiểm tra Bản quyền Windows
- Trạng thái kích hoạt Windows (via `slmgr.vbs`)
- License Key từ Registry
- Ngày cài đặt, ngày hết hạn bản quyền (nếu có)

### 3. Thông tin Mạng
- Danh sách Network Adapters (IP, MAC, Gateway, DNS)
- IP Public (qua ipify API)
- Ping test đến máy chủ bất kỳ

### 4. Công cụ Quản trị
- **PC cục bộ:**
  - Mở nhanh công cụ Windows (Device Manager, Disk Management, Services, Event Viewer, Task Scheduler, Registry Editor, System Properties)
  - Chạy `gpupdate /force`
  - Xem danh sách Services (tìm kiếm, restart)
  - Xem phần mềm đã cài đặt
  - Quản lý drive letter: mô phỏng hoặc gỡ nhiều ký tự (ví dụ `D,E,F`) khỏi This PC và gán lại từng partition; thao tác này chỉ ẩn đường dẫn ổ đĩa, không phải biện pháp chặn truy cập bảo mật và không xóa dữ liệu.
  - Chặn/mở chặn USB lưu trữ: vô hiệu hóa ổ USB đang kết nối ngay; policy chặn USB mới có hiệu lực sau khi khởi động lại Windows. Không ảnh hưởng bàn phím, chuột hoặc thiết bị USB khác.
  - Khi mở chặn, khôi phục giá trị policy ban đầu và bật lại những ổ USB mà ứng dụng đã vô hiệu hóa; policy do Domain/Group Policy quản lý có thể ghi đè cấu hình.
  - Quản lý Windows User Profile: hiển thị danh sách ngay, tính dung lượng file nền theo từng profile và cho phép xóa profile lỗi/không còn dùng trên máy hiện tại; junction/reparse point được bỏ qua khi tính dung lượng. Profile đang nạp, profile hệ thống và đường dẫn ngoài thư mục Users chuẩn được bảo vệ. Xóa profile không xóa tài khoản Domain/AD.
  - Bật/tắt tài khoản local trên máy hiện tại; chặn tắt user đang chạy Toolkit và quản trị local cuối cùng đang hoạt động. Không tác động tài khoản Domain/AD.
  - Đặt lại mật khẩu tài khoản local trên máy hiện tại bằng mật khẩu mới nhập hai lần và tuân theo chính sách mật khẩu Windows; không hỗ trợ đổi mật khẩu Domain/AD và không cho đặt mật khẩu trống. Đặt lại mật khẩu không tự bật tài khoản bị tắt.

- **Sửa lỗi 1-Click (Helpdesk):**
  - Mở khóa File Sharing & Cổng 445 (SMB): Sửa lỗi máy bị tắt share, chặn cổng 445 (khắc phục lỗi HP Drive Opener báo đỏ không mở được ổ đĩa C$, D$).
  - Tự động kích hoạt các dịch vụ mạng (LanmanServer, Workstation, NetBIOS, Discovery), mở Firewall Port 445/139, chuyển Network Profile sang Private.
  - Cấu hình Registry `LocalAccountTokenFilterPolicy = 1` và `AutoShareWks = 1` để cho phép tài khoản Local Admin truy cập các ổ đĩa ẩn `C$`, `D$` từ xa qua mạng LAN.
  - Hỗ trợ mở khóa máy cục bộ (1-Click), mở khóa máy từ xa qua WMI/WinRM trong mạng LAN, xuất file script batch tự động nâng quyền (.bat) để chép qua USB/gửi Zalo, và sao chép lệnh PowerShell 1-dòng mở khóa tức thì.
  - Sửa lỗi kẹt lệnh in (Print Spooler) & sửa lỗi kết nối máy in LAN (0x0000011b).
  - Reset card mạng, Flush DNS, khắc phục tàng hình trong LAN (Network Discovery).
  - Reset Windows Update, đồng bộ thời gian HTTPS, phục hồi hệ thống (SFC/DISM).

- **Tra cứu Domain/AD (Chỉ đọc):**
  - Tra cứu thông tin User AD (tên, phòng ban, email, trạng thái khóa, hết hạn MK)
  - Tra cứu máy tính trong AD (tên, OU, last logon, OS)

- **Kết nối Server:**
  - Thêm/xóa server vào danh sách (lưu file JSON)
  - Ping server
  - Mở RDP
  - Test port TCP

## 🛠 Tech Stack

| Thành phần | Công nghệ |
|---|---|
| Framework | .NET 8.0 (WPF, `net8.0-windows`) |
| Architecture | MVVM — Prism.DryIoc |
| UI Theme | Material Design In XAML |
| Logging | Serilog (file log tại `%AppData%\HoangPhucITToolkit\Logs\`) |
| WMI | System.Management |
| Active Directory | System.DirectoryServices.AccountManagement |

## 📋 Yêu cầu

- Windows 10/11 hoặc Windows Server 2019+
- .NET 8.0 Desktop Runtime
- Quyền **Administrator** (app tự yêu cầu khi khởi động)
- Máy thuộc Domain (cho tính năng AD Lookup)

## 🚀 Build & Run

```powershell
cd HoangPhucITToolkit
dotnet build
dotnet run
```

Hoặc publish dạng self-contained:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true
```

## 📁 Cấu trúc thư mục

```
HoangPhucITToolkit/
├── Converters/          # Value Converters cho XAML binding
├── Models/              # Data models (SystemInfo, License, Network, AD, Server)
├── Resources/           # XAML styles, resource dictionaries
├── Services/            # Business logic services
│   └── Interfaces/      # Service interfaces (DI)
├── ViewModels/          # MVVM ViewModels (BindableBase, DelegateCommand)
├── Views/               # XAML Views (UserControl, MainWindow)
├── App.xaml             # Prism Application + MaterialDesign theme
├── app.manifest         # UAC Administrator request
├── appsettings.json     # App configuration
└── HoangPhucITToolkit.csproj
```

## ⚠ Lưu ý bảo mật

- App **KHÔNG** thực hiện bất kỳ hành động phá hủy nào (xóa dữ liệu, format, bypass license)
- AD Lookup hoạt động ở chế độ **CHỈ ĐỌC** — không tạo/sửa/xóa user hoặc máy
- Dữ liệu server list lưu cục bộ tại `%AppData%\HoangPhucITToolkit\servers.json`
- Log file lưu tại `%AppData%\HoangPhucITToolkit\Logs\`

---

**© 2026 Công ty TNHH MTV Hoàng Phúc** — IT Department
