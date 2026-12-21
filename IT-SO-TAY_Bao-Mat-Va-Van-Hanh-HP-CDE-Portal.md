# SỔ TAY IT: BẢO MẬT & VẬN HÀNH HP CDE PORTAL (`192.168.20.20:8088 / 8089`)

* **Ngày cập nhật:** 08/12/2026
* **Máy chủ:** `HP-SERVER-01` (`192.168.20.20`) — Tiến trình `HoangPhuc_CDE_Portal_Service` (`pythonw.exe`, `--port 8088 --admin-port 8089`)
* **Thư mục mã nguồn:** `H:\_CONG-KET-NOI-DU-AN-HP\HP-Navigator\HP CDE Portal\` (`D:\ProjectHP\_CONG-KET-NOI-DU-AN-HP\HP-Navigator\HP CDE Portal\`)
* **Backup gần nhất:** `_backup_20261208\` (`server.py`, `preview_service.py`, `test_portal.py`, `web\index.html`)

---

## 1. Kiến trúc kết nối hiện tại (sau khi bỏ Caddy `:8443`, 08/12/2026)

| Thành phần | Địa chỉ / Cổng | Trạng thái & Vai trò |
| :--- | :--- | :--- |
| **Cổng Public CĐT** | `https://cde.huynhai.ggff.net/` $\rightarrow$ `http://192.168.20.20:8088` | Đang hoạt động (`200`). Cloudflare Tunnel (`cloudflared`) chạy trên `IT-HP01-PC` (`192.168.10.37`), chuyển tiếp thẳng HTTP về cổng `8088` trên `HP-SERVER-01`. |
| **Cổng Admin LAN** | `http://192.168.20.20:8089/` | Đang hoạt động (`200`). Chỉ mở cho LAN qua `LANOnlyMiddleware`. |
| **Caddy `:8443`** | `HoangPhuc_CDE_Caddy_Proxy` (`:8443`) | **ĐÃ TẮT** (`Disabled`), dừng `caddy.exe`, tắt Firewall rule `HP CDE HTTPS Proxy 8443` (`Port8443ListenCount = 0`). |
| **Preview Cache** | `C:\ProgramData\HP-CDE-Portal\preview_cache` | Đã chuyển khỏi ổ chia sẻ `D:\ProjectHP` sang ổ cục bộ trên `HP-SERVER-01`. |

---

## 2. Cấu hình Firewall trên `HP-SERVER-01`

| Tên Rule | Cổng | Trạng thái | IP được phép (`RemoteAddress`) |
| :--- | :--- | :--- | :--- |
| `HP CDE Admin LAN 8089` | TCP `8089` | `Enabled = True` | `192.168.10.37` (IT), `192.168.10.20` (BIM Manager), `127.0.0.1` *(đã xóa 1 rule trùng)* |
| `HP CDE Public Tunnel 8088` | TCP `8088` | `Enabled = True` | `192.168.10.37` (máy chạy `cloudflared`), `127.0.0.1` |
| `HP CDE HTTPS Proxy 8443` | TCP `8443` | `Enabled = False` | Đã tắt cùng với Caddy `:8443` |

---

## 3. Các bản vá bảo mật & hiệu năng đã áp dụng (08/12/2026)

1. **Ngày hết hạn dự án (`kiem_tra_du_an_con_han` trong `server.py`):**
   * Chuyển sang **fail-closed**: nếu `het_han` có dữ liệu nhưng sai định dạng (`31/02/2026`, text lỗi...) sẽ trả về `False` (từ chối truy cập), chỉ cho qua khi chuỗi rỗng hoặc ngày hợp lệ còn hạn.
2. **Thu hồi phiên JWT tức thì (`token_version` / `tv`):**
   * Gắn `tv` vào session JWT, `file_ticket`, `zip_ticket` và kiểm tra khớp `token_version` trong `phan-quyen-cdt.yaml`.
   * Khi khóa tài khoản (`POST /api/admin/toggle-cdt-status`), tự động tăng `token_version` để vô hiệu hóa vĩnh viễn mọi token cũ.
   * Bổ sung API `POST /api/admin/revoke-cdt-tokens` để thu hồi tức thì toàn bộ phiên cũ của một SĐT.
3. **Làm sạch URL token trên trình duyệt (`web/index.html`):**
   * Tự động xóa tham số `?token=...` khỏi thanh địa chỉ bằng `window.history.replaceState(...)` ngay sau khi lưu vào `localStorage`.
