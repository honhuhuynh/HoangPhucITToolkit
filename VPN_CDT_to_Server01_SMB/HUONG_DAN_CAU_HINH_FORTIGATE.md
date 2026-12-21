# HƯỚNG DẪN CẤU HÌNH KỸ THUẬT: FORTIGATE & WINDOWS SERVER
**Tài liệu tham chiếu chuẩn khi triển khai FortiGate Agentless VPN SMB**

---

## PHẦN 1: CẤU HÌNH TRÊN WINDOWS SERVER 2019/2022 (`server-01` - `192.168.20.20`)

### 1. Tạo tài khoản dịch vụ SMB (Read-Only)
Mở PowerShell (Run as Administrator) trên `server-01`:

```powershell
# 1. Tạo Local User riêng cho dịch vụ CDE
New-LocalUser -Name "svc_cde" -Password (ConvertTo-SecureString "HP@Cde2026!" -AsPlainText -Force) -Description "Tai khoan dich vu doc ho so CDE cho FortiGate Agentless VPN" -PasswordNeverExpires $true

# 2. Đảm bảo user này không thuộc nhóm Administrators
Remove-LocalGroupMember -Group "Administrators" -Member "svc_cde" -ErrorAction SilentlyContinue
```

### 2. Phân quyền thư mục chia sẻ (NTFS & Share Permissions)
```powershell
# Cấp quyền READ trên thư mục dự án
$folderPath = "D:\ProjectHP\_TEMPLATE DU AN MAU\02_Shared\02_CON\02_TKCS\04_Tong-hop-giai-doan-TKCS-trinh-TD\01_PhapLyDuAn"
$acl = Get-Acl $folderPath
$permission = "svc_cde","ReadAndExecute","ContainerInherit,ObjectInherit","None","Allow"
$accessRule = New-Object System.Security.AccessControl.FileSystemAccessRule $permission
$acl.SetAccessRule($accessRule)
Set-Acl $folderPath $acl
```

---

## PHẦN 2: CẤU HÌNH TRÊN FORTIGATE-80F (FortiOS 7.6.x)

### 1. Cấu hình Agentless VPN Portal (GUI)
1. Vào **VPN** > **Agentless VPN Portals** > Click **Create New** (hoặc sửa portal mẫu):
   * **Name:** `Portal_CDT_Test`
   * **Enable Web Mode:** Bật (On)
   * **Bookmarks:** Bấm **Create New**:
     * **Name:** `DuAn_Test`
     * **Type:** `SMB/CIFS`
     * **Folder:** 
       ```text
       192.168.20.20/ProjectHP/_TEMPLATE DU AN MAU/02_Shared/02_CON/02_TKCS/04_Tong-hop-giai-doan-TKCS-trinh-TD/01_PhapLyDuAn
       ```
       *(QUAN TRỌNG: Dùng dấu gạch chéo xuôi `/`, không có dấu `\\` ở đầu)*
     * **Single Sign-On (SSO):** Chọn **Alternative**
       * **Username:** `svc_cde`
       * **Password:** `HP@Cde2026!`
     * Bấm **OK**.
2. **Tùy chỉnh giao diện gọn gàng:**
   * Tắt mục **"Show Quick Connection"**
   * Tắt mục **"Allow user bookmark creation"**
   * Bấm **OK** để lưu Portal.

---

### 2. Cấu hình Người Dùng & Nhóm (User & User Group)
1. Vào **User & Authentication** > **User Definition** > **Create New**:
   * Type: **Local User**
   * Username: `0932165231`
   * Password: `HP@2026`
   * Bấm **Next** cho đến **Submit**.
2. Vào **User & Authentication** > **User Groups** > **Create New**:
   * Name: `Group_CDT_Test`
   * Type: **Firewall**
   * Members: Chọn `0932165231`
   * Bấm **OK**.

---

### 3. Gán Portal trong Agentless VPN Settings
1. Vào **VPN** > **Agentless VPN Settings**:
   * **Listen on Interface:** Chọn cổng WAN (ví dụ `VNTT (wan1)`)
   * **Listen on Port:** `10443` (hoặc cổng cấu hình hiện tại)
   * Kéo xuống mục **Authentication / Portal Mapping** > Bấm **Create New**:
     * **Users/Groups:** Chọn `Group_CDT_Test`
     * **Portal:** Chọn `Portal_CDT_Test`
     * Bấm **OK**.
   * Bấm **Apply** ở góc dưới màn hình.

---

### 4. Tạo Firewall Policy cho phép Agentless VPN kết nối Server-01
1. Vào **Policy & Objects** > **Firewall Policy** > **Create New**:
   * **Name:** `VPN_CDT_to_Server01_SMB`
   * **Incoming Interface:** `Agentless VPN interface (ssl.root)`
   * **Outgoing Interface:** `vlan for server (server)`
   * **Source:** Chọn `all` VÀ chọn User/group: `Group_CDT_Test`
   * **Destination:** Chọn `server address` (hoặc tạo Address `192.168.20.20`)
   * **Schedule:** `always`
   * **Service:** Chọn `SAMBA` (hoặc `ALL`)
   * **Action:** `ACCEPT`
   * **NAT:** Bật **NAT** (Use Outgoing Interface Address)
   * Bấm **OK**.

---

## PHẦN 3: CÚ PHÁP CLI TƯƠNG ĐƯƠNG (CHO QUẢN TRỊ VIÊN IT)

```c
/* 1. Cấu hình Bookmark và Portal */
config vpn ssl web portal
    edit "Portal_CDT_Test"
        set web-mode enable
        set heading "Hoang Phuc Lighting - CDE Portal"
        config bookmark-group
            edit "gui_bookmarks"
                config bookmarks
                    edit "DuAn_Test"
                        set apptype smb
                        set folder "192.168.20.20/ProjectHP/_TEMPLATE DU AN MAU/02_Shared/02_CON/02_TKCS/04_Tong-hop-giai-doan-TKCS-trinh-TD/01_PhapLyDuAn"
                        set sso alternative
                        set sso-username "svc_cde"
                        set sso-password "HP@Cde2026!"
                    next
                end
            next
        end
    next
end

/* 2. Cấu hình Policy */
config firewall policy
    edit 0
        set name "VPN_CDT_to_Server01_SMB"
        set srcintf "ssl.root"
        set dstintf "server"
        set srcaddr "all"
        set dstaddr "192.168.20.20"
        set action accept
        set schedule "always"
        set service "SAMBA"
        set nat enable
        set groups "Group_CDT_Test"
    next
end
```
