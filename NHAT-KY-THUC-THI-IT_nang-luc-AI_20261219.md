# NHẬT KÝ THỰC THI IT — NĂNG LỰC AI — 19/12/2026

*Phiên Trợ lý IT (máy IT-HP01). Kênh thư IT ↔ BM-Local tại `H:\00. FILE TAM\_KENH-IT-BM-LOCAL\`.*
*Quy tắc: nêu thẳng mã máy/mã nội bộ; KHÔNG ghi tài khoản/mật khẩu/địa chỉ máy/IP vào thư; chỉ gửi nội dung đã được anh duyệt.*

---

## 1. VIỆC LỚN TRONG NGÀY — Nâng cấp FortiGate 7.6.7 → 7.6.8

**Kết quả: HOÀN TẤT, sạch, không mất cấu hình.**

| Mục | Kết quả |
| :--- | :--- |
| Bắt đầu | **11:41:57** |
| Khởi động lại | ~11:59 |
| Hoàn tất / Online | ~12:03 |
| Gián đoạn mạng thực tế | **~3–4 phút** (ngoài giờ, sau 11:30 nhân sự đã nghỉ) |
| Phiên bản | 7.6.7 (build 3704) → **7.6.8 (build 3744, Mature)** — vá 3 CVE FG-IR-26-267/268/273 |
| Backup | Sao lưu config trước + sau; phân vùng dự phòng giữ 7.6.7 (đường rollback) |

**Diễn tiến thao tác (anh thực hiện tay trên GUI, AI ghi giờ + canh điểm dừng):**
- Tiền-kiểm chỉ-đọc trước khi bấm (VPN Monitor trống, nhân sự đã nghỉ).
- Chặn 2 lối sai: (a) wizard mặc định **Full Fabric** → đổi về **FortiGate only**; (b) FortiGuard chào **7.6.9/8.0.x** → giữ đúng **7.6.8** (BM đã duyệt) bằng cách bung nhánh 7.6 trong tab All Upgrades.
- Chọn Immediate → Review → Upgrade. Tải + cài + reboot tự động.

**Kiểm chứng sau nâng (4 mục BM-037 xin):**
1. Thời gian/gián đoạn — như bảng trên.
2. Phiên bản — backup mới xác nhận `config-version=FGT80F-7.6.8-build3744`.
3. Nhật ký — Forward Traffic có log mới sau 12:03; file syslog trên máy log nội bộ nhận liên tục 12:08:36→12:08:51; cấu hình gửi log còn nguyên.
4. VPN tắt — policy + tài khoản + portal SSL-VPN đều disable; toàn bộ firewall policy còn đủ.

**Tài liệu:** [HD_Nang-Cap-FortiGate_7.6.7-len-7.6.8_va_Phuc-Hoi-Su-Co.md](../AgentBIM_CDE/01_So_Tay_Lenh_IT_BIM/HD_Nang-Cap-FortiGate_7.6.7-len-7.6.8_va_Phuc-Hoi-Su-Co.md) (nguyên tắc an toàn, tiền-kiểm, các bước GUI, 3 mức phục hồi).

---

## 2. Thư đã gửi trong ngày (kênh IT → BM-Local)

| STT sổ | File | Trả lời | Nội dung gọn |
| :---: | :--- | :--- | :--- |
| 064 | IT-028 (11:12) | BM-035 | Đính chính: **rút** đề nghị gỡ thông tin đăng nhập quản trị trên BM-HP-01 (BM đã đồng ý thêm BM-HP-01 vào danh sách máy được phép → không cần gỡ). |
| 065 | IT-029 (11:13) | — | Đề nghị **ngưng việc từ 11:30** để IT nâng cấp FortiGate (sớm hơn mốc 12:20 do nhân sự đã nghỉ). |
| 066 | IT-030 (11:15) | BM-036 | Phiên RDP vào máy VM 18/12: phiên Trợ lý AI = kiểm phân quyền + tool Zalo pháp lý; lượt `chi-BM` 10:16 = IT xem tay; lượt `HOANGPHUC-PERMISSION` = IT soạn phân quyền Agent AI cho `09_Scripts` (BIM-Library); 2 sổ thử = AA-HP01/AA-HP03, chỉ mở kiểm. |
| 068 | IT-031 (12:08) | BM-021, BM-037 | **Báo kết quả nâng cấp FortiGate** (4 mục). **Khép BM-021 + BM-037.** |

*(STT 067 = BM-037 do Local ghi: đồng ý nâng từ 11:30, bỏ yêu cầu kiểm/gỡ W6.)*

---

## 3. Trạng thái cuối phiên

- **Hộp thư Local: sạch câu hỏi.** Không còn thư nào chờ IT trả lời.
- **BM-021, BM-037: đã khép** (nâng firmware xong + báo kết quả).
- **Việc còn mở (ngoài phạm vi phiên hôm nay):** đổi mật khẩu admin miền — BM-026/027/029 — **chờ BIM Manager trao đổi trực tiếp** (vì ảnh hưởng nhiều task/tool đang chạy bằng domain admin; môi trường HP chỉ dùng domain admin, admin cục bộ máy trạm đã tắt).

---

## 4. Ghi chú vận hành

- FortiGate hiện **7.6.8**; FortiGuard có thể chào tiếp **7.6.9** — **không nâng tiếp** khi chưa có yêu cầu/duyệt.
- Nếu sau giờ có máy báo mạng chập chờn: kiểm Forward Traffic + trạng thái interface; theo kiểm chứng hôm nay mọi thứ chạy ổn định.
- Quy tắc an toàn hệ thống (test trước, cấm reset/shutdown/tắt dịch vụ đang chạy; backup + tiền-kiểm + reversible + rollback) đã áp dụng đúng cho lần nâng này.

---

*Nhật ký kết thúc phiên, lập 12:09 ngày 19/12/2026. Việc lớn (nâng FortiGate) hoàn tất và đã báo BM; hộp thư sạch; còn 1 nhóm việc chờ BIM Manager (đổi MK admin).*
