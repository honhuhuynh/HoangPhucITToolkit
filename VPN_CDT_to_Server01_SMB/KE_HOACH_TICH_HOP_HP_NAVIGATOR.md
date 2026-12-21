# KẾ HOẠCH NÂNG CẤP: TÍCH HỢP HP NAVIGATOR & ZALO ZNS
**Giải pháp CDE Đa Dự Án (40+ Dự Án) & Xác Thực OTP Zalo cho Chủ Đầu Tư**

---

## 🎯 1. BÀI TOÁN VÀ THÁCH THỨC
* **Thực tế:** Hoàng Phúc Lighting quản lý hơn 40 dự án. Một Chủ Đầu Tư (CĐT) có thể phụ trách cùng lúc 3–5 dự án khác nhau.
* **Nhược điểm mô hình FortiGate-only:**
  * IT phải cấu hình hàng trăm Bookmark, Policy, Portal trên tường lửa.
  * CĐT phải nhớ mật khẩu tĩnh, giao diện phức tạp khó tra cứu.
* **Mục tiêu nâng cấp:**
  1. CĐT chỉ cần **1 Số điện thoại duy nhất**, đăng nhập bằng **Mã OTP gửi qua Zalo (Zalo ZNS)**.
  2. CĐT vào Dashboard thấy **tất cả dự án họ được phân quyền**, bấm vào là xem/tải file trực tiếp từ `H:\`.
  3. Kỹ sư/IT chỉ cần tick chọn dự án cho CĐT trong vòng **5 giây**, không đụng vào FortiGate.

---

## 🏗️ 2. KIẾN TRÚC TẬN DỤNG HẠ TẦNG CÓ SẴN (HP NAVIGATOR)

Máy chủ `server-01` (`192.168.20.20`) đã có sẵn hạ tầng hoàn chỉnh:
* **Web Server:** Microsoft IIS 10.0 (đang chạy cổng 80 & 8080 cho `http://navigator.hoangphuc.bd/`).
* **Vị trí vật lý:** `D:\ProjectHP\_CONG-KET-NOI-DU-AN-HP\HP-Navigator`.
* **Cơ sở dữ liệu dự án sẵn có:**
  * `ten-du-an.yaml`: Danh mục 49 mã dự án chuẩn hóa tiếng Việt có dấu.
  * `lien-ket-zalo.yaml`: 50 nhóm Zalo OA tương ứng từng dự án.

```
       [INTERNET]
           │
           ▼ (HTTPS Cổng an toàn 8443)
  [FortiGate-80F (VIP / Port Forwarding)]
           │
           ▼ (Chuyển tiếp nội bộ)
  [server-01 (192.168.20.20) - Microsoft IIS]
           │
   ┌───────┴──────────────────────────────┐
   ▼                                      ▼
[HP Navigator (Nội bộ)]          [Cổng CĐT (Mới)]
- Nhân viên công ty              - Dành cho CĐT ngoài
- Tra cứu 45+ DA                 - Nhập SĐT -> OTP Zalo
- Mở thư mục LAN file://         - Lọc đúng 1-3 DA của CĐT đó
                                 - Đọc file trực tiếp từ D:\ProjectHP
```

---

## 📋 3. LỘ TRÌNH 3 BƯỚC TRIỂN KHAI THỰC TẾ

### Bước 1: Mở cổng an toàn trên FortiGate (Làm 1 lần duy nhất)
* Thay vì FortiGate phải quản lý danh sách CĐT, FortiGate chỉ tạo:
  * **1 Virtual IP (VIP):** Ánh xạ từ IP WAN cổng `8443` $\rightarrow$ IP nội bộ `192.168.20.20` cổng `80` (hoặc cổng riêng của Cổng CĐT).
  * **1 Firewall Policy:** Cho phép truy cập từ WAN vào VIP này.
  * *Sau này công ty có thêm 100 dự án cũng không cần chỉnh sửa FortiGate nữa!*

### Bước 2: Xây dựng Module Cổng CĐT trên IIS `server-01`
* Tạo thư mục con: `D:\ProjectHP\_CONG-KET-NOI-DU-AN-HP\HP-Navigator\cdt`
* Giao diện: Sử dụng đúng bộ khung đã xây dựng trong file mô phỏng `mo_phong_cde_hoangphuc.html`.
* Kết nối dữ liệu:
  * Đọc danh sách dự án trực tiếp từ `ten-du-an.yaml`.
  * Tệp cấu hình phân quyền CĐT dạng JSON siêu nhẹ:
    ```json
    {
      "0932165231": {
        "ten_cdt": "Anh Hoàng (Sun Group)",
        "du_an": ["THAS", "THDA", "LQD"],
        "thu_muc_cho_xem": ["01_PhapLyDuAn", "02_TKCS", "03_BanVe"]
      }
    }
    ```

### Bước 3: Tích hợp API Zalo ZNS (OTP 1-Chạm)
* Sử dụng Zalo Cloud Account (ZCA) của Hoàng Phúc Lighting.
* Đăng ký Template tin nhắn OTP (ví dụ: *"Ma xac thuc CDE Hoang Phuc cua Quy khach la <OTP>, co hieu luc trong 5 phut."*).
* Khi CĐT bấm *"Nhận mã OTP qua Zalo"*, backend IIS gửi 1 lệnh HTTPS POST lên máy chủ Zalo $\rightarrow$ Điện thoại CĐT nhận tin nhắn Zalo tức thì $\rightarrow$ Điền 6 số để vào kho tài liệu.

---

## 📁 4. TÀI NGUYÊN ĐÍNH KÈM
* File mô phỏng tương tác giao diện CĐT và Quản trị đã lưu sẵn tại:
  `mo_phong_cde_hoangphuc.html` trong cùng thư mục này.
