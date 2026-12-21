# SỔ TAY IT: XỬ LÝ PHẦN MỀM ĐÒI QUYỀN ADMIN (UAC) CHO USER THƯỜNG (HTKK, MISA)

**Ngày ghi nhận:** `2026-12-14`  
**Áp dụng thực tế:** Máy `KT-HP01-PC` (User `FA-HP01@hoangphuc.bd`)  
**Phần mềm đã xử lý thành công:** `HTKK` (`HTKK.exe`), `MISA SME 2023` (`MISA.SME2023.exe`), `MISA SME.NET 2017` (`MISA SME.NET 2017.exe`).

---

## 1. Triệu chứng & Nguyên nhân
- **Triệu chứng:** Khi user Standard (không có quyền Local Administrator) mở phần mềm, Windows bật hộp thoại **User Account Control (UAC)** yêu cầu nhập tài khoản Admin (`Domain: HOANGPHUC` — *"The requested operation requires elevation"*).
- **Nguyên nhân:**
  1. Shortcut `.lnk` trên Desktop đang tích sẵn **Run as administrator** (*Properties → Shortcut → Advanced...* hoặc tab *Compatibility*).
  2. File `.exe` của hãng (như MISA, HTKK) được biên dịch kèm manifest `requireAdministrator`, hoặc trong Registry `HKLM\...\AppCompatFlags\Layers` có cờ `RUNASADMIN`.
  3. Phần mềm cần ghi dữ liệu/log trực tiếp vào thư mục cài đặt (`C:\Program Files (x86)\...`, `C:\MISA JSC\...`).

---

## 2. Quy trình xử lý chuẩn (Không cấp quyền Local Admin toàn máy cho user)

### Bước 1: Cấp quyền `Modify` riêng trên thư mục cài đặt phần mềm
- Chuột phải vào **thư mục gốc** của phần mềm (ví dụ `C:\Program Files (x86)\HTKK`, `C:\MISA JSC\...`) → **Properties → Security → Edit**.
- Thêm user (ví dụ `FA-HP01`) hoặc nhóm `Users` → tích quyền **`Modify`** → **OK** để phần mềm lưu dữ liệu, cấu hình bình thường dưới quyền user thường.

### Bước 2: Gỡ cờ `Run as administrator` trên Shortcut Desktop
- Chuột phải icon phần mềm trên Desktop → **Properties**:
  - Tab **Shortcut → Advanced...** → bỏ tích **`Run as administrator`**.
  - Tab **Compatibility** → bỏ tích **`Run this program as an administrator`** (nếu có).
- *(Nếu shortcut nằm trong `C:\Users\Public\Desktop` bị khóa không cho user sửa, có thể tạo shortcut mới trực tiếp từ file `.exe` ra `Desktop` của user).*

### Bước 3: Gắn cờ `~ RUNASINVOKER` để Windows bỏ qua đòi UAC

> [!IMPORTANT]
> **Lưu ý phân biệt `HKCU` và `HKLM`:**
> - Nếu chạy trong **PowerShell/CMD Admin** (tài khoản Admin khác với user đang đăng nhập), **bắt buộc dùng `HKLM`** (áp dụng toàn máy). Nếu dùng `HKCU` trong cửa sổ Admin, Windows sẽ ghi nhầm vào profile của Admin thay vì user!
> - Nếu chạy trong **PowerShell thường của chính user** (ví dụ `PS C:\Users\FA-HP01>`), dùng **`HKCU`** (không cần quyền Admin).

#### Cách A — Ghi vào `HKLM` (chạy bằng **Administrator: Windows PowerShell / CMD**)
```bat
:: HTKK (đường dẫn thực tế trên KT-HP01-PC nằm trong thư mục con \Project\)
reg add "HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers" /v "C:\Program Files (x86)\HTKK\Project\HTKK.exe" /t REG_SZ /d "~ RUNASINVOKER" /f

:: MISA SME 2023
reg add "HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers" /v "C:\MISA JSC\MISA SME 2023\Bin\MISA.SME2023.exe" /t REG_SZ /d "~ RUNASINVOKER" /f
```

#### Cách B — Tự đọc đường dẫn từ Shortcut Desktop & ghi vào `HKCU` (chạy bằng **PowerShell thường của user**)
Dùng khi không biết chính xác phần mềm cài ở ổ/thư mục nào (ví dụ `MISA SME.NET 2017`):
```powershell
$sh = New-Object -ComObject WScript.Shell
$lnk = Get-ChildItem "$env:USERPROFILE\Desktop","$env:PUBLIC\Desktop" -Filter "*MISA*2017*.lnk" | Select-Object -First 1
$exe = $sh.CreateShortcut($lnk.FullName).TargetPath
$exe
if ($exe) { reg add "HKCU\SOFTWARE\Microsoft\Windows NT\CurrentVersion\AppCompatFlags\Layers" /v $exe /t REG_SZ /d "~ RUNASINVOKER" /f }
```

---

## 3. Kiểm tra nhanh khi vẫn bị hỏi Admin
1. Kiểm tra lại đúng đường dẫn file `.exe` thực tế (ví dụ HTKK nằm ở `HTKK\Project\HTKK.exe` chứ không phải `HTKK\HTKK.exe`).
2. Kiểm tra xem đang chạy `HKCU` trong cửa sổ của **user** hay nhầm cửa sổ **Administrator**.
3. Thử bấm đúp trực tiếp vào file `.exe` trong thư mục cài đặt để phân biệt lỗi do **Shortcut** hay do **Manifest / `HKLM`**.
4. Nếu sau khi mở được phần mềm bằng `~ RUNASINVOKER` mà ứng dụng báo thiếu dịch vụ nền (ví dụ SQL Service của MISA khi chạy dữ liệu nội bộ), cấu hình cho dịch vụ đó chạy ở chế độ `Automatic` bằng quyền Admin 1 lần.
