# Setup-Coordinator.ps1
# Chạy trên máy chính (hoangphucbim) để tạo SSH Key, cấu hình ~/.ssh/config và ~/.claude/CLAUDE.md

$ErrorActionPreference = "Stop"
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8

Write-Host "==========================================================" -ForegroundColor Cyan
Write-Host "  CAI DAT MAY CHINH (HOANGPHUCBIM) - CLAUDE DIEU PHOI" -ForegroundColor Cyan
Write-Host "==========================================================" -ForegroundColor Cyan

# 1. Đảm bảo OpenSSH Client có sẵn
$sshExe = Get-Command ssh -ErrorAction SilentlyContinue
if (-not $sshExe) {
    Write-Host "[1/4] Dang cai dat OpenSSH Client..." -ForegroundColor Yellow
    Add-WindowsCapability -Online -Name OpenSSH.Client~~~~0.0.1.0 | Out-Null
} else {
    Write-Host "[1/4] OpenSSH Client da san sang." -ForegroundColor Green
}

# 2. Tạo SSH Key nếu chưa có và xuất file id_ed25519.pub ra thư mục script
$sshDir = Join-Path $env:USERPROFILE ".ssh"
if (-not (Test-Path $sshDir)) { New-Item -ItemType Directory -Path $sshDir -Force | Out-Null }

$privKey = Join-Path $sshDir "id_ed25519"
$pubKey  = Join-Path $sshDir "id_ed25519.pub"

if (-not (Test-Path $privKey)) {
    Write-Host "[2/4] Dang tao cap SSH Key (khong mat khau)..." -ForegroundColor Yellow
    ssh-keygen -t ed25519 -f $privKey -N '""' | Out-Null
} else {
    Write-Host "[2/4] Da co san SSH Key tai $privKey." -ForegroundColor Green
}

$scriptPubKey = Join-Path $PSScriptRoot "id_ed25519.pub"
Copy-Item -Path $pubKey -Destination $scriptPubKey -Force
Write-Host "  -> Da xuat Public Key ra: $scriptPubKey" -ForegroundColor Gray
Write-Host "  -> (Copy ca thu muc nay sang may bim1/bim2 va chay 1_Cai_Dat_May_Phu_SSH_1Click.bat)" -ForegroundColor Gray

# 3. Nhập thông tin 2 máy phụ
Write-Host "`n[3/4] Nhap thong tin 2 may phu (nhan Enter de giu gia tri mac dinh):" -ForegroundColor Yellow
$ipBim1   = Read-Host "  - IP cua hoangphucbim1 (vd: 192.168.10.51)"
$userBim1 = Read-Host "  - Username dang nhap bim1 (mac dinh: $env:USERNAME)"
if ([string]::IsNullOrWhiteSpace($userBim1)) { $userBim1 = $env:USERNAME }

$ipBim2   = Read-Host "  - IP cua hoangphucbim2 (vd: 192.168.10.52)"
$userBim2 = Read-Host "  - Username dang nhap bim2 (mac dinh: $env:USERNAME)"
if ([string]::IsNullOrWhiteSpace($userBim2)) { $userBim2 = $env:USERNAME }

$workDir  = Read-Host "  - Thu muc lam viec mac dinh tren bim1/bim2 (mac dinh: D:\Work)"
if ([string]::IsNullOrWhiteSpace($workDir)) { $workDir = "D:\Work" }

# Ghi ~/.ssh/config
$sshConfigPath = Join-Path $sshDir "config"
$existingConfig = if (Test-Path $sshConfigPath) { Get-Content $sshConfigPath -Raw -Encoding UTF8 } else { "" }
if ($null -eq $existingConfig) { $existingConfig = "" }

# Xóa block cũ nếu chạy lại
$markerStart = "# === HOANGPHUC CLAUDE WORKERS START ==="
$markerEnd   = "# === HOANGPHUC CLAUDE WORKERS END ==="
$pattern = "(?s)$([regex]::Escape($markerStart)).*?$([regex]::Escape($markerEnd))\r?\n?"
$cleanedConfig = [regex]::Replace($existingConfig, $pattern, "").TrimEnd()

