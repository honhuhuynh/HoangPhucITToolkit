# Bộ nhớ cấu hình FortiGate-80F — Công ty TNHH MTV Hoàng Phúc

> Nguồn: Backup `HP-Firewall-01_7-6_3704_202612031331.conf` (FortiOS 7.6.7 build 3704, cập nhật ngày 2026-12-03, đã loại bỏ toàn bộ thông tin nhạy cảm/mật khẩu).
> Chi tiết đầy đủ (gồm bảng 28 IP DHCP Reserved và toàn bộ 26 Firewall Policy): xem `FORTIGATE_HOANGPHUC_MEMORY.md`.
> **QUY TẮC BẮT BUỘC:**
> 1. Trước bất kỳ thao tác thay đổi cấu hình nào (trên FortiGate, Server, Registry, Policy...), luôn phải nhắc và tạo 1 bản backup trước khi thực hiện.
> 2. Mọi nhận định/kết luận kỹ thuật đều phải có căn cứ rõ ràng từ log, cấu hình thực tế hoặc test kiểm chứng trực tiếp; tuyệt đối không suy đoán khi chưa kiểm tra kỹ.

## 1. Interfaces & VLANs
- `wan1` (`VNTT`): Dynamic gateway ra Internet.
- `to Switch` (Trunk xuống Switch Access):
  - `user` (VLAN 10): `192.168.10.1/24` — DHCP cấp Gateway `192.168.10.1`, DNS1 `192.168.20.20`, DNS2 `8.8.8.8`.
  - `server` (VLAN 20): `192.168.20.1/24` (chứa `HP-SERVER-01` `192.168.20.20` và VM `HP-REVIT-01` `192.168.20.30`).
  - `VLAN WIFI TANG3` (VLAN 30): `172.16.30.1/24` — DHCP cấp DNS `8.8.8.8` / `8.8.4.4`.
- `internal`: `192.168.1.99/24` (DHCP `192.168.1.99`), kết nối mạng máy in / thiết bị cũ.

## 2. Static Routes
- `0.0.0.0/0` -> `wan1` (dynamic gateway).
- `192.168.110.0/24` -> `192.168.1.100` qua `internal`.

## 3. Lưu lượng nội bộ & VPN
- **VLAN 10 ↔ VLAN 20:** Mở thông toàn bộ 2 chiều (`Policy 4` `user -> server: ALL`, `Policy 5` `server -> user: ALL`). Không cần mở thêm rule trên FortiGate cho SMB/HTTP nội bộ giữa VLAN 10 và VLAN 20.
- **VLAN 10 → `internal` (máy in):** `Policy 11` (`user to print tang 1`), `Policy 15` (`user to print tang 3`).
- **VPN:**
  - SSL VPN (`ssl.root`) → `user` (`Policy 9`) & `server` (`Policy 8`).
  - IPsec VPN (`ipsec-vpn`) → `user` (`Policy 10`) & `server` (`Policy 18`).

## 4. Port Forwarding (VIP) & Internet Policies đáng chú ý
- **CDE cũ (`VIP_CDE_DuckDNS_8443` & `Policy 31` `Allow_WAN_to_CDE_8443`):** Đã xóa sạch ngày `2026-12-03` (CDE Portal dùng hoàn toàn qua Cloudflare Tunnel `https://cde.huynhai.ggff.net`). Không còn VIP nào mở từ WAN vào nội bộ.
- Chặn phần mềm/web ra Internet từ VLAN 10:
  - `Policy 24` (`Block-AutoDesk`: chặn `AutoDesk-Domain` & `Sketchup Domain`, ngoại lệ `Policy 22` `Allow autodesk`).
  - `Policy 27` (`Block-Etabs`: chặn `Etabs-Domain`).
  - `Policy 17` (`Allow Glodon` cho nhóm `GLUDON PC Using`).
  - `Policy 19` (`block Internet` cho nhóm `block Internet`).
  - `Policy 25` (`Block-Personal-Gmail-website`): dùng `action: accept` kết hợp UTM (`deep-inspection-HP` + `Block MXH và GG WSpace`) để chặn Gmail/Drive cá nhân cho máy trạm VLAN 10 (không áp dụng cho nhóm `Policy 12` và thực tế `VLAN WIFI TANG3` bị `Policy 14` ở trên bắt trước).
