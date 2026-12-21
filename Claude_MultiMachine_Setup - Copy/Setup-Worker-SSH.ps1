# Setup-Worker-SSH.ps1
# Chạy trên máy phụ (hoangphucbim1 / hoangphucbim2) để bật OpenSSH Server, mở Firewall và nạp SSH Key máy chính

$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "  CAI DAT MAY PHU (WORKER) - OPENSSH & CLAUDE READY" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# 1. Cài đặt OpenSSH Server nếu chưa có
Write-Host "[1/4] Kiem tra & cai dat OpenSSH Server..." -ForegroundColor Yellow
$cap = Get-WindowsCapability -Online | Where-Object Name -like 'OpenSSH.Server*'
if ($cap.State -ne 'Installed') {
    Write-Host "  -> Dang cai dat OpenSSH.Server (vui long cho 30-60s)..." -ForegroundColor Gray
    Add-WindowsCapability -Online -Name OpenSSH.Server~~~~0.0.1.0 | Out-Null
}
Write-Host "  -> OpenSSH Server da duoc cai dat." -ForegroundColor Green

# 2. Bật dịch vụ sshd chạy tự động
Write-Host "[2/4] Khoi dong dich vu sshd (Automatic)..." -ForegroundColor Yellow
Set-Service -Name sshd -StartupType Automatic
Start-Service sshd
Set-Service -Name ssh-agent -StartupType Automatic -ErrorAction SilentlyContinue
Start-Service ssh-agent -ErrorAction SilentlyContinue
Write-Host "  -> Dich vu sshd dang Running." -ForegroundColor Green

# 3. Mở Windows Firewall cổng 22 chỉ cho mạng LAN nội bộ
Write-Host "[3/4] Mo Windows Firewall cong 22 cho mang LAN noi bo..." -ForegroundColor Yellow
netsh advfirewall firewall delete rule name="HoangPhuc-Allow-SSH-LAN" 2>$null | Out-Null
netsh advfirewall firewall add rule name="HoangPhuc-Allow-SSH-LAN" dir=in action=allow protocol=TCP localport=22 remoteip=192.168.10.0/24,192.168.20.0/24 profile=domain,private | Out-Null
Write-Host "  -> Da mo cong 22 cho 192.168.10.0/24 & 192.168.20.0/24." -ForegroundColor Green

# 4. Nạp Public Key của máy chính để SSH không cần mật khẩu
Write-Host "[4/4] Nap SSH Public Key cua may chinh..." -ForegroundColor Yellow
$scriptPubKey = Join-Path $PSScriptRoot "id_ed25519.pub"
$pubKeyContent = ""

if (Test-Path $scriptPubKey) {
    $pubKeyContent = (Get-Content $scriptPubKey -Raw -Encoding UTF8).Trim()
    Write-Host "  -> Da tim thay file id_ed25519.pub di kem." -ForegroundColor Green
} else {
    $pubKeyContent = (Read-Host "  [!] Khong thay file id_ed25519.pub. Dan noi dung Public Key may chinh vao day (hoac Enter de bo qua)").Trim()
}

if (-not [string]::IsNullOrWhiteSpace($pubKeyContent)) {
    # Nạp vào User hiện tại (.ssh\authorized_keys)
    $userSshDir = Join-Path $env:USERPROFILE ".ssh"
    if (-not (Test-Path $userSshDir)) { New-Item -ItemType Directory -Path $userSshDir -Force | Out-Null }
    $userAuthKeys = Join-Path $userSshDir "authorized_keys"
    if (-not (Test-Path $userAuthKeys) -or -not ((Get-Content $userAuthKeys -Raw -ErrorAction SilentlyContinue) -match [regex]::Escape($pubKeyContent))) {
        Add-Content -Path $userAuthKeys -Value $pubKeyContent -Encoding ASCII
    }

    # Nạp vào C:\ProgramData\ssh\administrators_authorized_keys (bắt buộc nếu user thuộc nhóm Administrators)
    $progDataSsh = "C:\ProgramData\ssh"
    if (-not (Test-Path $progDataSsh)) { New-Item -ItemType Directory -Path $progDataSsh -Force | Out-Null }
    $adminAuthKeys = Join-Path $progDataSsh "administrators_authorized_keys"
    if (-not (Test-Path $adminAuthKeys) -or -not ((Get-Content $adminAuthKeys -Raw -ErrorAction SilentlyContinue) -match [regex]::Escape($pubKeyContent))) {
        Add-Content -Path $adminAuthKeys -Value $pubKeyContent -Encoding ASCII
    }

    # Cấp chuẩn quyền ACL cho administrators_authorized_keys (OpenSSH từ chối nếu sai quyền)
    icacls $adminAuthKeys /inheritance:r /grant "Administrators:F" /grant "SYSTEM:F" | Out-Null
    Write-Host "  -> Da nap SSH Key & phan quyen ACL chuan." -ForegroundColor Green
}

# Hiển thị IP máy hiện tại và kiểm tra Claude CLI
$ips = (Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -like "192.168.*" }).IPAddress -join ", "
$claudePath = Get-Command claude -ErrorAction SilentlyContinue

Write-Host "`n==========================================================" -ForegroundColor Cyan
Write-Host " [HOAN TAT MAY PHU] Thong tin de nhap tren may chinh:" -ForegroundColor Green
Write-Host " - Ten may : $env:COMPUTERNAME" -ForegroundColor White
Write-Host " - Username: $env:USERNAME" -ForegroundColor White
Write-Host " - IP LAN  : $ips" -ForegroundColor White
if ($claudePath) {
    Write-Host " - Claude CLI: Da cai ($($claudePath.Source))" -ForegroundColor Green
} else {
    Write-Host " - Claude CLI: CHUA CAI! Chay 'npm install -g @anthropic-ai/claude-code' va 'claude' de dang nhap." -ForegroundColor Yellow
}
Write-Host "==========================================================" -ForegroundColor Cyan