$workerConfig = @"
$markerStart
Host bim1
    HostName $ipBim1
    User $userBim1
    IdentityFile $privKey
    StrictHostKeyChecking accept-new

Host bim2
    HostName $ipBim2
    User $userBim2
    IdentityFile $privKey
    StrictHostKeyChecking accept-new
$markerEnd
"@

$finalConfig = if ([string]::IsNullOrWhiteSpace($cleanedConfig)) { $workerConfig } else { "$cleanedConfig`r`n`r`n$workerConfig" }
Set-Content -Path $sshConfigPath -Value $finalConfig -Encoding UTF8
Write-Host "  -> Da cap nhat $sshConfigPath (Host: bim1, bim2)." -ForegroundColor Green

# 4. Tạo/Cập nhật ~/.claude/CLAUDE.md để Claude chính tự hiểu và gọi bim1, bim2
Write-Host "`n[4/4] Dang cap nhat huong dan dieu phoi vao ~/.claude/CLAUDE.md..." -ForegroundColor Yellow
$claudeDir = Join-Path $env:USERPROFILE ".claude"
if (-not (Test-Path $claudeDir)) { New-Item -ItemType Directory -Path $claudeDir -Force | Out-Null }
$claudeMdPath = Join-Path $claudeDir "CLAUDE.md"

$existingMd = if (Test-Path $claudeMdPath) { Get-Content $claudeMdPath -Raw -Encoding UTF8 } else { "" }
if ($null -eq $existingMd) { $existingMd = "" }
$mdStart = "<!-- HOANGPHUC_WORKERS_START -->"
$mdEnd   = "<!-- HOANGPHUC_WORKERS_END -->"
$mdPattern = "(?s)$([regex]::Escape($mdStart)).*?$([regex]::Escape($mdEnd))\r?\n?"
$cleanedMd = [regex]::Replace($existingMd, $mdPattern, "").TrimEnd()

$workerMd = @"
$mdStart
## Điều phối máy phụ (hoangphucbim1 & hoangphucbim2)
Hệ thống đã cấu hình SSH không mật khẩu qua alias `bim1` ($ipBim1) và `bim2` ($ipBim2).

Khi người dùng yêu cầu giao việc cho `bim1`, `bim2`, hoặc chạy song song nhiều máy:
- Giao việc cho **bim1**:
  `ssh bim1 "cd /d $workDir && claude -p \"<nhiem_vu_cu_the>\" --allowedTools Read,Edit,Write,Bash"`
- Giao việc cho **bim2**:
  `ssh bim2 "cd /d $workDir && claude -p \"<nhiem_vu_cu_the>\" --allowedTools Read,Edit,Write,Bash"`

Quy tắc:
1. Nếu chỉ cần chạy lệnh hệ thống nhanh (kiểm tra file, chạy script), có thể gọi thẳng `ssh bim1 "..."` hoặc `ssh bim2 "..."`.
2. Nếu giao tác vụ phân tích/viết code/xử lý tài liệu cho AI trên máy phụ, dùng `claude -p "..." --allowedTools Read,Edit,Write,Bash`.
3. Khi giao việc cho cả 2 máy, chạy song song (background/parallel) rồi tổng hợp kết quả báo cáo lại cho người dùng.
$mdEnd
"@

$finalMd = if ([string]::IsNullOrWhiteSpace($cleanedMd)) { $workerMd } else { "$cleanedMd`r`n`r`n$workerMd" }
Set-Content -Path $claudeMdPath -Value $finalMd -Encoding UTF8
Write-Host "  -> Da cap nhat $claudeMdPath." -ForegroundColor Green

Write-Host "`n==========================================================" -ForegroundColor Cyan
Write-Host " [HOAN TAT MAY CHINH] Cac buoc tiep theo:" -ForegroundColor Green
Write-Host " 1. Copy ca thu muc nay sang may hoangphucbim1 va hoangphucbim2." -ForegroundColor White
Write-Host " 2. Tren moi may phu, chay: 1_Cai_Dat_May_Phu_SSH_1Click.bat" -ForegroundColor White
Write-Host " 3. Quay lai may chinh test thu: ssh bim1 hostname" -ForegroundColor White
Write-Host "==========================================================" -ForegroundColor Cyan
