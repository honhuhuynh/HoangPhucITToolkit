# Build_SFX.ps1
$ErrorActionPreference = "Stop"

Write-Host "========================================================="
Write-Host "  TOOLKIT PACKAGER: ĐÓNG GÓI RA 1 FILE .EXE DUY NHẤT"
Write-Host "========================================================="

Write-Host "`n[1/2] Đang Biên dịch (Build) phần mềm C#..." -ForegroundColor Cyan
$dotnetPath = "C:\Users\HP\.dotnet\dotnet.exe"
if (!(Test-Path $dotnetPath)) { $dotnetPath = "dotnet" }

& $dotnetPath publish HoangPhucITToolkit.csproj -c Release -r win-x64 --self-contained false -o PublishOutput
if ($LASTEXITCODE -ne 0) {
    Write-Host "Biên dịch thất bại!" -ForegroundColor Red
    exit 1
}

if (Test-Path "PublishOutput\05-PROGRAM") {
    Remove-Item "PublishOutput\05-PROGRAM" -Recurse -Force -ErrorAction SilentlyContinue
}

Write-Host "`n[2/2] Đóng gói thành 1 file SFX (Yêu cầu có WinRAR)..." -ForegroundColor Cyan
$winrarPath = "C:\Program Files\WinRAR\WinRAR.exe"
if (Test-Path $winrarPath) {
    # Tạo file cấu hình SFX
    $sfxConfigPath = "sfx_config.txt"
    @"
; The comment below contains SFX script commands
Setup=HoangPhucITToolkit.exe
TempMode
Silent=1
Overwrite=1
"@ | Out-File -FilePath $sfxConfigPath -Encoding utf8

    $outputExe = "HoangPhucITToolkit_1Click.exe"
    if (Test-Path $outputExe) { Remove-Item $outputExe -Force }

    Write-Host " - Đang gọi WinRAR nén file, quá trình này có thể mất vài phút tùy dung lượng..."
    
    $winrarArgs = "a -r -ep1 -sfx -z`"$sfxConfigPath`" `"$outputExe`" `".\PublishOutput\*`""
    Start-Process -FilePath $winrarPath -ArgumentList $winrarArgs -Wait -NoNewWindow
    
    if (Test-Path $sfxConfigPath) { Remove-Item $sfxConfigPath -Force }
    
    Write-Host "`nHOÀN TẤT! File chạy duy nhất của bạn là: $outputExe" -ForegroundColor Green
} else {
    Write-Host "`nLỖI: Không tìm thấy WinRAR ở C:\Program Files\WinRAR\WinRAR.exe" -ForegroundColor Red
    Write-Host "Bạn hãy tự nén thư mục PublishOutput thành SFX thủ công." -ForegroundColor Yellow
}
