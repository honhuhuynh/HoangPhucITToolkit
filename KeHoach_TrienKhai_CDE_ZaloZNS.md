# KẾ HOẠCH THỰC THI HỆ THỐNG CDE BẢO MẬT CHO CHỦ ĐẦU TƯ
## TÍCH HỢP FORTIGATE-80F & XÁC THỰC OTP QUA ZALO ZNS

> **Đơn vị thực hiện:** Đội ngũ Kỹ thuật & CNTT - Công ty Hoàng Phúc Lighting  
> **Phiên bản:** 1.0 | Ngày lập: 21/11/2026  
> **Mục tiêu:** Chia sẻ hồ sơ thiết kế/dự án trực tiếp từ CDE (`H:\`) cho Chủ đầu tư (CĐT) an toàn, 100% tự động, dễ dùng cho người low-tech, chấm dứt việc phát tán file qua Zalo chat và Google Drive.

---

## 1. TỔNG QUAN HIỆN TRẠNG & ĐÁNH GIÁ TÍNH KHẢ THI

### 1.1. Hiện trạng hạ tầng Hoàng Phúc
* **Tường lửa biên:** FortiGate-80F (FortiOS 7.6.7, build 3704).
  * WAN1 (PPPoE VNTT): IP tĩnh `103.17.88.167`.
  * Tên miền DDNS: `hoangphuclighting.fortiddns.com`.
  * Đã kích hoạt SSL-VPN Web Mode (Port quản trị hiện tại: 10443).
* **Máy chủ dữ liệu CDE (`server-01`):** IP nội bộ `192.168.20.20` (VLAN 20 Server).
  * Ổ đĩa chia sẻ: `\\192.168.20.20\ProjectHP` (được ánh xạ thành ổ `H:\` nội bộ).
* **Kênh liên lạc khách hàng:** 
  * Đã có **Zalo Official Account (Zalo OA)** chính thức của Hoàng Phúc Lighting.
  * Đã có danh sách số điện thoại/Zalo cá nhân của đại diện các Chủ đầu tư.

### 1.2. Đánh giá tính khả thi hạ tầng: 9.5 / 10
* **Chi phí mua sắm thiết bị mới:** **0 VNĐ** (Tận dụng 100% phần cứng và license hiện có).
* **Khả năng đáp ứng:**
  * FortiGate-80F có sẵn tính năng **Native SMB/CIFS File Browser** (duyệt file trực tiếp từ `server-01` mà không cần cài thêm phần mềm web trung gian).
  * FortiGate-80F hỗ trợ **Custom SMS/HTTP Gateway** kết nối linh hoạt tới Zalo API.
  * Chi phí vận hành tin nhắn OTP qua Zalo ZNS: Cực rẻ (~200 - 300 VNĐ / 1 tin nhắn OTP).

---

## 2. NGUYÊN TẮC BẢO MẬT & TRẢI NGHIỆM NGƯỜI DÙNG

### 2.1. Đối với Chủ đầu tư (Trải nghiệm cực đơn giản)
1. CĐT bấm vào đường dẫn nhận hồ sơ.
2. Nhập Số điện thoại của mình.
3. Zalo cá nhân nhận ngay tin nhắn chứa mã OTP 6 số từ **Zalo OA Hoàng Phúc Lighting**.
4. Gõ mã OTP -> Màn hình mở thẳng vào thư mục hồ sơ của dự án để xem hoặc tải về máy.
5. **Không cần cài đặt VPN, không cần tài khoản/mật khẩu phức tạp.**

### 2.2. Đối với An toàn thông tin Hoàng Phúc
* **Zero-Trust Network:** CĐT không được cấp IP nội bộ, hoàn toàn bị cách ly khỏi mạng văn phòng (VLAN 10) và các máy chủ khác (VLAN 20).
* **Chống rò rỉ dữ liệu:** Kẻ gian có link hoặc biết số điện thoại cũng không thể vào nếu không cầm điện thoại của CĐT để nhận mã OTP.
* **Bảo vệ dữ liệu gốc:** Tài khoản dịch vụ kết nối tới `ProjectHP` được cấu hình **Read-Only** (Chỉ đọc). CĐT không thể xóa, sửa hay lây nhiễm virus vào server gốc.
* **Nhật ký pháp lý (Audit Trail):** FortiGate ghi log chi tiết thời gian CĐT nhận mã OTP và tải tài liệu về để đối soát tiến độ khi cần.

---

## 3. SƠ ĐỒ KIẾN TRÚC & LUỒNG HOẠT ĐỘNG

```mermaid
sequenceDiagram
    autonumber
    actor CDT as 👔 Chủ Đầu Tư (Low-Tech)
    participant FGT as 🔥 FortiGate-80F (103.17.88.167)
    participant MW as ⚙️ Middleware ZNS (server-01:5000)
    participant ZOA as 📱 Zalo OA Hoàng Phúc (ZNS API)
    participant SMB as 📁 CDE Ổ H:\ (\\192.168.20.20\ProjectHP)

    Note over CDT,FGT: CĐT mở link: https://hoangphuclighting.fortiddns.com:10443
    CDT->>FGT: 1. Nhập Số điện thoại CĐT (VD: 0901234567)
    FGT->>MW: 2. Kích hoạt HTTP Webhook gửi OTP ($phone, $otp)
    MW->>ZOA: 3. Gọi Zalo ZNS API gửi mẫu tin OTP
    ZOA-->>CDT: 4. Zalo cá nhân nhận tin nhắn: "Mã OTP CDE của bạn: 849-201"
    CDT->>FGT: 5. Gõ 6 số OTP vào màn hình
    FGT->>SMB: 6. Xác thực hợp lệ -> Kết nối trực tiếp vào thư mục dự án
    SMB-->>CDT: 7. Hiển thị danh sách file -> CĐT xem và bấm tải về máy
```

---

## 4. KẾ HOẠCH TRIỂN KHAI CHI TIẾT THEO NGÀY (5 NGÀY)

| Thời gian | Hạng mục công việc | Chi tiết kỹ thuật | Đơn vị phụ trách | Sản phẩm đầu ra |
| :--- | :--- | :--- | :--- | :--- |
| **Ngày 1** | **Khởi tạo Zalo ZNS** | 1. Liên kết Zalo OA với tài khoản Zalo Cloud Account (ZCA).<br>2. Đăng ký Mẫu tin (Template) ZNS OTP cho việc phát hành hồ sơ CDE.<br>3. Nạp số dư thử nghiệm (~50.000 VNĐ) và lấy `App ID`, `Secret Key`, `Access Token`. | Phòng Truyền thông / IT | Mẫu tin OTP được Zalo phê duyệt; sẵn sàng API gửi tin. |
| **Ngày 2** | **Quy hoạch CDE trên `server-01`** | 1. Chuẩn hóa cấu trúc thư mục tại `\\192.168.20.20\ProjectHP`.<br>2. Tạo cấu trúc thư mục phát hành: `ProjectHP\<Dự_Án>\02_Phat_Hanh_CDT`.<br>3. Tạo tài khoản Windows local: `svc_cde_reader` với quyền NTFS **Read-Only** duy nhất trên các thư mục `02_Phat_Hanh_CDT`. | IT Systems | Cây thư mục CDE chuẩn hóa; phân quyền chỉ đọc an toàn 100%. |
| **Ngày 3** | **Cài Middleware ZNS trên `server-01`** | 1. Cài đặt Python hoặc Node.js service chạy nền (Port 5000) trên `server-01`.<br>2. Dịch vụ nhận request từ FortiGate và chuyển tiếp an toàn sang Zalo ZNS API.<br>3. Thử nghiệm gửi mã OTP tới các số điện thoại nội bộ. | IT Software / Systems | Dịch vụ gửi mã OTP hoạt động ổn định trong vòng 2-3 giây. |
| **Ngày 4** | **Cấu hình FortiGate-80F** | 1. Cấu hình `config system sms-server` trỏ vào Webhook `http://192.168.20.20:5000`.<br>2. Tạo SSL-VPN Portal dạng Web-Mode có Bookmark SMB trỏ tới thư mục dự án.<br>3. Tạo User theo Số điện thoại CĐT, kích hoạt `two-factor sms`.<br>4. Tạo Policy kiểm soát chặt chẽ chỉ mở dịch vụ SMB vào `server-01`. | IT Network | FortiGate kết nối thông suốt với Zalo ZNS và ổ `H:\`. |
| **Ngày 5** | **Kiểm thử (UAT) & Bàn giao** | 1. Giả lập CĐT dùng điện thoại ngoài văn phòng (4G) đăng nhập nhận OTP.<br>2. Kiểm tra tốc độ tải file bản vẽ, thuyết minh dung lượng lớn.<br>3. Ban hành tài liệu quy trình cho Phòng Dự án / Kỹ thuật. | Toàn đội ngũ IT | Hệ thống nghiệm thu thành công và đưa vào vận hành chính thức. |

---

## 5. HƯỚNG DẪN KỸ THUẬT & MÃ NGUỒN CẤU HÌNH

### 5.1. Cấu hình FortiGate-80F (Thực hiện qua CLI)

```forti
# 1. Khai báo cổng gửi OTP thông qua Middleware ZNS
config system sms-server
    edit "Zalo_ZNS_Gateway"
        set mail-server "http://192.168.20.20:5000/send-otp"
    next
end

# 2. Tạo Portal duyệt trực tiếp vào ổ CDE của từng dự án
config vpn ssl web portal
    edit "Portal_DuAn_KhachSanABC"
        set web-mode enable
        set tunnel-mode disable            # Cấm mở đường hầm mạng nội bộ
        set auto-connect-bookmark enable   # Tự động mở thư mục sau khi nhập OTP
        config bookmark-group
            edit "CDE_Share"
                config bookmarks
                    edit "HoSo_KhachSanABC"
                        set apptype smb
                        set host "192.168.20.20"
                        set path "ProjectHP/KhachSan_ABC/02_Phat_Hanh_CDT"
                        set folder-browsing enable
                        set description "Ho so thiet ke du an Khach San ABC"
                    next
                end
            next
        end
    next
end

# 3. Tạo User theo Số điện thoại của Chủ đầu tư
config user local
    edit "0901234567"
        set type password
        set passwd "HP@2026"               # Mật khẩu cố định đơn giản
        set two-factor sms
        set phone-number "0901234567"
    next
end

config user group
    edit "Group_CDT_KhachSanABC"
        set member "0901234567"
    next
end

# 4. Gán User Group vào Portal tương ứng
config vpn ssl settings
    config authentication-rule
        edit 10
            set groups "Group_CDT_KhachSanABC"
            set portal "Portal_DuAn_KhachSanABC"
        next
    end
end

# 5. Policy kiểm soát an ninh: Chỉ mở duy nhất cổng chia sẻ file vào server-01
config firewall policy
    edit 60
        set name "CDT_to_CDE_SMB_Only"
        set srcintf "ssl.root"
        set dstintf "server"
        set action accept
        set srcaddr "all"
        set dstaddr "192.168.20.20"
        set schedule "always"
        set service "SAMBA"
        set logtraffic all
        set groups "Group_CDT_KhachSanABC"
        set comments "CDT chi duoc doc file tai server-01 sau khi nhap OTP Zalo"
    next
end
```

### 5.2. Mã nguồn Middleware ZNS chạy trên `server-01` (`zns_service.py`)

Dịch vụ nhỏ này viết bằng Python (dưới 50 dòng code), chạy ngầm trên Windows Server:

```python
from flask import Flask, request, jsonify
import requests

app = Flask(__name__)

# Thông tin Zalo OA của Hoàng Phúc Lighting
ZALO_ZNS_URL = "https://business.openapi.zalo.me/message/template"
ACCESS_TOKEN = "DIEN_ZALO_ACCESS_TOKEN_VAO_DAY"
TEMPLATE_ID = "DIEN_TEMPLATE_ID_DA_DUYET"

@app.route('/send-otp', methods=['GET', 'POST'])
def send_otp():
    # Nhận số điện thoại và mã OTP từ FortiGate
    phone = request.args.get('phone') or request.form.get('phone')
    otp = request.args.get('message') or request.form.get('message')

    # Chuẩn hóa số điện thoại dạng 84xxx
    if phone.startswith("0"):
        phone = "84" + phone[1:]

    # Gửi qua Zalo ZNS API
    payload = {
        "phone": phone,
        "template_id": TEMPLATE_ID,
        "template_data": {
            "otp": otp,
            "project_name": "Dự án Hoàng Phúc"
        }
    }
    headers = {
        "access_token": ACCESS_TOKEN,
        "Content-Type": "application/json"
    }

    res = requests.post(ZALO_ZNS_URL, json=payload, headers=headers)
    return jsonify(res.json())

if __name__ == '__main__':
    app.run(host='0.0.0.0', port=5000)
```

---

## 6. QUY TRÌNH VẬN HÀNH THỰC TẾ (SOP)

### 6.1. Khi phát hành hồ sơ đợt mới (Dự án đã có)
* **Kỹ sư Dự án:** Mở ổ `H:\ProjectHP\<Dự_Án>\02_Phat_Hanh_CDT\` -> Copy file mới vào.
* **Gửi thông báo:** Gửi tin nhắn hoặc Zalo cho CĐT:
  > *"Hoàng Phúc Lighting xin thông báo: Hồ sơ thiết kế đợt mới cho dự án [Tên Dự Án] đã được cập nhật lên hệ thống CDE. Kính mời Anh/Chị truy cập tại `https://hoangphuclighting.fortiddns.com:10443` (nhập SĐT để nhận mã OTP qua Zalo) để tải tài liệu."*

### 6.2. Khi khởi tạo dự án mới hoặc CĐT mới
1. Phòng Dự án tạo thư mục `02_Phat_Hanh_CDT` trên ổ `H:\`.
2. Gửi SĐT người nhận cho IT.
3. IT mất **2 phút** khai báo SĐT và Portal trên FortiGate theo mẫu lệnh ở Mục 5.1.

---

## 7. BẢNG ĐỐI CHIẾU AN TOÀN TRƯỚC VÀ SAU KHI TRIỂN KHAI

| Tiêu chí so sánh | Chia sẻ qua Zalo/Drive cũ | Hệ thống CDE + Zalo ZNS mới |
| :--- | :--- | :--- |
| **Nơi lưu trữ file** | Phân tán trên Cloud công cộng / Điện thoại cá nhân | **Tập trung duy nhất trên máy chủ `server-01` (`H:\`)** |
| **Bảo mật truy cập** | Ai có link/nhóm chat đều xem được | **Phải có mã OTP bắn đích danh vào Zalo chính chủ** |
| **Nguy cơ xóa/hỏng file** | Có thể bị xóa nhầm hoặc ghi đè | **Quyền Read-Only tuyệt đối, không thể can thiệp dữ liệu gốc** |
| **Hình ảnh thương hiệu** | Thiếu chuyên nghiệp | **Rất uy tín, chuyên nghiệp qua Zalo OA tích vàng** |
| **Kiểm soát pháp lý** | Không có bằng chứng ai đã lấy file | **Nhật ký FortiGate lưu vết chi tiết từng lượt tải file** |