4. **Siết Rate-Limit OTP (`server.py`):**
   * Giới hạn thêm **`OTP_PHONE_MAX_REQUESTS = 5`** lần xin OTP trong 15 phút (`900s`) trên cùng một SĐT (`OTP_PHONE_REQ_STORE`), chặn spam xin mã mới liên tiếp.
   * Giới hạn **`OTP_VERIFY_IP_MAX_FAILS = 30`** lần nhập sai OTP trong 5 phút theo IP (`OTP_VERIFY_FAIL_STORE`).
5. **Chống nghẽn Event Loop & xung đột file tạm (`server.py`, `preview_service.py`):**
   * Bọc toàn bộ hàm xử lý xem trước (`render_xlsx_to_html`, `render_docx_to_html`, `render_csv_to_html`, `render_zip_to_html`, `chuyen_doi_libreoffice_sang_pdf`) qua `await run_in_threadpool(...)`.
   * Thêm hậu tố `os.getpid()` + `uuid.uuid4().hex[:8]` cho `tmp_out_dir` và dùng `os.replace(...)` khi chuyển đổi PDF qua LibreOffice.
6. **Quản lý `preview_cache` ngoài vùng chia sẻ:**
   * `THU_MUC_PREVIEW_CACHE` mặc định trỏ ra `C:\ProgramData\HP-CDE-Portal\preview_cache` (ngoài `D:\ProjectHP`).
   * Hàm `don_dep_preview_cache()` tự động dọn PDF cũ quá `14` ngày và thư mục `tmp_*` mồ côi quá `1` giờ (kiểm tra mỗi `6` giờ).

---

## 4. Checklist các hạng mục cần làm trước khi Go-Live rộng cho CĐT

1. **[Khẩn cấp] Tắt lộ `dev_otp` ra Internet khi Go-Live:** Cấu hình Zalo ZNS Production (`zalo_config.json`: `"enabled": true`) hoặc sửa `server.py` dòng 939 chỉ trả `dev_otp` khi `la_ip_noi_bo(ip)`.
2. **[Đã xử lý cơ bản — Khóa thêm khi Go-Live] Phân quyền NTFS trên `D:\ProjectHP\_CONG-KET-NOI-DU-AN-HP\HP-Navigator\HP CDE Portal\`:**
   * **Đã gỡ (`08/12/2026 13:06`):** Đã ngắt kế thừa (`IsInherited = False`) và xóa toàn bộ quyền của `HP-BIMModeler-*`, `HP-BIMLeader-*`, `HP-BIM-ARC-QH`, `HP-Finance` trên thư mục và các tệp `jwt_secret.key`, `zalo_config.json`, `phan-quyen-cdt.yaml`.
   * **ACL hiện tại:** `SYSTEM`, `Administrators`, `HP-BIMManager` (`FullControl`); `IIS_IUSRS`, `Backup`, `HP-BIMCoordinator`, `svc-vm-agent-bim` (`ReadAndExecute`).
   * **Ghi chú thêm khi Go-Live:** Nếu không dùng cho BIM Coordinator / Agent đọc 3 tệp bí mật (`jwt_secret.key`, `zalo_config.json`, `phan-quyen-cdt.yaml`), nên gỡ nốt `HP-BIMCoordinator` và `svc-vm-agent-bim` hoặc tách sang `C:\Services\HP-CDE-Portal\` (nhớ sửa `TEP_TEN_DU_AN` trong `server.py` để fallback tìm `ten-du-an.yaml` trong `D:\ProjectHP\_CONG-KET-NOI-DU-AN-HP\HP-Navigator\ten-du-an.yaml`).
3. **[Cao] Thêm xác thực mật khẩu cho trang Admin `:8089`:** Không chỉ dựa vào kiểm tra IP LAN.
4. **[Trung bình] Chuyển `cloudflared` lên `HP-SERVER-01` (Windows Service)** thay vì chạy trên máy cá nhân IT (`192.168.10.37`), và tắt VIP/Policy `:8443` trên FortiGate-80F (nếu còn).
5. **[Đã hoàn thành 08/12/2026 13:23] Nén ZIP đệ quy & Cờ `Chỉ xem / Cho tải` (`chi_xem`):**
   * `_chuan_bi_danh_sach_zip` đã duyệt đệ quy thư mục con (lọc `01_WIP`, `04_Archive`, symlink escape, `Thumbs.db`...).
   * Đã thêm cờ `chi_xem: true/false` theo từng dự án trong `phan-quyen-cdt.yaml`, `admin.html` (checkbox *Chỉ xem trên Web*), `index.html` (ẩn nút Tải/ZIP) và khóa cứng `403` ở backend (`download-ticket`, `download`, `download-zip`).
6. **[Còn lại] Watermark PDF động** khi xem/tải tệp PDF (tùy chọn bổ sung ở đợt sau).
