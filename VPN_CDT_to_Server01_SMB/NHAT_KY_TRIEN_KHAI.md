# NHẬT KÝ TRIỂN KHAI VÀ THỬ NGHIỆM
**Dự Án: VPN_CDT_to_Server01_SMB**
*Thời gian thực hiện: 21/11/2026*

---

## 📅 GIAI ĐOẠN 1: KHỞI TẠO VÀ XÁC ĐỊNH MỤC TIÊU

* **Bối cảnh:** Hoàng Phúc Lighting cần chia sẻ hồ sơ thiết kế, bản vẽ, pháp lý từ kho dữ liệu CDE (`H:\`) cho Chủ đầu tư (CĐT) và tư vấn giám sát.
* **Vấn đề tồn tại:** 
  * Hiện tại kỹ sư hay gửi qua Google Drive hoặc Zalo chat $\rightarrow$ Dữ liệu bị phân tán, khó quản lý phiên bản mới nhất, nguy cơ lộ lọt tài liệu mật.
* **Yêu cầu kỹ thuật:**
  * Chia sẻ trực tiếp từ thư mục gốc trên máy chủ `server-01` (`192.168.20.20`).
  * Không mua thêm phần cứng mới, không mua license thêm.
  * Tận dụng thiết bị có sẵn: FortiGate-80F (FortiOS 7.6.7) và Windows Server `server-01`.

---

## 🛠️ GIAI ĐOẠN 2: THIẾT LẬP KỸ THUẬT BAN ĐẦU

### 1. Chuẩn bị trên Windows Server `server-01` (`192.168.20.20`):
* Tạo tài khoản người dùng dịch vụ riêng biệt:
  * Username: `svc_cde`
  * Mật khẩu: `HP@Cde2026!`
* Phân quyền: Cấp quyền **Chỉ đọc (Read-Only)** trên thư mục dự án:
  `\\192.168.20.20\ProjectHP\_TEMPLATE DU AN MAU\02_Shared\02_CON\02_TKCS\04_Tong-hop-giai-doan-TKCS-trinh-TD\01_PhapLyDuAn`
  * Ngăn chặn tuyệt đối việc CĐT vô tình xóa, sửa, hoặc ghi đè file gốc của công ty.

### 2. Cấu hình trên FortiGate-80F:
* **Giao diện FortiOS 7.6:** Lưu ý tính năng *SSL-VPN Portals* và *SSL-VPN Settings* đã được đổi tên thành **`Agentless VPN Portals`** và **`Agentless VPN Settings`**.
* **Tạo Portal:** Đặt tên `Portal_CDT_Test`.
* **Tạo Bookmark:** Đặt tên `DuAn_Test`, loại `SMB/CIFS`.
  * Thiết lập cơ chế **SSO Alternative**: Điền tài khoản `svc_cde` / `HP@Cde2026!`.
  * Mục đích: Khi CĐT đăng nhập vào portal, FortiGate tự động dùng tài khoản `svc_cde` để mở share Windows, CĐT không bị hỏi mật khẩu Windows lần thứ 2.
* **Tạo User & Group:**
  * Local User: `0932165231` (Mật khẩu: `HP@2026`).
  * User Group: `Group_CDT_Test` (loại Firewall, thành viên: `0932165231`).
* **Gán quyền (Portal Mapping):** Trong *Agentless VPN Settings*, map `Group_CDT_Test` vào `Portal_CDT_Test`.
* **Firewall Policy:**
  * Tên Policy: `VPN_CDT_to_Server01_SMB`
  * Incoming: `Agentless VPN interface (ssl.root)`
  * Outgoing: `vlan for server (server)`
  * Source: `all` + User/group: `Group_CDT_Test`
  * Destination: `server address` (`192.168.20.20`)
  * Service: `SAMBA` (hoặc `ALL`)
  * NAT: `Enabled`

---

## ⚠️ GIAI ĐOẠN 3: CÁC SỰ CỐ THỰC TẾ & CÁCH KHẮC PHỤC

Trong quá trình test thực tế từ môi trường bên ngoài và nội bộ, hệ thống đã gặp 3 sự cố kỹ thuật và đã được xử lý triệt để:

### Sự cố 1: `ERR_CONNECTION_TIMED_OUT` khi truy cập từ 4G điện thoại
* **Hiện tượng:** Truy cập `https://hoangphuclighting.fortiddns.com` trên điện thoại bị quay vòng và báo Timeout.
* **Nguyên nhân:** Cổng chuẩn 443 không mở (bị chặn bởi nhà mạng ISP VNTT hoặc đang dùng cho dịch vụ khác). FortiGate Agentless VPN đang lắng nghe trên cổng **10443**.
* **Khắc phục:** Bắt buộc nhập rõ số cổng trong URL: 
  `https://hoangphuclighting.fortiddns.com:10443` $\rightarrow$ Kết nối thành công ngay lập tức.

### Sự cố 2: `ERR_NETWORK_ACCESS_DENIED` khi test từ máy tính LAN nội bộ
* **Hiện tượng:** Máy tính văn phòng gõ `https://hoangphuclighting.fortiddns.com:10443` bị Chrome chặn lỗi mạng.
* **Nguyên nhân:** Lỗi Hairpin NAT (máy nội bộ đi ra ngoài IP WAN rồi vòng ngược lại chính router nội bộ mà chưa cấu hình NAT Loopback).
* **Khắc phục:** 
  * Khi đứng trong mạng nội bộ: Truy cập bằng IP LAN FortiGate `https://192.168.10.1:10443`.
  * Khi test từ ngoài: Dùng 4G điện thoại hoặc phát Wi-Fi di động để kiểm tra đúng luồng của CĐT.

### Sự cố 3: Lỗi `400 Bad Request` và `Forbidden: You are not allowed to access /remote/network`
* **Hiện tượng:** CĐT đăng nhập thành công vào Portal, nhìn thấy icon `DuAn_Test`. Nhưng khi click vào `DuAn_Test` thì trang web báo lỗi `400 Bad Request` và `Forbidden`.
* **Nguyên nhân sâu xa:**
  1. Trong cấu hình Bookmark FortiGate, đường dẫn ban đầu được điền bằng dấu gạch chéo ngược Windows: `\\192.168.20.20\ProjectHP\...`.
  2. Do FortiOS chạy nhân Linux, hệ thống tự động thêm `//` vào đầu. Chuỗi URL bị biến thành `rootpath=2F2F5C5C3139322E...` (tương đương `//\\192.168.20.20...`), dẫn đến trình phân tích cú pháp bị lỗi `400 Bad Request` và từ chối cấp quyền `Forbidden`.
* **Khắc phục:**
  * Sửa lại đường dẫn Bookmark theo chuẩn URI Linux (dùng dấu gạch xuôi `/`, không có `\\` ở đầu):
    `192.168.20.20/ProjectHP/_TEMPLATE DU AN MAU/02_Shared/02_CON/02_TKCS/04_Tong-hop-giai-doan-TKCS-trinh-TD/01_PhapLyDuAn`
  * Kết quả: Bấm vào mở ra ngay lập tức, hiển thị danh sách tệp `Thumbs.db` và các nút chức năng.

---

## ✅ GIAI ĐOẠN 4: KẾT QUẢ NGHIỆM THU KỸ THUẬT (POC)

* Đăng nhập thành công từ Internet bên ngoài vào cổng 10443.
* Tự động xác thực tài khoản `svc_cde` vào thẳng kho file Windows Server `server-01`.
* Duyệt thư mục và tải tệp từ ổ đĩa `H:\` trơn tru trên nền trình duyệt web, không cần cài FortiClient hay phần mềm VPN nào.

---

## 🔍 GIAI ĐOẠN 5: ĐÁNH GIÁ TRẢI NGHIỆM (UX) & BÀI TOÁN THỰC TẾ

Sau khi thử nghiệm thành công, CĐT và ban quản lý đưa ra nhận xét then chốt:
1. **Thao tác còn rườm rà:** CĐT phải nhớ Username + Password, vào portal lại phải tìm click vào bookmark.
2. **Quy mô lớn (40+ dự án):**
   * Hoàng Phúc có hơn 40 dự án, mỗi dự án nhiều thư mục.
   * 1 CĐT quản lý nhiều dự án khác nhau.
   * Nếu dùng FortiGate: IT phải tạo hàng trăm bookmark, cấu hình policy thủ công liên tục $\rightarrow$ Quá tải, không thể nhân rộng (Unscalable).

---

## 🚀 GIAI ĐOẠN 6: PHÁT HIỆN HẠ TẦNG VÀ LỘ TRÌNH TƯƠNG LAI

* **Phát hiện quan trọng:** Trên máy chủ `server-01` (`192.168.20.20`) đã có sẵn trang web nội bộ **`HP Navigator`** (`http://navigator.hoangphuc.bd/` chạy trên Microsoft IIS 10.0, đường dẫn `D:\ProjectHP\_CONG-KET-NOI-DU-AN-HP\HP-Navigator`).
* Hệ thống này đã có sẵn:
  * 49 dự án chuẩn hóa (`ten-du-an.yaml`).
  * 50 nhóm Zalo OA tương ứng (`lien-ket-zalo.yaml`).
* **Định hướng bước tiếp theo:** 
  * Tận dụng máy chủ IIS này để phát triển **Cổng CDE Đa Dự Án cho CĐT**.
  * CĐT chỉ cần nhập Số điện thoại $\rightarrow$ Nhận OTP Zalo $\rightarrow$ Vào Dashboard xem đúng các dự án của mình $\rightarrow$ Tải file trực tiếp từ `H:\`.
  * Tường lửa FortiGate chỉ cần mở 1 cổng an toàn duy nhất vào Web IIS của Server-01.

---

## 🏆 GIAI ĐOẠN 7: TRIỂN KHAI VÀ NGHIỆM THU HOÀN TẤT `MODULE-CDT` (23/11/2026)

### 1. Nguyên tắc tuân thủ nghiêm ngặt:
* **Sao lưu dữ liệu trước khi thao tác:** Đã tạo bản sao lưu toàn bộ thư mục gốc tại `H:\_CONG-KET-NOI-DU-AN-HP\HP-Navigator\_backup_truoc_khi_tao_module-cdt_20261123_0840`.
* **Độc lập tuyệt đối (Strict Modularization):** Toàn bộ mã nguồn, cấu hình, giao diện của tính năng CĐT được đặt riêng biệt 100% trong `H:\_CONG-KET-NOI-DU-AN-HP\HP-Navigator\module-cdt\`. Không làm thay đổi hay xáo trộn bất kỳ dòng code nào của `HP-Navigator` hiện hữu (`HP-Navigator.html`, `build_navigator.py`, `config.yaml`, `tudien_nghiepvu.yaml` giữ nguyên vẹn).

### 2. Các thành phần đã xây dựng hoàn chỉnh:
1. **Chuyển đổi ma trận phân quyền (`chuyen_doi_ma_tran.py`):**
   * Đọc trực tiếp từ file thực tế `HP-MaTran-PhanPhoi-TaiLieu_2026-07-04.xlsx` (sheet `05_GanCanBo_TheoDuAn`).
   * Trích xuất và chuẩn hóa 27 số điện thoại cán bộ CĐT (26 CĐT thực tế + 1 Admin thử nghiệm `0932165231`).
   * Phản ánh chính xác quan hệ n:m (1 CĐT phụ trách nhiều dự án, ví dụ: Mr. Quang 5 dự án, Mr. Quốc 4 dự án, Mr. Khánh 3 dự án).
   * Sinh cấu hình chuẩn `module-cdt/phan-quyen-cdt.yaml`.
2. **Xác thực phân quyền trên đĩa cứng (`kiem_tra_phan_quyen.py`):**
   * Chạy kiểm tra đối chiếu đường dẫn thư mục `H:\` của tất cả 27 CĐT $\rightarrow$ **Đạt 100% hợp lệ, 0 lỗi**.
3. **Máy chủ dịch vụ API & Bảo mật (`server.py`):**
   * Chạy trên nền tảng Starlette (ASGI) + Uvicorn + PyJWT + PyYAML.
   * Xác thực 2 lớp: SĐT Whitelist $\rightarrow$ Mã xác thực OTP qua Zalo $\rightarrow$ Cấp JWT Token thời hạn 8 tiếng.
   * Ngăn chặn hoàn toàn việc rò rỉ thư mục nội bộ: Ở cấp gốc dự án chỉ hiển thị `02_Shared` và `03_Published`, giấu kín `01_WIP` và `04_Archive`.
   * Chống tấn công duyệt thư mục trái phép (Path Traversal Protection) và kiểm tra danh sách cho phép (Whitelist Check) trên mọi API tải và xem file.
4. **Giao diện Cổng CĐT (`module-cdt/web/index.html`):**
   * Thiết kế chuẩn nhận diện thương hiệu Hoàng Phúc (Navy & Gold), giao diện phẳng, tối ưu hóa di động cho cán bộ CĐT mở tại công trường.
   * Tự động điều hướng và hiển thị danh thiếp CĐT, chuyển đổi nhanh giữa các dự án phụ trách.
   * Xem trước trực tuyến tài liệu PDF và ảnh ngay trên trình duyệt mà không cần tải về máy.
   * Nút bấm tiện ích mở thẳng nhóm Zalo trao đổi dự án (`zalo://`).
5. **Bảng điều khiển Quản trị (`module-cdt/web/admin.html`):**
   * Dành cho kỹ sư quản lý Hoàng Phúc theo dõi 27 tài khoản CĐT và các dự án liên kết.
   * Tích hợp tính năng "Xem thử (Simulate Login)" 1 click để kiểm tra quyền truy cập của bất kỳ CĐT nào.
6. **Bộ kịch bản khởi động & kiểm thử tự động:**
   * `Khoi-Dong-CDE-Portal.bat`: Khởi động dịch vụ cổng 8088 và tự động bật trình duyệt.
   * `test_portal.py`: Kiểm thử tự động 12 tiêu chí bảo mật và tính năng. **Kết quả: 12/12 ĐẠT 100%**.

---

## 🔒 GIAI ĐOẠN 8: CHUYỂN ĐỔI CHẾ ĐỘ THỬ NGHIỆM ĐỘC QUYỀN (23/11/2026)

* **Yêu cầu của người dùng:** Đang trong giai đoạn xây dựng và kiểm thử công cụ, bỏ toàn bộ số điện thoại của Chủ đầu tư thực tế, thay vào đó là số điện thoại của anh (`0932165231`) để kiểm thử trước, khi nào hoàn thiện mới đổi lại số CĐT sau.
* **Các bước đã thực hiện:**
  1. **Lưu trữ danh bạ CĐT thực tế:** Đã sao lưu toàn bộ danh sách phân quyền 26 CĐT thật trích xuất từ Excel sang `H:\_CONG-KET-NOI-DU-AN-HP\HP-Navigator\module-cdt\phan-quyen-cdt-thuc-te.yaml`.
  2. **Tạo kịch bản chuyển đổi (`chuyen_sang_che_do_test.py`):** Tự động quét toàn bộ 50 dự án CDE trên ổ đĩa `H:\` và gán trọn vẹn vào duy nhất SĐT `0932165231`.
  3. **Cập nhật giao diện `index.html`:**
     * Thêm thông báo chế độ kiểm thử.
     * Mặc định điền sẵn số `0932165231`.
     * Xóa bỏ các nút chọn số CĐT cũ, chỉ để lại 1 nút chọn nhanh SĐT `0932165231` (Quản lý 50 dự án).
  4. **Cập nhật giao diện `admin.html`:** Thêm banner trạng thái chế độ kiểm thử nội bộ.
  5. **Kiểm thử tự động lại (`test_portal.py`):** **12/12 ĐẠT 100%**. SĐT `0932165231` truy cập, nhận OTP, tải danh sách 50 dự án, mở file, xem trước PDF trơn tru.

---

## 🛡️ GIAI ĐOẠN 9: NÂNG CẤP BẢO MẬT PHÂN QUYỀN CHUYÊN SÂU, TÍCH HỢP ZALO ZNS & TỐI ƯU UX CĐT (23/11/2026)

### 1. Chuẩn hóa tên gói sản phẩm & Thư mục triển khai:
* Đổi tên gói từ `module-cdt` thành **`HP CDE Portal`** (Môi trường Dữ liệu Chung ISO 19650 cho Chủ Đầu Tư).
* Thư mục triển khai chính thức: `H:\_CONG-KET-NOI-DU-AN-HP\HP-Navigator\HP CDE Portal\`.

### 2. Thiết kế và tích hợp dịch vụ Zalo ZNS (Zalo Cloud OpenAPI):
* Tạo file cấu hình `zalo_config.json` hỗ trợ chuyển đổi linh hoạt:
  * `enabled: false`: Chế độ giả lập (Simulator) tự sinh OTP trên màn hình phục vụ kiểm thử nội bộ.
  * `enabled: true`: Gửi OTP thật tới Zalo cá nhân của CĐT qua Zalo Cloud OpenAPI (`https://business.openapi.zalo.me/message/template`).
* Tạo service `zalo_service.py` bằng thư viện native Python `urllib` đảm bảo độc lập, không phụ thuộc thư viện bên ngoài.
* Làm rõ tên miền dịch vụ chính thức của VNG Zalo Cloud: `https://business.zalo.me/` và `https://zns.zalocloud.com/` (tránh nhầm lẫn với tên miền rao bán quốc tế `zalocloud.com`).

### 3. Cơ chế bảo mật cách ly dự án & thư mục chuyên sâu (Strict Scoping & Isolation):
* **Khóa cứng dự án bằng Project-Scoped JWT Token:**
  * Payload của Token được gắn thêm trường `project`. Khi người dùng truy cập bằng link khóa cứng dự án, hệ thống cô lập phiên làm việc, chỉ hiển thị duy nhất dự án được chỉ định, khóa dropdown chuyển dự án và ẩn nút chọn dự án khác.
* **Cách ly thư mục sâu (Folder Isolation):**
  * Đối với các CĐT chỉ được phân quyền các thư mục con cụ thể (ví dụ: Chị Loan chỉ được duyệt `02_HoSo_ThietKeCoSo` và `04_Tong-hop-giai-doan-TKBVTC-trinh-TD`):
    1. **Ẩn hoàn toàn `02_Shared` và `03_Published`** ở thư mục gốc. Hệ thống hiển thị trực tiếp các thư mục con được giao kèm nhãn giai đoạn (`[Hồ sơ TKCS]`, `[Hồ sơ TKBVTC]`).
    2. **Ẩn sạch cấu trúc nội bộ trên Breadcrumb:** Đường dẫn điều hướng hiển thị rút gọn dạng `THCSHN / 02_HoSo_ThietKeCoSo`, giấu kín hoàn toàn các cấp cha nội bộ như `02_Shared/02_CON/02_TKCS/...`. Nút mã dự án gốc luôn bấm được để CĐT quay về danh sách thư mục được phân quyền.
    3. **Chặn cứng Backend (HTTP 403 Forbidden):** Mọi hành vi cố tình sửa URL để duyệt lùi vào các thư mục cha hoặc duyệt sang các nhánh thư mục khác đều bị chặn đứng với mã lỗi 403.

### 4. Cơ chế Sao chép link chia sẻ an toàn & Quản trị trạng thái CĐT (`admin.html`):
* Bổ sung nút bấm **Kích hoạt / Tạm khóa (1-click status toggle)** ngay tại cột Trạng thái trên Bảng Quản trị Admin và API `/api/admin/toggle-cdt-status`. Khi tạm khóa, tài khoản CĐT bị vô hiệu hóa tức thì mà không cần xóa dữ liệu.
* Nâng cấp tính năng **Copy link gửi CĐT**:
  * **Tùy chọn 1 (Khuyên dùng - Chuẩn bảo mật OTP Zalo 100%):** Tạo link sạch dạng `http://<domain>/?project=<MÃ_DA>` (không chứa token hay số điện thoại). Người nhận bắt buộc phải nhập đúng SĐT và nhận mã OTP qua Zalo chính chủ mới vào được. Dù CĐT có chuyển tiếp link cho người ngoài thì người ngoài cũng không thể đăng nhập được.
  * **Tùy chọn 2 (Truy cập nhanh):** Tạo link có sẵn Project-Scoped Token đã khóa cứng dự án để phục vụ gửi xem nhanh hoặc thử nghiệm.

### 5. Khắc phục triệt để các lỗi phát sinh trong quá trình thử nghiệm:
* **Lỗi `badge is not defined` & `sel is not defined`:** Khai báo chuẩn xác các phần tử DOM ngay tại đầu hàm `khoiTaoDuAn()`, chấm dứt hoàn toàn tình trạng văng màn hình đăng nhập.
* **Xử lý lưu vết `localStorage`:** Khi người dùng mở liên kết mới, hệ thống tự động kiểm tra và xóa sạch token cũ của tài khoản khác trong trình duyệt để tránh nhận nhầm phiên làm việc.

### 6. Chuẩn hóa giao diện Portal theo yêu cầu người dùng (`index.html`):
* **Loại bỏ hoàn toàn danh sách tài khoản gợi ý & banner thử nghiệm:** Màn hình đăng nhập không hiển thị bất kỳ số điện thoại hay tài khoản mẫu nào. Ô nhập để trống (`value=""`), **người dùng tự gõ số điện thoại chính chủ của họ** để nhận OTP.
* **Gỡ bỏ 2 nút không cần thiết:** Nút `[Sao chép link]` và `[Nhóm Zalo]` tại trang hồ sơ dự án đã được loại bỏ hoàn toàn để giao diện gọn gàng, tránh phát tán link và giúp CĐT tập trung vào tra cứu tài liệu.
* **Thay đổi bố cục (Layout Reordering):** Di chuyển khối **`DANH SÁCH CÁC DỰ ÁN CDE`** dạng thẻ lên vị trí **phía trên `THƯ MỤC NHÁNH`**, giúp CĐT có nhiều dự án dễ dàng quan sát, chuyển đổi dự án ngay phía trên và theo dõi hồ sơ/thư mục cập nhật tức thì bên dưới.

### 7. Kết quả kiểm thử nghiệm thu:
* Bộ test tự động `test_portal.py`: **12/12 bài test ĐẠT 100%**.
* Kịch bản test phân quyền chi tiết cho CĐT `0938068743` (Chị Loan - BQLDAXD Thuận An): Khóa cứng dự án `THCSHN`, thư mục gốc chỉ hiện 2 thư mục được giao, chặn 403 tuyệt đối khi truy cập `02_Shared` $\rightarrow$ **ĐẠT 100%**.

---

## 🔐 GIAI ĐOẠN 10: TÁCH CỔNG ADMIN LAN NỘI BỘ & SIẾT CHẶT BẢO MẬT GO-LIVE (25/11/2026)

### 1. Tách kiến trúc 2 cổng độc lập (`server.py` chạy song song):
* **Cổng Public CĐT (`8088` - `app`):** Chỉ phục vụ giao diện tra cứu CĐT (`/`) và các API `/api/auth/*`, `/api/cdt/*`. **Loại bỏ hoàn toàn route `/admin` và `/api/admin/*`** (trả `404 Not Found`), đồng thời gỡ link `/admin` khỏi Footer của `index.html`. Khi mở Cloudflare Tunnel hay FortiGate NAT chỉ trỏ vào cổng `8088`.
* **Cổng Quản trị Admin Nội Bộ (`8089` - `admin_app`):** Phục vụ Bảng Quản trị tại `http://127.0.0.1:8089/` (và IP LAN công ty), được bảo vệ bởi **`LANOnlyMiddleware`**:
  * Chỉ cho phép IP thuộc dải Loopback/Private LAN (`127.0.0.1`, `192.168.x.x`, `10.x.x.x`, `172.16-31.x.x`).
  * Chặn cứng **HTTP 403 Forbidden** mọi kết nối đến từ IP Public hoặc mang header của Tunnel/Proxy (`CF-Connecting-IP`, `CF-Ray`, `X-Forwarded-For`, `X-Real-IP`, `Forwarded`, `Via`).
  * Bổ sung cấu hình `cde_portal_url` động trên Admin Panel (`/api/admin/portal-info`, `/api/admin/save-portal-url`) giúp nút *"Copy link gửi CĐT"* và *"Xem thử"* tự động trỏ đúng sang Cổng Public `8088` hoặc tên miền thật của CĐT.

### 2. Khắc phục các lỗ hổng bảo mật & Lỗi logic trọng yếu:
* **OTP Hardening:** Gỡ bỏ hoàn toàn backdoor OTP cứng (`682915`); áp dụng **Cooldown 60 giây** giữa 2 lần gửi OTP (chống spam tin nhắn ZNS) và **khóa OTP sau 5 lần nhập sai liên tiếp** (`HTTP 429`).
* **One-Time File Download Ticket:** Thêm `POST /api/cdt/download-ticket` sinh ticket ngắn hạn **120 giây** khóa đúng 1 tệp khi Xem/Tải $\rightarrow$ Không làm lộ JWT Session Token 8 tiếng trên thanh URL/lịch sử trình duyệt.
* **Chống Path Traversal & Kiểm tra Hết hạn:** Dùng `os.path.realpath()` + `os.path.commonpath()` kiểm soát đường dẫn an toàn; thực thi kiểm tra ngày `het_han` trực tiếp trên Backend.
* **Nâng cấp Zalo ZNS Auto-Refresh (`zalo_service.py`):** Hỗ trợ cấu hình `app_id`, `secret_key`, `refresh_token` tự động làm mới `access_token` Zalo OpenAPI v4 và ghi atomic vào `zalo_config.json`.
* **Phân quyền Độc lập Từng Dự án (`admin.html` & `server.py`):** Khắc phục lỗi modal sửa CĐT ghi đè chung 1 bộ thư mục lên mọi dự án; hỗ trợ tùy chỉnh thư mục & ngày hết hạn riêng cho từng dự án (kèm nút áp dụng nhanh hàng loạt).
* **Làm sạch dữ liệu hiển thị & chống XSS:**
  * Ẩn thư mục `_agent-scan` và tệp rác/tệp tạm (`Thumbs.db`, `desktop.ini`, `~$*`, `.tmp`, `.bak`, `.lck`).
  * Gắn badge phân biệt rõ `[Phối hợp • TKCS]` vs `[Chính thức • TKCS]` / `[Chính thức • TKBVTC]`, rút gọn mục hiển thị quyền gọn gàng dưới tên dự án, đồng bộ cờ `is_full_access`.
  * Chuyển toàn bộ nút Xem/Tải/Quản trị sang DOM Event Listener + `innerText`, khắc phục lỗi liệt nút khi tên file có dấu nháy đơn `'`, đồng thời mã hóa `Content-Disposition` chuẩn **RFC 5987** giữ nguyên tên file tiếng Việt có dấu khi tải về.

### 3. Bổ sung tính năng vận hành Doanh nghiệp & Tài nguyên Offline:
* **Tài nguyên Offline (`web/vendor/`):** Tải cục bộ `tailwindcss.js` và `lucide.min.js`, không phụ thuộc Internet CDN.
* **Tải nhiều tệp / Cả thư mục dạng `.zip` (`POST /api/cdt/download-zip`):** Nén trực tiếp tối đa 300 tệp / 500 MB và tự động dọn tệp tạm.
* **Nhật ký kiểm toán (Audit Log):** Tự động ghi lịch sử đăng nhập, xem, tải file, tải ZIP và thao tác quản trị vào `logs/audit_YYYY-MM.jsonl`, hiển thị trực tiếp trên tab *"Nhật ký Truy cập & Tải hồ sơ"* của Admin LAN.
* **Ghi cấu hình an toàn & Script chạy nền:** Ghi YAML qua tệp tạm (`os.replace`), gom bản sao lưu vào `backups/` (giữ 20 bản); cập nhật `Khoi-Dong-CDE-Portal.bat`, `copy_folder_link.py`, và bổ sung `Cai-Dat-Dich-Vu-Windows.bat` chạy nền tự động qua Task Scheduler.

### 4. Kết quả kiểm thử nghiệm thu sau nâng cấp:
* Bộ test `test_portal.py` (**11/11 bài test bảo mật tách cổng, OTP, ticket, ZIP, Audit Log**): **ĐẠT 100%**.
* Kiểm tra cú pháp JS (`node --check`) trên `index.html` & `admin.html`, test phân quyền độc lập từng dự án & chặn quá hạn, và test HTTP trực tiếp trên 2 cổng sống `8088` (Public) + `8089` (Admin LAN): **ĐẠT 100%**.

---

## 👁️ GIAI ĐOẠN 11: TRÌNH XEM TRỰC TIẾP HỒ SƠ OFFICE, ZIP & MÔ HÌNH 3D IFC OFFLINE TRÊN WEB (25/11/2026)

### 1. Bộ chuyển đổi & dựng xem trước nội bộ 100% không qua máy chủ ngoài (`preview_service.py`):
* **Excel (`.xlsx`, `.xlsm`) & `.csv`:** Dùng `openpyxl` / `csv` dựng thành bảng HTML có thanh chuyển đổi nhiều Sheet và ô tìm kiếm lọc dòng trực tiếp trên trình duyệt (an toàn dữ liệu nội bộ, không đẩy lên Google Docs/Office Online).
* **Word (`.docx`):** Dùng `python-docx` trích xuất tiêu đề, đoạn văn, bảng biểu và hình ảnh nhúng (base64 inline) sang giao diện đọc tài liệu sạch đẹp.
* **Kho lưu trữ nén (`.zip`):** Liệt kê nhanh cây danh sách tệp, dung lượng và tỷ lệ nén bên trong bằng `zipfile`.
* **Hỗ trợ mở rộng LibreOffice (`chuyen_doi_libreoffice_sang_pdf`):** Sẵn sàng tự động chuyển `.doc`, `.xls`, `.ppt`, `.pptx` sang PDF khi máy chủ được cài đặt LibreOffice (`soffice`).

### 2. Trình xem mô hình BIM 3D OpenBIM `.ifc` Offline (`web/ifc_viewer.html`):
* Tải cục bộ bộ thư viện 3D & WebAssembly vào `web/vendor/` (`three.min.js` v0.147.0, `OrbitControls.js`, `web-ifc-api-iife.js` v0.0.57, `web-ifc.wasm`), vận hành 100% nội bộ không cần Internet ngoài.
* Hỗ trợ xoay/zoom/pan mô hình 3D, căn khung hình (`Fit View`), chế độ lưới khung (`Wireframe`), chuyển nền Sáng/Tối, **mặt cắt ngang theo cao độ Y**, nhấp đúp xem thông tin cấu kiện BIM (Loại IFC, Tên, GUID) và cảnh báo an toàn trước khi mở các tệp `.ifc` dung lượng lớn (> 120 MB).

### 3. Làm sạch hiển thị & Nối luồng API (`server.py`, `web/index.html`):
* Ẩn sạch các tệp điều khiển/tạm nội bộ mới phát hiện khi rà soát dự án `THAS` (`README*`, `.md`, `.bak_meta`, `.pcp`) qua `TEP_RAC_AN` & `DUOI_TEP_TAM`.
* Mở rộng `kiem_tra_ho_tro_xem_truoc()` trong `api_danh_sach_tep`, thêm route `/ifc-viewer` trên cổng Public `8088`, cập nhật `api_tai_hoac_xem_tep` ghi Audit Log `PREVIEW_FILE` đầy đủ trước khi trả bản xem trước HTML/3D IFC.

### 4. Kết quả kiểm thử nghiệm thu Giai đoạn 11:
* `test_portal.py`: **12/12 bài test ĐẠT 100%**, bao gồm kiểm thử thực tế trên dữ liệu thật của dự án `THAS` (`MaHoSo.xlsx`, `THAS-HPC-ZZ-ZZ-FSR-ZZ-0001_BaoCaoDanhGiaTruocKhiDieuChinhCTDT_C01_S2.docx`, `THAS-HPC-ZZ-ZZ-IE-ES-0001.ifc`), kiểm tra `can_preview=True`, `/ifc-viewer` (`200`), và toàn bộ tài nguyên WebAssembly/Three.js tại `/vendor/`.
* Kiểm tra cú pháp JS (`node --check`) trên `index.html`, `admin.html` & `ifc_viewer.html`: **JS_SYNTAX_OK**.
* Khởi động lại dịch vụ 2 cổng sống `8088` (Public) + `8089` (Admin LAN) và xác nhận HTTP trực tiếp **200 OK**.

### 5. Nâng cấp Streaming ZIP đa GB & Tự nhận diện đường dẫn `server-01` (25/11/2026):
* **Streaming ZIP tới 4 GB (`ZIP_STORED` + `ZIP64`):** Nâng cấp `api_tai_zip_thu_muc` dùng `StreamingResponse` kết hợp cơ chế ticket ngắn hạn `POST /api/cdt/download-zip-ticket` $\rightarrow$ `GET /api/cdt/download-zip?ticket=...`. Không tạo tệp tạm trên đĩa, bỏ `res.blob()` ở `web/index.html` (không ngốn RAM máy CĐT), trả byte đầu tiên `< 1 giây` giúp tải hồ sơ `.ifc` > 500 MB mượt mà qua cả FortiGate lẫn Cloudflare Tunnel.
* **Tự động nhận diện kho gốc `GOC_O_H` (`D:\ProjectHP` vs `H:\`):** `server.py`, `kiem_tra_phan_quyen.py`, `chuyen_sang_che_do_test.py` tự dò thư mục cha chứa `_CONG-KET-NOI-DU-AN-HP` (hoặc biến môi trường `HP_CDE_DATA_ROOT`) $\rightarrow$ chạy đúng trên `server-01` dưới tài khoản `SYSTEM` (`D:\ProjectHP`) lẫn máy trạm (`H:\`).
* **Quy chuẩn xuất bản `.ifc` cho CĐT (`web/ifc_viewer.html` & `README.md`):** Tệp `.ifc` tổng hợp **> 500 MB** khuyến nghị CĐT tải về máy tính; các tệp `.ifc` muốn xoay 3D trực tiếp trên Web/di động được kỹ sư tách xuất bản theo bộ môn/khối nhà **< 100–120 MB**.
* **Hỗ trợ IIS Sub-path (`/cde/` & `/cde-admin/`) + Bộ cấu hình `server-01` + DuckDNS (`trien_khai_server01/`):**
  * Thêm `SubpathPrefixMiddleware` trong `server.py` (kết hợp `window.HP_API_BASE` & đường dẫn `vendor/` tương đối trong `index.html`, `admin.html`, `ifc_viewer.html`) để hệ thống chạy song song mượt mà cả ở gốc `/` (`https://hoangphuccde.duckdns.org:8443/`) lẫn dưới IIS nội bộ `http://navigator.hoangphuc.bd/cde/` & `/cde-admin/`.
  * Siết `LANOnlyMiddleware`: cho phép IIS ARR cục bộ `127.0.0.1` chuyển tiếp `/cde-admin/` chỉ khi `Host` thuộc LAN/`navigator.hoangphuc.bd` và mọi IP trong `X-Forwarded-For`/`X-Real-IP` đều là IP nội bộ; vẫn chặn cứng `403` mọi tên miền Public và header Cloudflare/Proxy.
  * Tạo sẵn bộ cấu hình triển khai tại `trien_khai_server01/` (`iis_subpath\cde\web.config`, `iis_subpath\cde-admin\web.config`, `caddy_duckdns\Caddyfile`, `update_duckdns.ps1`, `Cai-Dat-Caddy-Va-DuckDNS.bat`, `HUONG_DAN_SERVER01.md`).
  * `test_portal.py`: **14/14 bài kiểm thử ĐẠT 100%** (`JS_SYNTAX_OK`).

---

## 🌐 GIAI ĐOẠN 12: TRIỂN KHAI CHÍNH THỨC LÊN `SERVER-01` (`:8443` HTTPS SSL), TỐI ƯU MOBILE & VÁ BẢO MẬT (25/11/2026)

### 1. Triển khai sản xuất an toàn trên `server-01` (`192.168.20.20`):
* **Nguyên tắc không gián đoạn sản xuất:** Kiểm tra `rewrite.dll` và `requestRouter.dll` trên `server-01` đều `False` $\rightarrow$ không cài ARR/URL Rewrite trong giờ làm việc để bảo vệ IIS hiện hữu (`navigator.hoangphuc.bd`, `/drive`, `:8888`).
* **Cài đặt Python 3.12.8 cô lập:** Cài vào `C:\Program Files\Python312\` với cờ `PrependPath=0 /norestart` (không ảnh hưởng `_python` của `HP-Navigator`), cài đủ 6 thư viện lõi (`starlette`, `uvicorn`, `pyjwt`, `pyyaml`, `openpyxl`, `python-docx`).
* **Dịch vụ Windows (`HoangPhuc_CDE_Portal_Service`):** Khởi chạy nền bằng `pythonw.exe` dưới tài khoản `NT AUTHORITY\SYSTEM`, tự động nhận diện kho gốc `D:\ProjectHP`.
* **HTTPS SSL công khai (`Caddy :8443` + DuckDNS + FortiGate-80F):**
  * Cài `C:\caddy\caddy.exe` kèm plugin `github.com/caddy-dns/duckdns` + Task Scheduler `HoangPhuc_Caddy_HTTPS` (`auto_https disable_redirects`, `admin off` để không đụng IIS cổng 80). Chứng chỉ SSL **Let's Encrypt** cấp hợp lệ cho `https://hoangphuccde.duckdns.org:8443/` (hiệu lực tới `23/02/2027`).
  * Bật tác vụ `HoangPhuc_DuckDNS_Updater` tự đồng bộ IP WAN mỗi 5 phút qua `update_duckdns.ps1`.
  * Trên FortiGate-80F: mở Service `TCP_8443` $\rightarrow$ VIP WAN `8443` trỏ `192.168.20.20:8443` (**NAT: Disable** để ghi đúng IP CĐT vào Audit Log) + Policy (`IPS: default`, SSL `no-inspection`) + Split DNS nội bộ `hoangphuccde.duckdns.org` $\rightarrow$ `192.168.20.20`. Tuyệt đối không NAT `8088` hay `8089` ra WAN.

### 2. Sửa các lỗi thực tế phát sinh khi chạy Live & tối ưu Mobile/Thương hiệu:
* **Sửa lỗi `pythonw.exe` thoát ngầm:** Do chạy headless không có console (`sys.stdout`/`sys.stderr` là `None`), đã bổ sung tự điều hướng log về `logs/service.log` ở đầu `server.py`, và loại trừ stub `WindowsApps\python.exe` trong `.bat`.
* **Sửa Copy link & lỗi mở nhầm dự án:** Thay `prompt()`/`navigator.clipboard` bằng hàm `saoChepLienKetAnToan()` + hộp thoại 1-click Copy (hoạt động ổn định qua HTTP LAN `http://192.168.20.20:8089/`); khắc phục xung đột `projectParam` trên URL với token cũ trong `localStorage` để bấm đúng link dự án nào mở chính xác dự án đó.
* **Sửa lỗi hiển thị trên iPhone Safari (`web/index.html`):** Thêm `block md:table` cho thẻ `<table>` (chống Safari bóp hẹp cột tên tệp theo từng chữ cái); đưa tên tệp trải dài hết chiều ngang dòng đầu, tách `Dung lượng:` và `Cập nhật:` mỗi thông tin một dòng riêng, nút `Xem`/`Tải về` trải gọn cuối thẻ.
* **Logo & Giao diện đăng nhập:** Lưu logo gốc `1024×576` (`16:9`) tại `web/vendor/hp-logo.jpg`, hiển thị bằng `aspect-[16/9] object-contain shrink-0` giữ nguyên tỷ lệ trên mọi thiết bị + Favicon trình duyệt; bỏ dòng `"Dữ liệu đọc trực tiếp từ máy chủ CDE Hoàng Phúc"` ở chân thẻ đăng nhập.

### 3. Kiểm toán & Vá bảo mật (`server.py`, `Caddyfile`, `Tach-Va-Khoa-Bao-Mat-Service.bat`):
* **Kiểm tra NTFS `H:\`:** `100%` dự án, `02_Shared` và `03_Published` (`156/156` mục quét) đang tắt kế thừa NTFS (`Sealed D:P`) và đều đã có sẵn `NT AUTHORITY\SYSTEM:(OI)(CI)(F)` $\rightarrow$ không phải phân quyền lại 50+ dự án cho hệ thống đang chạy.
* **Vá bảo mật ứng dụng & Reverse Proxy:**
  * Dùng CSPRNG (`secrets.randbelow` + `secrets.compare_digest` + `_OTP_LOCK`) sinh và so khớp OTP; thêm giới hạn tốc độ theo IP nguồn (`20` lượt / `5` phút $\rightarrow$ `429`).
  * `lay_ip_thuc()` chỉ tin header proxy khi kết nối TCP xuất phát từ loopback và ưu tiên `X-Real-IP`; `Caddyfile` xóa `CF-Connecting-IP`/`True-Client-IP` giả từ Internet.
  * Ép `Content-Disposition: attachment` + `application/octet-stream` cho nhóm `ACTIVE_WEB_EXTS` (`.svg`, `.html`, `.htm`, `.xml`, `.js`...) chống Stored XSS; bổ sung `SecurityHeadersMiddleware` (`nosniff`, `SAMEORIGIN`, `no-referrer`) và HSTS trên Caddy.
  * Thu hẹp CORS (`allow_origin_regex` + domain cấu hình) thay cho `*`; giới hạn mỗi `zip_ticket` tối đa `2` lượt và tối đa `4` luồng Streaming ZIP đồng thời (`503` nếu vượt).
  * Tạo sẵn `trien_khai_server01\Tach-Va-Khoa-Bao-Mat-Service.bat` để chạy tách mã nguồn/khóa bí mật sang `C:\Services\HP-CDE-Portal\` (NTFS chỉ `SYSTEM` + `Administrators`), xoay mới `jwt_secret.key` và khóa ACL trên ổ share `H:\`.
* **Kết quả kiểm thử tự động (`test_portal.py`):** **15/15 bài kiểm thử ĐẠT 100%** (bao gồm Test `15` kiểm tra riêng toàn bộ các bản vá bảo mật mới).
* **Kế hoạch chuyển đổi sang Tên miền Công ty + Cổng chuẩn `443` (Cloudflare Tunnel / FortiGate `443` + Cloudflare Pages Landing Page):** Đã chốt kiến trúc trên tài khoản Cloudflare hiện hữu (đang chạy `hp-zalo-webhook`) và lưu toàn bộ hướng dẫn kỹ thuật tại `HP CDE Portal\trien_khai_server01\KE_HOACH_TEN_MIEN_CONG_443.md` để tiếp tục triển khai ngay sau khi mua tên miền.

---

## 🚀 GIAI ĐOẠN 13: KHẮC PHỤC `HP DRIVEOPENER`, CẬP NHẬT `IT TOOLKIT` & CHUYỂN ĐỔI CỔNG CĐT SANG `cde.huynhai.ggff.net` QUA CLOUDFLARE TUNNEL (28/11/2026)

### 1. Xử lý sự cố `HP DriveOpener` (`http://navigator.hoangphuc.bd/drive/`) & Mở Firewall VM `192.168.20.30`:
* **Nguyên nhân sự cố Online/Offline liên tục:**
  * Máy `IT-HP01-PC` (`192.168.10.37`) bị dính Persistent Route sai (`192.168.10.0/24 -> 192.168.10.1` và `192.168.1.99`) khiến lưu lượng cùng VLAN 10 bị đẩy vòng qua FortiGate và `TimedOut`.
  * Tác vụ `HP-DriveOpener-AutoSync` trên `IT-HP01-PC` chạy song song với máy VM, liên tục ghi đè `drives_data.json` qua lại giữa trạng thái Offline và Online.
* **Khắc phục thực tế trên `IT-HP01-PC`:** Xóa route `192.168.10.0` sai, `ipconfig /release && ipconfig /renew` khôi phục route `On-link`, và xóa Task `HP-DriveOpener-AutoSync` để chỉ duy nhất máy VM quét. Kiểm tra lại Ping & Port `445` sang các máy trạm `.31`, `.25`, `.45`, `.36` đều `Success / True`.
* **Cập nhật mã nguồn & đóng gói lại `HoangPhucITToolkit_1Click.exe`:**
  * `VpnRoutingView.xaml` & `VpnRoutingViewModel.cs`: Bỏ route `.10` khỏi nút cấu hình nhanh (đổi thành **`Thêm nhanh Route LAN (.20)`**, mặc định `192.168.20.0`).
  * `SmbShareUnlockService.cs`, `SmbShareUnlockViewModel.cs`, `SmbShareUnlockWindow.xaml`: Bổ sung nút **`Mở Firewall cho VM (.20.30)`** và tự động tạo rule `Allow-VM-192.168.20.30-SMB` (mở TCP `445, 135` cho `192.168.20.30, 192.168.20.0/24` trên profile `domain,private`) ở cả 4 luồng (Cục bộ, Từ xa, Script `.bat`, PowerShell 1-dòng).

### 2. Triển khai tên miền mới `cde.huynhai.ggff.net` qua Cloudflare Tunnel (Cắt bỏ DuckDNS):
* **Đăng ký & kích hoạt DNS:** Đăng ký tên miền `huynhai.ggff.net` trên `customer.l53.net` (đơn `#149994`, hạn đến `28/11/2028`), chuyển Nameservers sang Cloudflare (`lennox.ns.cloudflare.com`, `rayne.ns.cloudflare.com`) và kích hoạt **Active** thành công.
* **Thiết lập Cloudflare Tunnel:** Tạo Tunnel `cde.huynhai.ggff.net` (ID `d2b34a3d-f3ed-4af0-a750-f2a614486ed6`), cài đặt `cloudflared` chạy Windows Service trên `IT-HP01-PC` (`Running / Automatic`, trạng thái `Healthy`).
* **Cấu hình Route trỏ thẳng nội bộ `server-01`:**
  * Public Hostname: `cde.huynhai.ggff.net` $\rightarrow$ Service URL: `https://192.168.20.20:8443` (không đi vòng qua DuckDNS).
  * Cấu hình TLS/HTTP: Bật `Disable TLS certificate verification`, đặt `Origin Server Name` và `HTTP Host Header` là `hoangphuccde.duckdns.org` để tương thích Caddy hiện hữu trên `server-01`.
* **Kiểm thử nghiệm thu:** Đã xóa `hoangphuccde.duckdns.org` khỏi DuckDNS. Kiểm thử trực tiếp `https://cde.huynhai.ggff.net` qua Cloudflare trả về **`HTTP/1.1 200 OK`** (`via: 1.1 Caddy`), hiển thị đầy đủ giao diện *Cổng Thông Tin Dự Án CDE - Hoàng Phúc*.
* **Việc cần làm tiếp theo:**
  1. Cập nhật `Link gốc Cổng CĐT` trên Bảng Quản trị (`192.168.20.20:8089`) thành `https://cde.huynhai.ggff.net` và bấm `Lưu URL`.
  2. Chạy `Clear-DnsServerCache -Force` trên `server-01` (`192.168.20.20`) để máy nội bộ hết cache `NXDOMAIN` cũ.
  3. Chuyển `cloudflared` sang máy VM (`192.168.20.30`) hoặc `server-01` để chạy 24/7 và tắt rule `Allow_WAN_to_CDE_8443 (31)` trên FortiGate.

---

## 🔧 GIAI ĐOẠN 14: CHIA MẠNG AP/SWITCH, ĐO BĂNG THÔNG LAN, ĐIỀU PHỐI NHIỀU MÁY QUA SSH & SIẾT GPO AI AGENT (02/12/2026)

### 1. Chuyển đổi TP-Link Archer C64 sang `Access Point Mode` & Cập nhật đo băng thông LAN:
* **Khắc phục tách mạng Router Mode:** Chuyển TP-Link Archer C64 từ Router Mode (`192.168.0.x`) sang **`Access Point Mode`**, giúp `IT-HP01-PC` (`192.168.10.37`) và `ARC-HP08-PC` (`192.168.10.26`) nhận lại đúng IP `192.168.10.x` từ FortiGate với tốc độ `1 Gbps` (thông suốt Domain & SMB `445`).
* **Chuẩn hóa phần cứng & Sổ tay IT:** Chốt phương án dùng Switch Gigabit `TP-Link LS1005G` (hoặc điều kiện lên 10GbE: Card 10G + cáp Cat6/6A + NVMe); cập nhật [IT-SO-TAY_Mo-445-User-Va-Tuong-Lua-VM.md](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/IT-SO-TAY_Mo-445-User-Va-Tuong-Lua-VM.md) bỏ lệnh `route -p add 192.168.10.0` gây lỗi mất kết nối cùng VLAN 10.
* **Nâng cấp `HoangPhucITToolkit`:** Thêm tính năng **Đo băng thông mạng nội bộ (LAN Bandwidth & Link Speed)** vào tab **Mạng / IP** (`NetworkService.cs`, `NetworkInfoViewModel.cs`, `NetworkInfoView.xaml`), hỗ trợ kiểm tra `LinkSpeed`, Ping Latency, cổng `445` và đo tốc độ Ghi/Đọc qua SMB (biên dịch thành công tại `PublishOutput\HoangPhucITToolkit.exe`).

### 2. Bộ cài 1-Click điều phối nhiều máy Agent qua SSH (`Claude_MultiMachine_Setup/`):
* Xây dựng bộ công cụ 1-Click tiếng Việt có dấu chuẩn **UTF-8 with BOM**: `1_Cai_Dat_May_Phu_SSH_1Click.bat`, `Setup-Worker-SSH.ps1`, `2_Cai_Dat_May_Chinh_1Click.bat`, `Setup-Coordinator.ps1`, `README_HUONG_DAN.md`.
* Hỗ trợ tự đặt tên alias tùy ý (`bim1`, `bim2`, `str1`, `arc1`...), tự động lưu vào `~/.ssh/config` và `~/.claude/CLAUDE.md`.
* **Kiểm thử thực tế:** Đã kết nối SSH không mật khẩu thành công từ `IT-HP01-PC` (Antigravity/Gemini) sang `bim1` (`ARC-HP08-PC` – `192.168.10.26`, user `hoangphuc\bm-hp`), cài `claude.exe` v2.1.334 và truy xuất báo cáo công việc trực tiếp từ máy `bim1`.

### 3. Siết chặt GPO AI Agent Policy — Chỉ cho phép vùng `01_WIP` (`GPO_AI_Agent_Policy/`):
* Cập nhật [managed-settings.json](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/GPO_AI_Agent_Policy/managed-settings.json) & [hoangphuc-policy.md](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/GPO_AI_Agent_Policy/hoangphuc-policy.md): **Mặc định chặn tất cả, chỉ mở duy nhất `\01_WIP\`** của các dự án xây dựng; chặn `Read`, `Glob`, `Grep`, `Edit`, `Write`, `Bash` trên `00_Project_Admin`, `02_Shared`, `03_Published`, `04_Archive` và các thư mục ngoài xây dựng trên `H:\` (`TC-BIM*`, `TEMPLATE*`, `_*`, `00.*`). Thông báo từ chối theo quy định bảo mật bắt buộc của Công ty Hoàng Phúc.
* Cập nhật [Deploy-AIPolicy-Machine.ps1](file:///c:/Users/HP/Desktop/TEST%20antigravity/01_Projects/HoangPhucITToolkit/GPO_AI_Agent_Policy/Deploy-AIPolicy-Machine.ps1): Bổ sung `$WhitelistComputers` cho máy IT/BM/Agent công ty (`IT-HP01-PC`, `BM-HP`, `ARC-HP08-PC` — không đưa DC vào danh sách) để dọn sạch policy file lẫn HKLM khi thuộc Whitelist, đồng thời giữ khóa NTFS `.vscode\extensions` và chỉ cho phép `anthropic.claude-code` + `ms-*` trên máy nhân sự phổ thông.

---

## 📌 BÀI HỌC KINH NGHIỆM KỸ THUẬT (ĐỂ KHÔNG MẮC LỖI VỀ SAU)

1. **Hiển thị tiếng Việt có dấu chuẩn trong PowerShell 5.1 & `.bat`:**
   * **Bắt buộc UTF-8 with BOM (`EF BB BF`)** cho file `.ps1` nếu chạy trực tiếp bằng `powershell -File`, vì PowerShell 5.1 đọc UTF-8 không BOM theo bảng mã Windows-1252 làm vỡ dấu ngoặc kép gây `ParserError` (`ÄÃ£...`). Do IDE có thể tự lưu lại làm mất BOM khi mở xem, giải pháp bền vững nhất trong `.bat` là đọc file qua `[IO.File]::ReadAllText($env:PS_FILE, [Text.Encoding]::UTF8)` rồi `Invoke-Expression`.
   * **Không dùng font `Lucida Console`:** Font `Lucida Console` mặc định của Console không có dấu tiếng Việt mở rộng (`đ, ă, â, ơ, ư, ệ, ữ, ạ...`) nên chữ bị biến thành dấu `?`. Bắt buộc đổi sang font **`Consolas`** (trong `HKCU:\Console\...` và qua Win32 API `SetCurrentConsoleFontEx`) kết hợp `chcp 65001`.
2. **Tránh lỗi cú pháp PowerShell & `.bat` nâng quyền Admin:**
   * Trong chuỗi `"..."` của PowerShell, tuyệt đối không viết `${var1}@${var2}` vì `@$` bị hiểu là toán tử $\rightarrow$ dùng định dạng `"{0}@{1}" -f $var1, $var2`.
   * Trong `.bat` tự nâng quyền (`-Verb RunAs`), không nhúng `%~dp0` vào `\"...\"` của `cmd` (vì dấu `\` cuối `%~dp0` thoát mất dấu `"`) $\rightarrow$ truyền qua biến môi trường `$env:PS_FILE`.
   * Không chạy trực tiếp `.bat` nâng quyền từ ổ đĩa mạng mapped (`X:\`, `H:\`) vì phiên Admin không thấy ổ đĩa mạng của user thường $\rightarrow$ luôn copy về ổ cục bộ (`C:\` hoặc Desktop).
3. **Định tuyến LAN, SMB & `HP DriveOpener`:**
   * Không add Static Route cho **chính subnet đang đứng** (`192.168.10.0/24` qua `192.168.10.1` khi máy ở VLAN 10) vì làm mất route `On-link` và đứt kết nối cùng VLAN.
   * Chỉ chạy `HP-DriveScanner.exe` trên **1 máy duy nhất** để tránh 2 máy ghi đè `drives_data.json` gây chớp Online/Offline.
   * Phần mềm chạy quyền Administrator không thấy phiên SMB mở ở Explorer user thường khi chưa bật `EnableLinkedConnections` $\rightarrow$ cần `net use` trong phiên Admin.
4. **Chia cổng mạng LAN & Quy chuẩn GPO AI Agent:**
   * Router Wi-Fi gắn vào LAN công ty phải bật **`Access Point Mode`** (hoặc dùng Switch thuần `LS1005G`) để giữ nguyên lớp IP `192.168.10.x`, Domain và SMB `445`.
   * Trong `managed-settings.json` của Claude Code trên Windows, đường dẫn tuyệt đối phải viết chuẩn **`//h/...`**, **`//c/...`** (không viết `H:/...`, `C:/...`).
   * Không đưa Domain Controller (`HP-SERVER-01`) vào Whitelist AI Agent; máy nhân sự phổ thông chỉ mở `anthropic.claude-code` (không mở `google.*` đại trà để tránh dùng Antigravity cá nhân lách `managed-settings.json`).





