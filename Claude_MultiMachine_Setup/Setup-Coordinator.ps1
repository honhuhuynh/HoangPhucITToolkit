# Setup-Coordinator.ps1
# Chạy trên máy chính để tạo SSH Key, tự do đặt tên alias (bim1, str1, arc1...) vào ~/.ssh/config và ~/.claude/CLAUDE.md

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
Write-Host "  CÀI ĐẶT MÁY CHÍNH - CLAUDE / GEMINI ĐIỀU PHỐI NHIỀU MÁY" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# 1. Đảm bảo OpenSSH Client có sẵn
$sshExe = Get-Command ssh -ErrorAction SilentlyContinue
if (-not $sshExe) {
    Write-Host "[1/4] Đang cài đặt OpenSSH Client..." -ForegroundColor Yellow
    Add-WindowsCapability -Online -Name OpenSSH.Client~~~~0.0.1.0 | Out-Null
} else {
    Write-Host "[1/4] OpenSSH Client đã sẵn sàng." -ForegroundColor Green
}

# 2. Tạo SSH Key nếu chưa có và xuất file id_ed25519.pub ra thư mục script
$sshDir = Join-Path $env:USERPROFILE ".ssh"
if (-not (Test-Path $sshDir)) { New-Item -ItemType Directory -Path $sshDir -Force | Out-Null }

$privKey = Join-Path $sshDir "id_ed25519"
$pubKey  = Join-Path $sshDir "id_ed25519.pub"

if (-not (Test-Path $privKey)) {
    Write-Host "[2/4] Đang tạo cặp SSH Key (không mật khẩu)..." -ForegroundColor Yellow
    ssh-keygen -t ed25519 -f $privKey -N '""' | Out-Null
} else {
    Write-Host "[2/4] Đã có sẵn SSH Key tại $privKey." -ForegroundColor Green
}

$ScriptDir = if ($PSScriptRoot) { $PSScriptRoot } else { Split-Path $env:PS_FILE }
$scriptPubKey = Join-Path $ScriptDir "id_ed25519.pub"
Copy-Item -Path $pubKey -Destination $scriptPubKey -Force
Write-Host "  -> Đã xuất Public Key ra: $scriptPubKey" -ForegroundColor Gray

# 3. Đọc danh sách máy phụ hiện có trong ~/.ssh/config và cho phép thêm/cập nhật tùy ý
$sshConfigPath = Join-Path $sshDir "config"
$existingConfig = if (Test-Path $sshConfigPath) { Get-Content $sshConfigPath -Raw -Encoding UTF8 } else { "" }
if ($null -eq $existingConfig) { $existingConfig = "" }

$markerStart = "# === HOANGPHUC CLAUDE WORKERS START ==="
$markerEnd   = "# === HOANGPHUC CLAUDE WORKERS END ==="

$workers = [ordered]@{}
$blockPattern = "(?s)$([regex]::Escape($markerStart))(.*?)$([regex]::Escape($markerEnd))"
$blockMatch = [regex]::Match($existingConfig, $blockPattern)
if ($blockMatch.Success) {
    $blockContent = $blockMatch.Groups[1].Value
    $hostMatches = [regex]::Matches($blockContent, "(?ms)^Host\s+(\S+)\s*\r?\n\s*HostName\s+(\S+)\s*\r?\n\s*User\s+(\S+)")
    foreach ($m in $hostMatches) {
        $workers[$m.Groups[1].Value] = [PSCustomObject]@{
            Alias = $m.Groups[1].Value
            IP    = $m.Groups[2].Value
            User  = $m.Groups[3].Value
        }
    }
}

Write-Host "`n[3/4] Cấu hình danh sách máy phụ (tự đặt tên: bim1, str1, arc1...)" -ForegroundColor Yellow
if ($workers.Count -gt 0) {
    Write-Host "  Danh sách máy đã lưu hiện tại:" -ForegroundColor Cyan
    foreach ($w in $workers.Values) {
        Write-Host "    - $($w.Alias)  ->  $($w.User)@$($w.IP)" -ForegroundColor White
    }
    $resetChoice = Read-Host "  Bạn muốn GIỮ danh sách cũ và thêm/sửa tiếp [Enter], hay XÓA làm lại từ đầu [x]?"
    if ($resetChoice -eq "x" -or $resetChoice -eq "X") {
        $workers.Clear()
    }
}

while ($true) {
    $alias = (Read-Host "`n  + Nhập tên máy phụ (vd: bim1, str1, arc1 - bỏ trống nhấn Enter để kết thúc)").Trim()
    if ([string]::IsNullOrWhiteSpace($alias)) { break }
    $alias = $alias -replace '\s+', ''

    $ip = (Read-Host "    - IP LAN của '$alias' (vd: 192.168.10.26)").Trim()
    if ([string]::IsNullOrWhiteSpace($ip)) {
        Write-Host "    [!] Bỏ qua '$alias' do chưa nhập IP." -ForegroundColor Red
        continue
    }

    $user = (Read-Host "    - Username đăng nhập của '$alias' (Enter = $env:USERNAME)").Trim()
    if ([string]::IsNullOrWhiteSpace($user)) { $user = $env:USERNAME }

    $workers[$alias] = [PSCustomObject]@{
        Alias = $alias
        IP    = $ip
        User  = $user
    }
    Write-Host ("    -> Đã lưu: {0} ({1}@{2})" -f $alias, $user, $ip) -ForegroundColor Green
}

