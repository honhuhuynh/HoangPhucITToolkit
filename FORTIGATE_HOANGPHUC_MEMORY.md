# Tài Liệu Cấu Hình FortiGate-80F — Hoàng Phúc (`HP-Firewall-01`)

- **Thiết bị:** `FortiGate-80F` (`HP-Firewall-01`)
- **Firmware:** `FortiOS 7.6.7 build 3704` (`opmode=0`, `vdom=0`)
- **Nguồn trích xuất:** `HP-Firewall-01_7-6_3704_202612031331.conf` (Backup ngày `2026-12-03`)
- **Bảo mật:** Tài liệu này chỉ lưu cấu trúc mạng, định tuyến, DHCP và danh sách policy — không lưu mật khẩu, PSK hay private key.

---

## 1. Interfaces & VLANs

| Interface | Alias | VLAN ID | Parent | IP / Netmask | Ghi chú |
| :--- | :--- | :---: | :--- | :--- | :--- |
| `wan1` | `VNTT` | - | - | Dynamic (WAN) | Đường truyền Internet chính |
| `to Switch` | `Connect to Switch Access` | - | - | - | Trunk xuống Switch Access |
| `user` | `vlan for user` | `10` | `to Switch` | `192.168.10.1 / 255.255.255.0` | Dải máy trạm nhân viên |
| `server` | `vlan for server` | `20` | `to Switch` | `192.168.20.1 / 255.255.255.0` | Dải Server (`20.20`) & VM (`20.30`) |
| `VLAN WIFI TANG3` | - | `30` | `to Switch` | `172.16.30.1 / 255.255.255.0` | Wi-Fi Tầng 3 |
| `internal` | - | - | - | `192.168.1.99 / 255.255.255.0` | Kết nối mạng thiết bị cũ / máy in |
| `ssl.root` | `SSL VPN interface` | - | - | - | Giao diện SSL VPN |
| `ipsec-vpn` | - | - | `wan1` | - | Giao diện IPsec VPN |

---

## 2. Static Routes (`config router static`)

| ID | Destination | Gateway | Device | Ghi chú |
| :---: | :--- | :--- | :--- | :--- |
| `4` | `0.0.0.0/0` | Dynamic gateway | `wan1` | Default route ra Internet |
| `2` | `192.168.110.0 / 255.255.255.0` | `192.168.1.100` | `internal` | Định tuyến lớp mạng phụ `192.168.110.x` |

---

## 3. DHCP Server & Reserved IP

### Thông số DHCP
| ID | Interface | Default Gateway | Netmask | DNS Server 1 | DNS Server 2 |
| :---: | :--- | :--- | :--- | :--- | :--- |
| `3` | `user` (VLAN 10) | `192.168.10.1` | `255.255.255.0` | `192.168.20.20` | `8.8.8.8` |
| `5` | `internal` | `192.168.1.99` | `255.255.255.0` | `default` | - |
| `4` | `VLAN WIFI TANG3` (VLAN 30) | `172.16.30.1` | `255.255.255.0` | `8.8.8.8` | `8.8.4.4` |

### Danh sách IP Tĩnh (DHCP Reserved trên VLAN 10 `user`)
| IP | MAC Address | IP | MAC Address |
| :--- | :--- | :--- | :--- |
| `192.168.10.20` | `d8:43:ae:c7:d3:d0` | `192.168.10.35` | `b4:2e:99:d8:24:e2` |
| `192.168.10.21` | `34:5a:60:4f:70:e2` | `192.168.10.36` | `d8:43:ae:a1:cf:fd` |
| `192.168.10.22` | `30:56:0f:59:fd:a2` | `192.168.10.37` | `10:7b:44:46:d1:0d` |
| `192.168.10.23` | `18:c0:4d:79:af:e4` | `192.168.10.38` | `b4:2e:99:bc:2c:54` |
| `192.168.10.24` | `1c:1b:0d:5d:a5:90` | `192.168.10.39` | `b4:2e:99:65:a0:1b` |
| `192.168.10.25` | `74:56:3c:3f:68:cd` | `192.168.10.40` | `0c:c4:7a:b5:71:99` |
| `192.168.10.26` | `b4:2e:99:d8:1a:32` | `192.168.10.41` | `e0:d5:5e:9d:c3:c7` |
| `192.168.10.27` | `e0:d5:5e:9d:c2:f0` | `192.168.10.42` | `d8:43:ae:a1:d1:16` |
| `192.168.10.28` | `38:d5:47:02:39:15` | `192.168.10.43` | `1c:1b:0d:5d:a6:54` |
| `192.168.10.29` | `b4:2e:99:4b:f7:2d` | `192.168.10.44` | `00:e0:23:0e:51:6e` |
| `192.168.10.31` | `30:9c:23:1e:65:e9` | `192.168.10.45` | `d8:43:ae:29:f7:9c` |
| `192.168.10.32` | `f0:2f:74:8b:f2:61` | `192.168.10.47` | `d8:43:ae:a1:cb:ce` |
| `192.168.10.33` | `0c:c4:7a:b5:71:98` | `192.168.10.48` | `38:d5:47:02:38:44` |
| `192.168.10.34` | `b4:2e:99:4b:f7:08` | `192.168.10.49` | `34:97:f6:00:de:2c` |

---

## 4. Virtual IP (VIP)

