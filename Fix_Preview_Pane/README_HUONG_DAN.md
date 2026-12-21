# BỘ CÔNG CỤ TỰ ĐỘNG FIX LỖI PREVIEW PANE TOÀN HỆ THỐNG
**Phát triển cho:** CÔNG TY TNHH MỘT THÀNH VIÊN HOÀNG PHÚC  
**Vị trí lưu trữ:** `c:\Users\HP\Desktop\TEST antigravity\HoangPhucITToolkit\Fix_Preview_Pane\`  

---

## 1. NGUYÊN NHÂN GỐC RỄ CỦA LỖI
- Khi tải tài liệu (Word, Excel, PDF) từ Zalo, Trình duyệt Web, Mua Sắm Công về máy tính, hệ điều hành Windows NTFS tự động gán cờ bảo mật **`Zone.Identifier` (ZoneId = 3 - Internet / Mark of the Web)**.
- Trình xem trước của Microsoft Office (**Word/Excel Preview Handler**) kích hoạt chế độ **Protected View**, chặn không cho xem nội dung trực tiếp trên Preview Pane và hiện cảnh báo:
  > *"The file you are attempting to preview could harm your computer. If you trust the file and the source you received it from, open it to view its contents."*

---

## 2. GIẢI PHÁP 2 TẦNG BẢO VỆ

### Tầng 1: Tích hợp Menu chuột phải 1-Click (Đã cài đặt sẵn)
- Nhấp chuột phải vào **bất kỳ Thư mục nào, Ổ đĩa nào, nền trắng thư mục hoặc từng Tệp tin**.
- Bấm chọn: 👉 **`Mở khóa xem trước (Unblock Preview)`** (có biểu tượng khiên bảo mật).
- Hệ thống tự động gỡ sạch cờ chặn cho toàn bộ file con bên trong trong 1 giây và hiện thông báo xác nhận thành công.

### Tầng 2: Vô hiệu hóa vĩnh viễn việc đóng cờ bảo mật cho file tải mới
- Chính sách **Attachment Manager Policy** (`SaveZoneInformation = 1`): Ngăn Windows tự động đánh dấu cờ `Zone.Identifier` lên các file tải về từ Internet/Zalo trong tương lai.

---

## 3. DANH MỤC CÁC CÔNG CỤ TRONG THƯ MỤC

| Tên File | Công Năng |
| :--- | :--- |
| **`Cai_Dat_Fix_Preview_Pane.bat`** | Kịch bản 1-Click tự động cài đặt Menu chuột phải + gỡ cờ cho toàn bộ Downloads/Desktop. |
| **`Unblock-Nhanh-Downloads-Desktop.bat`** | Phím tắt 1-Click quét và mở khóa tức thì toàn bộ thư mục Downloads và Desktop. |
| **`Unblock-Helper.ps1`** | Script PowerShell điều phối xử lý ngầm, hỗ trợ đường dẫn có dấu tiếng Việt, khoảng trắng và ký tự đặc biệt. |
| **`Go_Bo_Fix_Preview_Pane.bat`** | Kịch bản 1-Click gỡ bỏ Menu chuột phải khi không muốn dùng nữa. |
| **`UnblockPreview.reg`** | File Registry cấu hình Context Menu và Policy. |
| **`RemoveUnblockPreview.reg`** | File Registry khôi phục mặc định. |

---

## 4. HƯỚNG DẪN SỬ DỤNG
1. **Mở khóa 1 thư mục bất kỳ:** Chuột phải vào Thư mục $\rightarrow$ Chọn **Mở khóa xem trước (Unblock Preview)**.
2. **Mở khóa 1 file bất kỳ:** Chuột phải vào File $\rightarrow$ Chọn **Mở khóa xem trước (Unblock Preview)**.
3. **Mở khóa khi đang đứng trong thư mục:** Chuột phải vào khoảng trống nền trắng $\rightarrow$ Chọn **Mở khóa xem trước (Unblock Preview)**.
