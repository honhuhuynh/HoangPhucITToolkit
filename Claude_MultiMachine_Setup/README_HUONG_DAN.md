# Hướng dẫn Cài đặt & Mở rộng Điều phối Nhiều Máy qua SSH (1-Click)

Bộ công cụ dùng để kết nối **Máy chính** (chạy Antigravity/Gemini hoặc Claude Code) điều khiển **1 hoặc nhiều Máy phụ** (`bim1`, `bim2`, `bim3`...) qua mạng LAN (`192.168.10.x` / `192.168.20.x`) bằng **SSH không mật khẩu**.

---

## 1. Danh sách các file trong bộ cài (`Claude_MultiMachine_Setup`)

| Tên file | Chạy trên máy nào | Chức năng |
| :--- | :--- | :--- |
| **`2_Cai_Dat_May_Chinh_1Click.bat`** | Máy chính (`IT-HP01-PC` / `hoangphucbim`) | Xin quyền Admin và gọi `Setup-Coordinator.ps1`. |
| **`Setup-Coordinator.ps1`** | Máy chính | Tạo cặp SSH Key (`id_ed25519`), xuất `id_ed25519.pub`, tạo alias `bim1`, `bim2` trong `~/.ssh/config`, và ghi hướng dẫn điều phối vào `~/.claude/CLAUDE.md`. |
| **`1_Cai_Dat_May_Phu_SSH_1Click.bat`** | Các máy phụ (`bim1`, `bim2`...) | Xin quyền Admin và gọi `Setup-Worker-SSH.ps1`. |
| **`Setup-Worker-SSH.ps1`** | Các máy phụ | Cài & bật OpenSSH Server (`sshd`), mở Firewall cổng `22` cho LAN (`192.168.10.0/24`, `192.168.20.0/24`), nạp `id_ed25519.pub` và phân quyền ACL chuẩn. |
| **`id_ed25519.pub`** | Copy theo bộ cài | Khóa công khai của Máy chính (tự sinh khi chạy bước 1). |
| **`README_HUONG_DAN.md`** | Tài liệu | File hướng dẫn này. |

---

## 2. Quy trình cài đặt cho 1 Máy phụ (`bim1`)

### Bước 1: Trên Máy chính (chỉ làm 1 lần đầu)
1. Nhấp đúp **`2_Cai_Dat_May_Chinh_1Click.bat`** (bấm **Yes** nếu hỏi UAC).
2. Nhập IP & Username của `bim1` (nếu chưa có `bim2` thì bấm Enter để bỏ qua).
3. Kiểm tra file `id_ed25519.pub` đã được tạo ngay trong thư mục `Claude_MultiMachine_Setup`.

### Bước 2: Trên Máy phụ (`bim1`)
1. **QUAN TRỌNG:** Copy **cả thư mục `Claude_MultiMachine_Setup`** vào ổ cứng cục bộ trên máy phụ (ví dụ **`C:\Claude_MultiMachine_Setup`** hoặc **Desktop**) — **không chạy trực tiếp từ ổ đĩa mạng `H:\` / `X:\`**.
2. Chuột phải vào **`1_Cai_Dat_May_Phu_SSH_1Click.bat`** → chọn **Run as administrator** (hoặc mở CMD Admin gõ `powershell -ExecutionPolicy Bypass -File "C:\Claude_MultiMachine_Setup\Setup-Worker-SSH.ps1"`).
3. Nếu máy phụ cần dùng **Claude Code CLI** (không cần Node.js), mở PowerShell trên máy phụ chạy 1 dòng:
   ```powershell
   irm https://claude.ai/install.ps1 | iex
   ```
   Sau đó chạy `C:\Users\<User>\.local\bin\claude.exe` để đăng nhập tài khoản Claude 1 lần.

### Bước 3: Lưu ý nếu Máy phụ đăng nhập bằng User Domain khác `Administrator` (vd: `bm-hp`)
Nếu bạn chạy script ở Bước 2 bằng quyền `Administrator`, key sẽ nằm trong `C:\Users\Administrator\.ssh\authorized_keys`. Để Máy chính SSH thẳng vào đúng user đang làm việc (`bm-hp`), chạy thêm 3 dòng sau trong CMD Admin trên máy phụ (hoặc từ Máy chính qua SSH):
```cmd
mkdir C:\Users\bm-hp\.ssh
copy /Y C:\Users\Administrator\.ssh\authorized_keys C:\Users\bm-hp\.ssh\authorized_keys
icacls C:\Users\bm-hp\.ssh\authorized_keys /inheritance:r /grant bm-hp:F /grant SYSTEM:F
```

---

## 3. Cách mở rộng thêm nhiều máy (`bim2`, `bim3`, `bim4`...)

1. **Trên mỗi máy mới (`bim2`, `bim3`...):**
   * Thực hiện y hệt **Bước 2** (copy `C:\Claude_MultiMachine_Setup` chứa sẵn cùng file `id_ed25519.pub` sang máy mới → chạy `1_Cai_Dat_May_Phu_SSH_1Click.bat`).
   * Ghi lại **IP LAN** (nên đặt **Reserved IP** trên FortiGate) và **Username** của máy đó.
2. **Trên Máy chính:**
   * Mở file `C:\Users\HP\.ssh\config` và thêm các block `Host` tương ứng:
     ```text
     Host bim2
         HostName 192.168.10.XX
         User <username_may_2>
         IdentityFile C:\Users\HP\.ssh\id_ed25519
         StrictHostKeyChecking accept-new

     Host bim3
         HostName 192.168.10.YY
         User <username_may_3>
         IdentityFile C:\Users\HP\.ssh\id_ed25519
         StrictHostKeyChecking accept-new
     ```
3. **Kiểm tra kết nối từ Máy chính:**
   ```cmd
   ssh bim1 hostname
   ssh bim2 hostname
   ssh bim3 hostname
   ```
   Trả về đúng tên máy mà **không hỏi mật khẩu** là sẵn sàng điều phối!