- Không có Virtual IP nào đang kích hoạt (đã xóa `VIP_CDE_DuckDNS_8443` ngày `2026-12-03`).

---

## 5. Firewall Policies (Theo thứ tự ưu tiên từ trên xuống)

| ID | Tên Policy | Src Intf | Dst Intf | Src Addr | Dst Addr | Service | Action | Status |
| :---: | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `12` | `admin to Internet` | `user` | `wan1` | Admin/Leader MACs | `all` | `ALL` | `accept` | `enable` |
| `14` | `WIFI-TANG3-VNTT` | `VLAN WIFI TANG3` | `wan1` | `VLAN WIFI TANG3 address` | `all` | `ALL` | `accept` | `enable` |
| `29` | `tets wifi` | `internal` | `wan1` | `mac wifi huynh` | `all` | `ALL` | `accept` | `disable` |
| `20` | `allow access server` | `user` | `server` | `block Internet` | `server address` | `ALL` | `accept` | `enable` |
| `23` | `Block-Csi` | `user` | `wan1` | `MacIP_Sang` | `all` | `DNS` | `deny` | `disable` |
| `17` | `Allow Glodon` | `user` | `wan1` | `GLUDON PC Using` | `Gludon Domain` | `ALL` | `accept` | `enable` |
| `22` | `Allow autodesk` | `user` | `wan1` | `MacIP_Sang`, `MacIP_Huynh`, `REVIT-BAN-QUYEN` | `AutoDesk-Domain` | `ALL` | `accept` | `enable` |
| `24` | `Block-AutoDesk` | `user` | `wan1` | `all` | `AutoDesk-Domain`, `Sketchup Domain` | `ALL` | `deny` | `enable` |
| `30` | `Allow Gmail` | `user`, `VLAN WIFI TANG3` | `wan1` | `MEP-HP01-PC` | Gmail/Drive/Accounts | `ALL` | `accept` | `disable` |
| `25` | `Block-Personal-Gmail-website` | `user`, `VLAN WIFI TANG3` | `wan1` | `all` | Gmail/Drive/Accounts | `ALL` | `accept` | `enable` |
| `26` | `Block Zalo` | `user` | `wan1` | `all` | `zalo`, `zalo1` | `ALL` | `deny` | `disable` |
| `27` | `Block-Etabs` | `user` | `wan1` | `all` | `Etabs-Domain` | `ALL` | `deny` | `enable` |
| `28` | `test VNeID` | `user` | `wan1` | `192.168.10.22` | `all` | `ALL` | `accept` | `disable` |
| `1` | `block website` | `user` | `wan1` | `all` | `all` | `ALL` | `accept` | `enable` |
| `19` | `block Internet` | `user` | `wan1` | `block Internet` | `all` | `ALL` | `deny` | `enable` |
| `2` | `interface vlan 20` | `server` | `wan1` | `all` | `all` | `ALL` | `accept` | `enable` |
| `13` | `wifi to internet` | `internal` | `wan1` | `all` | `all` | `ALL` | `accept` | `enable` |
| `11` | `user to print tang 1` | `user` | `internal` | `user address` | `all` | `ALL` | `accept` | `enable` |
| `15` | `user to print tang 3` | `user` | `internal` | `user address` | `may in tang 3` | `ALL` | `accept` | `enable` |
| `4` | `user to server` | `user` | `server` | `all` | `all` | `ALL` | `accept` | `enable` |
| `5` | `server to user` | `server` | `user` | `all` | `all` | `ALL` | `accept` | `enable` |
| `9` | `ssl-vpn to user` | `ssl.root` | `user` | `all` | `server address`, `user address` | `ALL` | `accept` | `enable` |
| `8` | `ssl-vpn to server` | `ssl.root` | `server` | `all` | `server address`, `user address` | `ALL` | `accept` | `enable` |
| `10` | `ipsec-vpn to user` | `ipsec-vpn` | `user` | `ipsec-vpn_range` | `user`, `server`, `lan internal wifi` | `ALL` | `accept` | `enable` |
| `18` | `ipsec-vpn to server` | `ipsec-vpn` | `server` | `ipsec-vpn_range` | `user`, `server` | `ALL` | `accept` | `enable` |

---

## 6. Ghi chú kiểm tra / dọn dẹp khuyến nghị
1. `Policy 31` (`Allow_WAN_to_CDE_8443`) + `VIP_CDE_DuckDNS_8443`: đã xóa sạch ngày `2026-12-03` (chỉ còn object service `TCP_8443` không gắn vào rule nào).
2. `Policy 25` (`Block-Personal-Gmail-website`): `action: accept` là đúng chuẩn vì đang bật UTM (`ssl-ssh-profile: deep-inspection-HP`, `application-list: Block MXH và GG WSpace`) để giải mã HTTPS và chặn theo App Control cho `gmail.com`, `FQDN_drive.google.com`, `FQDN_accounts.google.com`. Lưu ý: `Policy 12` (`admin to Internet`) và `Policy 14` (`WIFI-TANG3-VNTT`) nằm phía trên đang khớp `all`, nên chỉ máy trạm VLAN 10 không thuộc `Policy 12` mới đi qua Policy 25.
3. Các policy đang `disable` (`29`, `23`, `30`, `26`, `28`) có thể dọn nếu không còn test.
