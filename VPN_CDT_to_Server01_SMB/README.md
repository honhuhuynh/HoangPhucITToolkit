# Dự Án: VPN_CDT_to_Server01_SMB
**Giải Pháp Chia Sẻ Hồ Sơ CDE Trực Tiếp Cho Chủ Đầu Tư (Hoàng Phúc Lighting)**

---

## 📌 1. TỔNG QUAN DỰ ÁN
* **Tên dự án:** `VPN_CDT_to_Server01_SMB`
* **Mục tiêu cốt lõi:**
  1. Cho phép Chủ đầu tư (CĐT) và các đơn vị tư vấn bên ngoài truy cập trực tiếp hồ sơ dự án từ kho dữ liệu CDE gốc tại văn phòng (`H:\` mapped to `\\192.168.20.20\ProjectHP` trên máy chủ `server-01`).
  2. **Chấm dứt việc gửi file qua Google Drive hay Zalo nhóm** nhằm chống thất thoát dữ liệu, kiểm soát phiên bản duy nhất và bảo mật tài liệu thiết kế.
  3. **Không tốn chi phí:** Tận dụng 100% thiết bị hiện có gồm Tường lửa **FortiGate-80F (FortiOS 7.6.7)** và Máy chủ **Windows Server `server-01`**.
* **Trạng thái hiện tại:** **Đã nghiệm thu kết nối kỹ thuật thành công (Proof of Concept - POC Thành Công).** Tạm lưu nhật ký để chuẩn bị cho giai đoạn nâng cấp tích hợp toàn diện quy mô 40+ dự án.

---

## 📁 2. CẤU TRÚC TÀI LIỆU DỰ ÁN

| Tệp tài liệu | Mô tả nội dung |
| :--- | :--- |
| **`README.md`** | Tệp này — Bức tranh tổng thể và tóm tắt thông số cấu hình. |
| **`NHAT_KY_TRIEN_KHAI.md`** | Toàn bộ nhật ký từng bước, các lỗi gặp phải trong thực tế, cách khắc phục và bài học kinh nghiệm. |
| **`HUONG_DAN_CAU_HINH_FORTIGATE.md`** | Hướng dẫn chi tiết từng bước cấu hình trên FortiGate-80F và Windows Server để tái hiện hệ thống khi cần. |
| **`KE_HOACH_TICH_HOP_HP_NAVIGATOR.md`** | Thiết kế giải pháp mở rộng: Tích hợp vào hệ thống **HP Navigator (IIS)** sẵn có để phục vụ bài toán 40+ dự án & OTP Zalo. |
| **`mo_phong_cde_hoangphuc.html`** | Bản mô phỏng tương tác HTML giao diện CĐT xem đa dự án và giao diện quản trị phân quyền. |

---

## 🔑 3. THÔNG SỐ KỸ THUẬT & TÀI KHOẢN HỆ THỐNG

### Máy chủ Server-01:
* **IP nội bộ:** `192.168.20.20` (VLAN Server)
* **Thư mục chia sẻ:** `\\192.168.20.20\ProjectHP` (Tương đương ổ đĩa `H:\` của nhân viên)
* **Thư mục mẫu đã test:** `\\192.168.20.20\ProjectHP\_TEMPLATE DU AN MAU\02_Shared\02_CON\02_TKCS\04_Tong-hop-giai-doan-TKCS-trinh-TD\01_PhapLyDuAn`
* **Tài khoản dịch vụ SMB (Read-Only):**
  * Username: `svc_cde`
  * Password: `HP@Cde2026!`
  * Quyền hạn: Chỉ đọc (Read-only) trên thư mục chia sẻ.

### Tường lửa FortiGate-80F:
* **Phiên bản FortiOS:** 7.6.7
* **IP Quản trị LAN:** `192.168.10.1:10443`
* **Tên miền DDNS WAN:** `hoangphuclighting.fortiddns.com:10443`
* **Tính năng:** Agentless VPN Portals (SSL-VPN Web Mode)
* **Portal:** `Portal_CDT_Test`
* **Bookmark:** `DuAn_Test` (Type: `SMB/CIFS`, Folder: `192.168.20.20/ProjectHP/_TEMPLATE DU AN MAU/02_Shared/02_CON/02_TKCS/04_Tong-hop-giai-doan-TKCS-trinh-TD/01_PhapLyDuAn`, SSO: `svc_cde`)
* **Tài khoản thử nghiệm CĐT:**
  * Username: `0932165231`
  * Password: `HP@2026`
  * Group: `Group_CDT_Test`
* **Firewall Policy:** `VPN_CDT_to_Server01_SMB` (Incoming: `ssl.root` $\rightarrow$ Outgoing: `server`, Service: `SAMBA`/`ALL`, NAT: `Enabled`).

---

## 🧭 4. KẾT LUẬN & ĐỊNH HƯỚNG BƯỚC TIẾP THEO

1. **Về mặt kỹ thuật mạng:** FortiGate Agentless VPN kết nối ngầm SMB với SSO hoàn toàn khả thi và đã chứng minh truy cập được file gốc.
2. **Về mặt trải nghiệm người dùng (UX) & Vận hành:**
   * Cách làm Bookmark trên FortiGate phù hợp cho quy mô nhỏ (1-2 dự án).
   * Với quy mô thực tế của Hoàng Phúc (**hơn 40 dự án, 1 CĐT quản lý nhiều dự án**), mô hình này gây tốn thời gian cấu hình cho IT và CĐT thao tác rườm rà.
3. **Giải pháp dài hạn tối ưu:** Tận dụng hệ thống Web **HP Navigator** (`http://navigator.hoangphuc.bd/`) đang chạy sẵn trên Microsoft IIS của `server-01` để làm Cổng Web CDE đa dự án kết hợp OTP Zalo ZNS.
