# KẾ HOẠCH TRIỂN KHAI CHI TIẾT
## CỔNG CDE CHIA SẺ HỒ SƠ DỰ ÁN CHO CHỦ ĐẦU TƯ (HP CLIENT PORTAL)
**Đơn vị:** Công ty Cổ phần Chiếu sáng Hoàng Phúc  
**Nền tảng hạ tầng:** Tích hợp trực tiếp trên Microsoft IIS `HP-Navigator` (`server-01` - `192.168.20.20`)  
**Bảo mật & Điều phối mạng:** Tường lửa FortiGate-80F (FortiOS 7.6.7)  
**Kênh xác thực:** Zalo Official Account (Zalo ZNS OTP 1-Chạm)  
**Ngày lập kế hoạch:** 23/11/2026  

---

```
                                  KIẾN TRÚC TỔNG THỂ HỆ THỐNG
                                  
    [Chủ Đầu Tư ngoài Internet]                [Kỹ sư / Ban Giám Đốc Hoàng Phúc]
         (4G / Wi-Fi ngoài)                                  (Mạng LAN nội bộ)
                 │                                                   │
                 ▼                                                   ▼
     [FortiGate-80F Firewall]                       [Làm việc bình thường trên H:\]
     (Mở VIP Port HTTPS an toàn)                    (\\192.168.20.20\ProjectHP)
                 │                                                   │
                 ▼                                                   │
     [server-01 (192.168.20.20)]                                    │
     ┌───────────────────────────────────────────────────────────────┴───────────────┐
     │  Microsoft IIS 10.0 + Python Service (HP-Navigator)                           │
     │                                                                               │
     │  ┌──────────────────────────────┐    ┌─────────────────────────────────────┐  │
     │  │  HP Navigator (Nội bộ)       │    │  HP Client Portal (/cdt) (Cho CĐT)  │  │
     │  │  - Tra cứu 50 dự án          │    │  - Đăng nhập SĐT + OTP Zalo ZNS     │  │
     │  │  - Mở thư mục LAN hpnav://   │    │  - Dashboard lọc đúng dự án của CĐT │  │
     │  │  - Dành cho kỹ sư nội bộ     │    │  - Đọc file trực tiếp từ D:\ProjectHP│ │
     │  └──────────────┬───────────────┘    └──────────────────┬──────────────────┘  │
     │                 │                                       │                     │
     │                 ▼                                       ▼                     │
     │         [ten-du-an.yaml]                         [phan-quyen-cdt.yaml]        │
     │         [lien-ket-zalo.yaml]                     (Phân quyền 50 DA theo SĐT)  │
     │         [data/index.json.gz]                     (Đọc & Tải file an toàn)     │
     └───────────────────────────────────────────────────────────────────────────────┘
```

---

## 📑 MỤC LỤC KẾ HOẠCH

