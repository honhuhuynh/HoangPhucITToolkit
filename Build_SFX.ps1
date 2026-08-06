# Build_SFX.ps1
$ErrorActionPreference = "Stop"

Write-Host "========================================================="
Write-Host "  TOOLKIT PACKAGER: ĐÓNG GÓI RA 1 FILE .EXE DUY NHẤT"
Write-Host "========================================================="

Write-Host "`n[1/3] Đang Biên dịch (Build) phần mềm C#..." -ForegroundColor Cyan
dotnet publish -c Release -r win-x64 --self-contained false -o PublishOutput

Write-Host "`n[2/3] Đang Copy các thư mục cài đặt từ ổ H: vào Gói..." -ForegroundColor Cyan
$destProgramPath = "PublishOutput\05-PROGRAM"
if (!(Test-Path $destProgramPath)) {
    New-Item -ItemType Directory -Force -Path $destProgramPath | Out-Null
}

$foldersToCopy = @(
    "H:\05-PROGRAM\09-Setup May\Tong Hop",
    "H:\05-PROGRAM\09-Setup May\PDF",
    "H:\05-PROGRAM\09-Setup May\Font",
    "H:\05-PROGRAM\06-Autocad"
)

foreach ($folder in $foldersToCopy) {
    if (Test-Path $folder) {
        Write-Host " - Đang copy $folder..."
        
        $relativePath = $folder.Substring(3) # Xóa H:\
        $destPath = Join-Path "PublishOutput" $relativePath
        
        $parentDir = Split-Path $destPath
        if (!(Test-Path $parentDir)) {
            New-Item -ItemType Directory -Force -Path $parentDir | Out-Null
        }
        
        # WinRAR/Robocopy might be faster, but Copy-Item is native
        Copy-Item -Path $folder -Destination $parentDir -Recurse -Force
    } else {
        Write-Host " - Không tìm thấy $folder. Đã bỏ qua." -ForegroundColor Yellow
    }
}

Write-Host "`n[3/3] Đóng gói thành 1 file SFX (Yêu cầu có WinRAR)..." -ForegroundColor Cyan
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
