# Hướng dẫn Cài đặt 1-Click: Máy chính `hoangphucbim` điều khiển `hoangphucbim1` & `hoangphucbim2`

Bộ công cụ này cấu hình tự động kết nối **SSH không mật khẩu** và dạy sẵn cho **Claude Code** trên máy chính cách giao việc sang `bim1`, `bim2`.

---

## Bước 1: Chạy trên Máy chính (`hoangphucbim`)
1. Mở thư mục `Claude_MultiMachine_Setup`, nhấp đúp chạy **`2_Cai_Dat_May_Chinh_1Click.bat`** (bấm Yes nếu hỏi quyền Admin).
2. Script sẽ tự tạo cặp khóa SSH (`id_ed25519.pub` được xuất ngay vào cùng thư mục này), hỏi IP & Username của `bim1`, `bim2` rồi tự cập nhật:
   * `C:\Users\<User>\.ssh\config` (tạo sẵn alias `bim1` và `bim2`).
   * `C:\Users\<User>\.claude\CLAUDE.md` (dạy sẵn cho Claude lệnh gọi `bim1` và `bim2`).

## Bước 2: Chạy trên 2 Máy phụ (`hoangphucbim1` & `hoangphucbim2`)
1. Copy **cả thư mục `Claude_MultiMachine_Setup`** (lúc này đã chứa sẵn file `id_ed25519.pub` của máy chính) sang `hoangphucbim1` và `hoangphucbim2`.
2. Trên từng máy phụ, nhấp đúp chạy **`1_Cai_Dat_May_Phu_SSH_1Click.bat`**:
   * Tự cài và bật **OpenSSH Server** (`sshd`).
   * Mở Firewall cổng `22` cho mạng LAN nội bộ (`192.168.10.0/24`, `192.168.20.0/24`).
   * Tự nạp `id_ed25519.pub` và phân quyền ACL chuẩn cho `administrators_authorized_keys`.
3. Đảm bảo trên `bim1` và `bim2` đã cài **VS Code**, **Node.js**, **Claude Code** (`npm install -g @anthropic-ai/claude-code`) và đã chạy `claude` 1 lần để đăng nhập sẵn.

## Bước 3: Kiểm tra & Sử dụng
1. Trên máy chính `hoangphucbim`, mở terminal thử nhanh:
   ```cmd
   ssh bim1 hostname
   ssh bim2 hostname
   ```
   Nếu trả về đúng tên máy mà **không hỏi mật khẩu** là thành công 100%.
2. Từ giờ trong **VS Code + Claude** trên máy chính, anh chỉ cần nhắn tiếng Việt bình thường:
   > *"Nhờ **bim1** kiểm tra thư mục X, còn **bim2** chạy script Y rồi tổng hợp kết quả cho anh."*
   Claude chính sẽ tự động gọi sang 2 máy con thực thi.