1. [Giai Đoạn 1: Chuẩn Bị & Cấu Trúc Dữ Liệu Phân Quyền (Data Layer)](#giai-doan-1)
2. [Giai Đoạn 2: Xây Dựng Backend Dịch Vụ CDE Trên Server-01 (Backend Service)](#giai-doan-2)
3. [Giai Đoạn 3: Tích Hợp Kênh Xác Thực Zalo ZNS OTP (Auth Channel)](#giai-doan-3)
4. [Giai Đoạn 4: Hoàn Thiện Giao Diện CĐT & Giao Diện Quản Trị (Frontend UI/UX)](#giai-doan-4)
5. [Giai Đoạn 5: Xuất Bản An Toàn Qua Tường Lửa FortiGate-80F (Network & Security)](#giai-doan-5)
6. [Giai Đoạn 6: Kiểm Thử Toàn Diện (UAT), Đóng Gói & Bàn Giao (Go-Live)](#giai-doan-6)
7. [Bảng Phân Công Nhiệm Vụ & Tiến Độ Triển Khai (Timeline)](#bang-tien-do)

---

<a name="giai-doan-1"></a>
## 📂 GIAI ĐOẠN 1: CHUẨN BỊ & CẤU TRÚC DỮ LIỆU PHÂN QUYỀN (DATA LAYER)
*Mục tiêu: Thiết lập cơ chế ánh xạ phân quyền giữa Số điện thoại CĐT và 50 dự án sẵn có mà không phải sửa cấu trúc thư mục trên ổ `H:\`.*

### Bước 1.1: Thiết kế tệp cấu hình phân quyền CĐT (`phan-quyen-cdt.yaml`)
* **Vị trí lưu:** `H:\_CONG-KET-NOI-DU-AN-HP\HP-Navigator\data\phan-quyen-cdt.yaml`
* **Nguyên tắc thiết kế:**
  * Mỗi CĐT được định danh duy nhất bằng **Số điện thoại** (trùng với số đăng ký Zalo).
  * Một CĐT có thể được gán nhiều dự án (`du_an: [THAS, THDA, LQD]`).
  * Chỉ định rõ danh sách thư mục cho phép xem (Whitelisted Folders) để bảo mật tuyệt đối các thư mục nội bộ (như `01_WIP`, `04_Archive`, `DuToan_NoiBo`).
  * Có ngày hết hạn quyền truy cập (`het_han`).

* **Cấu trúc mẫu tệp YAML:**
```yaml
# Phân quyền truy cập hồ sơ CDE cho Chủ Đầu Tư & Đơn vị ngoài
# Cập nhật: 23/11/2026 - Tự động nạp vào HP Client Portal
danh_sach_cdt:
  "0932165231":
    ho_ten: "Nguyễn Văn Hoàng"
    don_vi: "Tập Đoàn BĐS Mặt Trời (Sun Group)"
    kich_hoat: true
    du_an:
      THAS:
        ten: "Trường Tiểu học An Sơn"
        thu_muc:
          - "02_Shared/01_PhapLyDuAn"
          - "02_Shared/02_CON/02_TKCS"
          - "02_Shared/02_CON/03_BanVe_ChieuSang"
        het_han: "31/12/2027"
      LQD:
        ten: "Cải tạo nâng cấp Trường Tiểu học Lê Quý Đôn"
        thu_muc:
          - "02_Shared/01_PhapLyDuAn"
          - "02_Shared/02_CON/02_TKCS"
        het_han: "30/06/2027"

  "0908552189":
    ho_ten: "Trần Thị Lan"
    don_vi: "Ban QLDA Đầu tư Xây dựng TX Bến Cát"
    kich_hoat: true
    du_an:
      MNCT:
        ten: "Trường Mầm non Cây Trường"
        thu_muc:
          - "02_Shared"
        het_han: "31/12/2026"
```

### Bước 1.2: Viết kịch bản kiểm tra toàn vẹn phân quyền (`kiem_tra_phan_quyen.py`)
* Đối soát tự động:
  1. Mã dự án khai trong `phan-quyen-cdt.yaml` có khớp với `ten-du-an.yaml` không.
  2. Các đường dẫn thư mục khai cho CĐT có thực sự tồn tại trên ổ cứng `H:\` không.
  3. Cảnh báo ngay nếu kỹ sư gõ nhầm mã dự án hoặc thư mục đã bị xóa/đổi tên.

---

<a name="giai-doan-2"></a>
## ⚙️ GIAI ĐOẠN 2: XÂY DỰNG BACKEND DỊCH VỤ CDE TRÊN SERVER-01
*Mục tiêu: Xây dựng dịch vụ API xử lý logic đọc dữ liệu từ `H:\`, xác thực OTP, kiểm soát phiên đăng nhập và phân phối file an toàn.*

### Bước 2.1: Khởi tạo module dịch vụ CDE
* **Vị trí thư mục:** `D:\ProjectHP\_CONG-KET-NOI-DU-AN-HP\HP-Navigator\cdt`
* **Công nghệ:** Sử dụng **Python 3.13** (đã cài sẵn trên `server-01`) kết hợp framework **FastAPI / Uvicorn** hoặc **Flask** chạy ngầm qua Windows Service (NSSM hoặc Windows Task Scheduler).
* **Cổng chạy nội bộ:** `127.0.0.1:8088` (Được IIS làm Reverse Proxy hoặc trỏ cổng độc lập).

### Bước 2.2: Lập trình các API then chốt

| Endpoint | Method | Chức năng chi tiết |
| :--- | :--- | :--- |
| `/api/auth/request-otp` | `POST` | Nhận SĐT $\rightarrow$ Kiểm tra có trong `phan-quyen-cdt.yaml` không $\rightarrow$ Tạo mã OTP 6 số ngẫu nhiên (hết hạn 5 phút) $\rightarrow$ Gửi lệnh sang Zalo ZNS. |
| `/api/auth/verify-otp` | `POST` | Nhận SĐT + mã OTP $\rightarrow$ Đối chiếu mã $\rightarrow$ Tạo mã phiên an toàn (**JWT Token**) có thời hạn (ví dụ 8 tiếng). |
| `/api/cdt/projects` | `GET` | Kiểm tra Token $\rightarrow$ Trả về danh sách các dự án CĐT này được cấp quyền kèm metadata, số file mới, trạng thái. |
| `/api/cdt/folders` | `GET` | Trả về cấu trúc cây thư mục được phép xem của 1 dự án (lọc theo quyền đã cấp). |
| `/api/cdt/files` | `GET` | Trả về danh sách file thực tế trong thư mục: Tên tệp, dung lượng (KB/MB), ngày sửa đổi cuối, định dạng (PDF, DWG, XLSX...). |
| `/api/cdt/preview` | `GET` | **Xem trực tuyến:** Hỗ trợ xem trực tiếp file PDF hoặc ảnh trên điện thoại/máy tính mà không cần tải về. |
| `/api/cdt/download` | `GET` | **Tải an toàn:** Stream file từ `D:\ProjectHP\...` về máy CĐT, chống lộ đường dẫn ổ cứng máy chủ (`Path Traversal Protection`). |
| `/api/admin/cdt-manager` | `GET/POST` | API dành riêng cho Kỹ sư Hoàng Phúc: Thêm CĐT mới, tick chọn dự án, sửa quyền, thu hồi quyền. |

### Bước 2.3: Cơ chế chống lộ đường dẫn & Bảo mật tệp (Security Handler)
* **Quy tắc tuyệt đối:** Không bao giờ truyền đường dẫn vật lý `D:\ProjectHP\...` ra phía người dùng.
* Mọi yêu cầu file đều được mã hóa theo dạng:
  `GET /api/cdt/download?p=THAS&f=PhapLy/QuyetDinh.pdf&token=xyz...`
* Backend kiểm tra quyền của Token đối với mã `THAS` trước khi mở luồng đọc file.

---

<a name="giai-doan-3"></a>
## 💬 GIAI ĐOẠN 3: TÍCH HỢP KÊNH XÁC THỰC ZALO ZNS OTP (AUTH CHANNEL)
*Mục tiêu: Đạt chuẩn trải nghiệm "Không cần nhớ mật khẩu" — CĐT chỉ cần số điện thoại cá nhân.*

```
   [CĐT nhập SĐT: 0932.165.231] 
                │
                ▼
   [Backend kiểm tra phan-quyen-cdt.yaml: HỢP LỆ]
                │
                ▼
   [Sinh mã OTP: 682915 (Lưu RAM/Cache 300 giây)]
                │
                ▼
   [Gọi API Zalo ZNS HTTPS POST] ───► [Máy chủ Zalo Cloud]
                                              │
                                              ▼ (1 - 3 giây)
                                 [Thông báo Zalo trên đt CĐT]
```

### Bước 3.1: Chuẩn bị tài khoản Zalo Cloud Account (ZCA)
1. Đăng nhập trang quản trị Zalo OA của Hoàng Phúc Lighting: [https://oa.zalo.me/](https://oa.zalo.me/).
2. Đăng ký Template tin nhắn ZNS xác thực OTP (loại Transactional / Xác thực):
   * **Nội dung mẫu:**
     > *"Hoàng Phúc Lighting: Mã xác thực tra cứu hồ sơ dự án của Quý khách là <OTP>. Mã có hiệu lực trong 5 phút. Vui lòng không chia sẻ mã này cho người khác."*
3. Lấy thông tin kết nối API:
   * `OA_ID`
   * `APP_ID`
   * `SECRET_KEY`
   * `REFRESH_TOKEN` (Cấu hình tự động gia hạn Access Token định kỳ).

### Bước 3.2: Lập trình dịch vụ gửi tin (`zalo_otp_service.py`)
* Tự động làm mới Access Token Zalo bằng Refresh Token mỗi 24 giờ.
* Hàm gửi OTP:
  ```python
  def gui_otp_zns(so_dien_thoai, ma_otp):
      payload = {
          "phone": format_phone_84(so_dien_thoai),
          "template_id": TEMPLATE_ID_OTP,
          "template_data": {
              "otp": ma_otp,
              "company_name": "Hoàng Phúc Lighting",
              "expire_time": "5 phút"
          }
      }
      # Gửi HTTPS POST tới https://business.openapi.zalo.me/message/template
  ```
* **Cơ chế dự phòng (Failover):** Trong trường hợp số điện thoại CĐT chưa cài Zalo hoặc đường truyền Zalo bảo trì, hệ thống hiển thị thông báo liên hệ Hotline kỹ sư phụ trách, đồng thời gửi mã OTP qua Email dự phòng nếu có.

---

<a name="giai-doan-4"></a>
## 📱 GIAI ĐOẠN 4: HOÀN THIỆN GIAO DIỆN CĐT & GIAO DIỆN QUẢN TRỊ
*Mục tiêu: Chuyển hóa bản mô phỏng `mo_phong_cde_hoangphuc.html` thành giao diện chạy dữ liệu sống thực tế.*

### Bước 4.1: Giao diện dành cho Chủ Đầu Tư (`/cdt/index.html`)
* **Thiết kế Responsive 100%:** Tối ưu mượt mà trên iPhone, Android, iPad và máy tính bàn.
* **Màn hình Đăng nhập OTP:**
  * Nhập Số điện thoại $\rightarrow$ Bấm nút "Nhận mã OTP qua Zalo".
  * Đồng hồ đếm ngược 300 giây.
  * Tự động focus vào ô nhập OTP 6 số.
* **Màn hình Dashboard Đa Dự Án:**
  * Thẻ dự án hiển thị trực quan: Tên dự án có dấu (từ `ten-du-an.yaml`), mã dự án, số thư mục được cấp quyền.
  * Nút gọi trực tiếp tới Kỹ sư phụ trách dự án hoặc bấm mở nhóm chat Zalo OA dự án (nếu CĐT có tham gia).
* **Trình duyệt Tài liệu & Bản vẽ:**
  * Cột trái: Danh sách các thư mục được cấp quyền (`01_PhapLy`, `02_TKCS`, `03_BanVe`...).
  * Cột phải: Danh sách file trong thư mục kèm huy hiệu màu (Badge):
    * 📑 **Đỏ (PDF):** Có nút **Xem Trực Tuyến** (mở popup đọc trực tiếp).
    * 📐 **Vàng (DWG/BIM):** Bản vẽ kỹ thuật $\rightarrow$ Nút Tải về.
    * 📊 **Xanh lá (Excel):** Dự toán, thống kê $\rightarrow$ Nút Tải về.
    * 📝 **Xanh dương (Word):** Thuyết minh, phụ lục $\rightarrow$ Nút Tải về.

### Bước 4.2: Giao diện Quản trị Phân quyền cho Kỹ sư Hoàng Phúc (`/cdt/admin.html`)
* **Bảo vệ quyền truy cập:** Chỉ nhân sự nội bộ trong mạng LAN (hoặc đăng nhập bằng tài khoản IT/Admin) mới vào được trang này.
* **Tính năng "Phân quyền trong 5 giây":**
  1. Chọn hoặc thêm mới CĐT (SĐT + Tên CĐT).
  2. Bảng 50 dự án hiện ra: Có ô tìm kiếm/lọc nhanh (ví dụ gõ "An Sơn" hoặc "THAS").
  3. Tick chọn dự án $\rightarrow$ Tick chọn các thư mục muốn cho xem (mặc định đã chọn sẵn các thư mục chuẩn: Pháp lý, TKCS, Bản vẽ).
  4. Bấm **"Lưu & Cập nhật ngay"** $\rightarrow$ Hệ thống ghi ngay vào `phan-quyen-cdt.yaml`.
  5. Nút **"Bắn Zalo cho CĐT"**: Tự động gửi tin nhắn Zalo kèm đường link tra cứu cho CĐT.
* **Bảng Nhật Ký Hoạt Động (Audit Trail):**
  * Ghi nhận lịch sử: Ai (SĐT nào), vào lúc mấy giờ, đã xem hoặc tải file nào. Phục vụ công tác đối soát khi có tranh chấp hồ sơ.

---

<a name="giai-doan-5"></a>
## 🛡️ GIAI ĐOẠN 5: XUẤT BẢN AN TOÀN QUA TƯỜNG LỬA FORTIGATE-80F
*Mục tiêu: Đưa cổng dịch vụ ra ngoài Internet an toàn, chỉ cấu hình 1 lần duy nhất.*

### Bước 5.1: Cấu hình Virtual IP (VIP) trên FortiGate-80F
1. Vào **Policy & Objects** > **Virtual IPs** > **Create New**:
   * **Name:** `VIP_CDE_Client_Portal`
   * **Interface:** `VNTT (wan1)` (hoặc `any`)
   * **External IP Address/Range:** `0.0.0.0` (tự động nhận IP WAN tĩnh/PPPoE của FortiGate)
   * **Mapped IP Address:** `192.168.20.20` (IP của `server-01`)
   * **Port Forwarding:** Bật (On)
     * Protocol: `TCP`
     * External Service Port: `8443` (hoặc `443` nếu ISP mở)
     * Map to IPv4 Port: `80` (hoặc cổng IIS của Portal)
2. Bấm **OK**.

### Bước 5.2: Tạo Firewall Policy cho phép truy cập
1. Vào **Policy & Objects** > **Firewall Policy** > **Create New**:
   * **Name:** `Allow_Internet_to_CDE_Portal`
   * **Incoming Interface:** `VNTT (wan1)`
   * **Outgoing Interface:** `vlan for server (server)`
   * **Source:** `all` (hoặc giới hạn IP nếu cần)
   * **Destination:** Chọn Virtual IP `VIP_CDE_Client_Portal`
   * **Schedule:** `always`
   * **Service:** `HTTP` / `HTTPS` (hoặc cổng `8443`)
   * **Action:** `ACCEPT`
   * **Security Profiles (Khuyến nghị bật để bảo vệ máy chủ):**
     * Antivirus: `default`
     * Web Filter: `default`
     * IPS Profile: `protect_client`
   * **NAT:** Tắt (Disable — vì Virtual IP đã tự thực hiện Destination NAT).
2. Bấm **OK**.

### Bước 5.3: Cài đặt chứng chỉ SSL/TLS (HTTPS)
* Sử dụng tên miền DDNS đã có: `https://hoangphuclighting.fortiddns.com:8443/cdt`
* Kích hoạt chứng chỉ SSL (Let's Encrypt hoặc chứng chỉ số của Fortinet) để toàn bộ đường truyền dữ liệu, mã OTP và tệp hồ sơ được mã hóa 100% khi đi qua Internet.

---

<a name="giai-doan-6"></a>
## 🧪 GIAI ĐOẠN 6: KIỂM THỬ TOÀN DIỆN (UAT), ĐÓNG GÓI & BÀN GIAO
*Mục tiêu: Đảm bảo hệ thống vận hành trơn tru, không có lỗi trước khi gửi link cho Chủ đầu tư đầu tiên.*

### Kịch bản kiểm thử (Test Matrix):

| STT | Kịch bản kiểm tra | Kỳ vọng kết quả | Đánh giá |
| :---: | :--- | :--- | :---: |
| 1 | Nhập số điện thoại chưa được cấp quyền | Báo thông báo thân thiện: "Số điện thoại chưa được đăng ký trong hệ thống CDE. Vui lòng liên hệ Hotline Hoàng Phúc." | [ ] |
| 2 | Nhập số điện thoại đã phân quyền $\rightarrow$ Bấm gửi OTP | Nhận tin nhắn Zalo ZNS trong vòng 3 giây có mã 6 số. | [ ] |
| 3 | Nhập sai OTP 3 lần | Khóa tạm thời 10 phút chống tấn công đoán mã. | [ ] |
| 4 | CĐT được phân quyền 3 dự án | Dashboard chỉ hiện đúng 3 dự án đó, không thấy 47 dự án còn lại. | [ ] |
| 5 | Bấm xem trực tuyến 1 file PDF 15MB | Trình xem mở mượt mà trên điện thoại iPhone/Android không cần tải về. | [ ] |
| 6 | Thử cố tình truy cập vào thư mục nội bộ `01_WIP` hoặc `DuToan_NoiBo` | Hệ thống chặn `403 Forbidden` và ghi log cảnh báo. | [ ] |
| 7 | Tải về đồng thời 5 file bản vẽ kỹ thuật | Tốc độ tải ổn định, file nguyên vẹn không bị lỗi checksum. | [ ] |
| 8 | Kỹ sư cập nhật bản vẽ mới trên ổ `H:\` | CĐT bấm F5 tải lại trang là thấy file mới ngay lập tức. | [ ] |

---

<a name="bang-tien-do"></a>
## 📅 BẢNG TIẾN ĐỘ THỰC HIỆN DỰ KIẾN

```
Tuần 1: Chuẩn bị dữ liệu & Lập trình Core Backend
├── Ngày 1: Tạo cấu trúc phan-quyen-cdt.yaml & Viết script đối soát
├── Ngày 2: Lập trình Backend API đọc tệp từ D:\ProjectHP (Python FastAPI)
├── Ngày 3: Tích hợp Zalo ZNS API gửi tin nhắn OTP 6 số
└── Ngày 4: Kiểm thử kết nối API nội bộ trên server-01

Tuần 2: Hoàn thiện Giao diện & Đấu nối FortiGate
├── Ngày 5: Lắp ráp giao diện CĐT (/cdt) chuẩn Responsive
├── Ngày 6: Xây dựng trang Quản trị phân quyền (/cdt/admin) cho kỹ sư HP
├── Ngày 7: Cấu hình VIP & Policy trên FortiGate-80F đưa ra Internet
└── Ngày 8: Kiểm thử UAT thực tế trên 4G di động & Bàn giao vận hành
```

---

## 💡 TỔNG KẾT GIÁ TRỊ MANG LẠI CHO HOÀNG PHÚC LIGHTING

1. **Bảo mật dữ liệu tuyệt đối:** Tài liệu gốc vẫn nằm 100% trong máy chủ công ty (`server-01`), không tải lên Google Drive, không gửi file rời rạc qua Zalo chat.
2. **Nâng tầm trải nghiệm Chủ Đầu Tư:** CĐT cảm nhận sự chuyên nghiệp đẳng cấp: Đăng nhập OTP 1-chạm qua Zalo, xem trực tiếp bản vẽ trên điện thoại mọi lúc mọi nơi.
3. **Giải phóng thời gian cho Kỹ sư & IT:** Kỹ sư chỉ cần 5 giây tick chọn dự án để phân quyền cho CĐT. Không bao giờ phải cấu hình thủ công hàng trăm bookmark trên FortiGate nữa.
4. **Chi phí đầu tư 0 đồng:** Tận dụng triệt để 100% thiết bị FortiGate-80F, Windows Server `server-01`, IIS và dự án `HP-Navigator` đã có sẵn của công ty!