$workDir = (Read-Host "`n  + Thư mục làm việc mặc định trên các máy phụ (Enter = C:\HP-BIM-MANAGER)").Trim()
if ([string]::IsNullOrWhiteSpace($workDir)) { $workDir = "C:\HP-BIM-MANAGER" }

# Ghi lại ~/.ssh/config
$cleanPattern = "(?s)$([regex]::Escape($markerStart)).*?$([regex]::Escape($markerEnd))\r?\n?"
$cleanedConfig = [regex]::Replace($existingConfig, $cleanPattern, "").TrimEnd()

$workerBlocks = @()
foreach ($w in $workers.Values) {
    $workerBlocks += @"
Host $($w.Alias)
    HostName $($w.IP)
    User $($w.User)
    IdentityFile $privKey
    StrictHostKeyChecking accept-new
"@
}

$workerConfig = "$markerStart`r`n" + ($workerBlocks -join "`r`n`r`n") + "`r`n$markerEnd"
$finalConfig = if ([string]::IsNullOrWhiteSpace($cleanedConfig)) { $workerConfig } else { "$cleanedConfig`r`n`r`n$workerConfig" }
Set-Content -Path $sshConfigPath -Value $finalConfig -Encoding UTF8
Write-Host "  -> Đã cập nhật $sshConfigPath ($($workers.Count) máy phụ)." -ForegroundColor Green

# 4. Cập nhật ~/.claude/CLAUDE.md với đúng danh sách tên máy người dùng đã đặt
Write-Host "`n[4/4] Đang cập nhật hướng dẫn điều phối vào ~/.claude/CLAUDE.md..." -ForegroundColor Yellow
$claudeDir = Join-Path $env:USERPROFILE ".claude"
if (-not (Test-Path $claudeDir)) { New-Item -ItemType Directory -Path $claudeDir -Force | Out-Null }
$claudeMdPath = Join-Path $claudeDir "CLAUDE.md"

$existingMd = if (Test-Path $claudeMdPath) { Get-Content $claudeMdPath -Raw -Encoding UTF8 } else { "" }
if ($null -eq $existingMd) { $existingMd = "" }

$mdStart = "<!-- HOANGPHUC_WORKERS_START -->"
$mdEnd   = "<!-- HOANGPHUC_WORKERS_END -->"
$mdPattern = "(?s)$([regex]::Escape($mdStart)).*?$([regex]::Escape($mdEnd))\r?\n?"
$cleanedMd = [regex]::Replace($existingMd, $mdPattern, "").TrimEnd()

$mdLines = @()
foreach ($w in $workers.Values) {
    $mdLines += "- **$($w.Alias)** ($($w.User)@$($w.IP)): ``ssh $($w.Alias) `"cd /d $workDir && claude -p \`"<nhiem_vu>\`" --allowedTools Read,Edit,Write,Bash < nul`"``"
}
$listText = if ($mdLines.Count -gt 0) { $mdLines -join "`r`n" } else { "- (Chưa có máy phụ nào được khai báo)" }

$workerMd = @"
$mdStart
## Điều phối máy phụ qua SSH
Hệ thống đã cấu hình SSH không mật khẩu cho các máy phụ sau:
$listText

Quy tắc:
1. Khi người dùng nhắc tên máy bất kỳ trong danh sách trên (hoặc yêu cầu chạy song song nhiều máy), tự động dùng lệnh `ssh <ten_may> ...` tương ứng để giao việc và tổng hợp kết quả.
2. Nếu chỉ kiểm tra tệp/chạy script trên máy phụ, gọi thẳng `ssh <ten_may> "<lenh>"`.
3. Nếu giao tác vụ AI trên máy phụ, dùng `claude -p "..." --allowedTools Read,Edit,Write,Bash < nul`.
$mdEnd
"@

$finalMd = if ([string]::IsNullOrWhiteSpace($cleanedMd)) { $workerMd } else { "$cleanedMd`r`n`r`n$workerMd" }
Set-Content -Path $claudeMdPath -Value $finalMd -Encoding UTF8
Write-Host "  -> Đã cập nhật $claudeMdPath." -ForegroundColor Green

Write-Host "`n==========================================================" -ForegroundColor Cyan
Write-Host " [HOÀN TẤT MÁY CHÍNH] Danh sách máy đã sẵn sàng:" -ForegroundColor Green
foreach ($w in $workers.Values) {
    Write-Host "  - Kiểm tra nhanh: ssh $($w.Alias) hostname" -ForegroundColor White
}
Write-Host "==========================================================" -ForegroundColor Cyan
