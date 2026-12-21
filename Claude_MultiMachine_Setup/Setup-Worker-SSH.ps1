# Setup-Worker-SSH.ps1
# Chạy trên máy phụ (bim1, str1...) để bật OpenSSH Server, mở Firewall và nạp SSH Key máy chính

$ErrorActionPreference = "Stop"
chcp 65001 | Out-Null
[Console]::InputEncoding  = [System.Text.Encoding]::UTF8
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

# Ép cửa sổ Console chuyển sang font Consolas để hiển thị đủ dấu tiếng Việt (tránh Lucida Console bị dấu ?)
try {
    $regPs = "HKCU:\Console\%SystemRoot%_System32_WindowsPowerShell_v1.0_powershell.exe"
    if (Test-Path $regPs) { Set-ItemProperty -Path $regPs -Name "FaceName" -Value "Consolas" -ErrorAction SilentlyContinue }
    Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public class ConsoleFontHelper {
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct CONSOLE_FONT_INFOEX {
        public uint cbSize;
        public uint nFont;
        public short dwFontSizeX;
        public short dwFontSizeY;
        public int FontFamily;
        public int FontWeight;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string FaceName;
    }
    [DllImport("kernel32.dll", SetLastError = true)]
    static extern IntPtr GetStdHandle(int nStdHandle);
    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    static extern bool SetCurrentConsoleFontEx(IntPtr hConsoleOutput, bool bMaximumWindow, ref CONSOLE_FONT_INFOEX lpConsoleCurrentFontEx);
    public static void SetConsolas() {
        IntPtr h = GetStdHandle(-11);
        var info = new CONSOLE_FONT_INFOEX();
        info.cbSize = (uint)Marshal.SizeOf(info);
        info.dwFontSizeY = 16;
        info.FontFamily = 54;
        info.FontWeight = 400;
        info.FaceName = "Consolas";
        SetCurrentConsoleFontEx(h, false, ref info);
    }
}
'@ -ErrorAction SilentlyContinue
    [ConsoleFontHelper]::SetConsolas()
} catch {}

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "  CÀI ĐẶT MÁY PHỤ (WORKER) - OPENSSH & CLAUDE READY" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# 1. Cài đặt OpenSSH Server nếu chưa có
Write-Host "[1/4] Kiểm tra & cài đặt OpenSSH Server..." -ForegroundColor Yellow
$cap = Get-WindowsCapability -Online | Where-Object Name -like 'OpenSSH.Server*'
if ($cap.State -ne 'Installed') {
    Write-Host "  -> Đang cài đặt OpenSSH.Server (vui lòng chờ 30-60 giây)..." -ForegroundColor Gray
    Add-WindowsCapability -Online -Name OpenSSH.Server~~~~0.0.1.0 | Out-Null
}
Write-Host "  -> OpenSSH Server đã được cài đặt." -ForegroundColor Green

# 2. Bật dịch vụ sshd chạy tự động
Write-Host "[2/4] Khởi động dịch vụ sshd (Tự động)..." -ForegroundColor Yellow
Set-Service -Name sshd -StartupType Automatic
Start-Service sshd
Set-Service -Name ssh-agent -StartupType Automatic -ErrorAction SilentlyContinue
Start-Service ssh-agent -ErrorAction SilentlyContinue
Write-Host "  -> Dịch vụ sshd đang chạy (Running)." -ForegroundColor Green

# 3. Mở Windows Firewall cổng 22 chỉ cho mạng LAN nội bộ
Write-Host "[3/4] Mở Windows Firewall cổng 22 cho mạng LAN nội bộ..." -ForegroundColor Yellow
netsh advfirewall firewall delete rule name="HoangPhuc-Allow-SSH-LAN" 2>$null | Out-Null
netsh advfirewall firewall add rule name="HoangPhuc-Allow-SSH-LAN" dir=in action=allow protocol=TCP localport=22 remoteip=192.168.10.0/24,192.168.20.0/24 profile=domain,private | Out-Null
Write-Host "  -> Đã mở cổng 22 cho dải 192.168.10.0/24 & 192.168.20.0/24." -ForegroundColor Green

# 4. Nạp Public Key của máy chính để SSH không cần mật khẩu
Write-Host "[4/4] Nạp SSH Public Key của máy chính..." -ForegroundColor Yellow
$ScriptDir = if ($PSScriptRoot) { $PSScriptRoot } else { Split-Path $env:PS_FILE }
$scriptPubKey = Join-Path $ScriptDir "id_ed25519.pub"
$pubKeyContent = ""

if (Test-Path $scriptPubKey) {
    $pubKeyContent = (Get-Content $scriptPubKey -Raw -Encoding UTF8).Trim()
    Write-Host "  -> Đã tìm thấy file id_ed25519.pub đi kèm." -ForegroundColor Green
} else {
    $pubKeyContent = (Read-Host "  [!] Không thấy file id_ed25519.pub. Dán nội dung Public Key máy chính vào đây (hoặc nhấn Enter để bỏ qua)").Trim()
}

if (-not [string]::IsNullOrWhiteSpace($pubKeyContent)) {
    $userSshDir = Join-Path $env:USERPROFILE ".ssh"
    if (-not (Test-Path $userSshDir)) { New-Item -ItemType Directory -Path $userSshDir -Force | Out-Null }
    $userAuthKeys = Join-Path $userSshDir "authorized_keys"
    if (-not (Test-Path $userAuthKeys) -or -not ((Get-Content $userAuthKeys -Raw -ErrorAction SilentlyContinue) -match [regex]::Escape($pubKeyContent))) {
        Add-Content -Path $userAuthKeys -Value $pubKeyContent -Encoding ASCII
    }

    $progDataSsh = "C:\ProgramData\ssh"
    if (-not (Test-Path $progDataSsh)) { New-Item -ItemType Directory -Path $progDataSsh -Force | Out-Null }
    $adminAuthKeys = Join-Path $progDataSsh "administrators_authorized_keys"
    if (-not (Test-Path $adminAuthKeys) -or -not ((Get-Content $adminAuthKeys -Raw -ErrorAction SilentlyContinue) -match [regex]::Escape($pubKeyContent))) {
        Add-Content -Path $adminAuthKeys -Value $pubKeyContent -Encoding ASCII
    }

    icacls $adminAuthKeys /inheritance:r /grant "Administrators:F" /grant "SYSTEM:F" | Out-Null
    Write-Host "  -> Đã nạp SSH Key & phân quyền ACL chuẩn." -ForegroundColor Green
}

# Hiển thị IP máy hiện tại và kiểm tra Claude CLI
$ips = (Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -like "192.168.*" }).IPAddress -join ", "
$claudePath = Get-Command claude -ErrorAction SilentlyContinue

Write-Host "`n==========================================================" -ForegroundColor Cyan
Write-Host " [HOÀN TẤT MÁY PHỤ] Thông tin để nhập trên máy chính:" -ForegroundColor Green
Write-Host " - Tên máy : $env:COMPUTERNAME" -ForegroundColor White
Write-Host " - Username: $env:USERNAME" -ForegroundColor White
Write-Host " - IP LAN  : $ips" -ForegroundColor White
if ($claudePath) {
    Write-Host " - Claude CLI: Đã cài ($($claudePath.Source))" -ForegroundColor Green
} else {
    Write-Host " - Claude CLI: CHƯA CÀI! Chạy 'irm https://claude.ai/install.ps1 | iex' để cài đặt." -ForegroundColor Yellow
}
Write-Host "==========================================================" -ForegroundColor Cyan
