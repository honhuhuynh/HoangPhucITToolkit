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
