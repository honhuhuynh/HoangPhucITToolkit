@echo off
setlocal EnableExtensions

set "SOURCE_DIR=%~dp0artifacts\work-amd64\media"
set "TARGET=%~1"

if not defined TARGET (
    echo Usage: Update-WinPEBoot.cmd G: /YES
    exit /b 2
)
if /I not "%TARGET:~1,1%"==":" (
    echo Target must be a drive letter such as G:.
    exit /b 2
)
if not "%TARGET:~2,1%"=="" (
    echo Target must be a drive letter such as G:.
    exit /b 2
)
echo(%TARGET:~0,1%| findstr /R /I "^[A-Z]$" >nul
if errorlevel 1 (
    echo Target must be a drive letter such as G:.
    exit /b 2
)
if /I not "%~2"=="/YES" (
    echo This updates files on the selected WinPE boot partition without formatting it.
    echo Review the target and rerun with /YES to continue.
    exit /b 2
)

if not exist "%SOURCE_DIR%\bootmgr" (
    echo WinPE boot files were not found in "%SOURCE_DIR%".
    echo Build the WinPE image first.
    exit /b 1
)
if not exist "%SOURCE_DIR%\EFI\Boot\bootx64.efi" (
    echo The UEFI boot manager is missing from "%SOURCE_DIR%".
    exit /b 1
)
if not exist "%SOURCE_DIR%\sources\boot.wim" (
    echo The WinPE boot image is missing from "%SOURCE_DIR%".
    exit /b 1
)

set "TARGET_LETTER=%TARGET:~0,1%"
powershell.exe -NoProfile -Command "$v=Get-Volume -DriveLetter '%TARGET_LETTER%' -ErrorAction Stop; $p=$v | Get-Partition -ErrorAction Stop; $d=Get-Disk -Number $p.DiskNumber -ErrorAction Stop; if ($d.BusType -ne 'USB' -or $d.IsBoot -or $d.IsSystem -or $p.PartitionNumber -ne 1 -or $p.MbrType -ne 12 -or -not $p.IsActive -or $v.FileSystem -ne 'FAT32' -or $v.FileSystemLabel -ne 'WINPE' -or $v.Size -lt 4GB) { Write-Error 'Target must be the active FAT32 WINPE boot partition on a non-system USB disk.'; exit 1 }; Write-Output ('Verified ' + $d.FriendlyName + ', Disk ' + $d.Number + ', partition ' + $p.PartitionNumber + ', ' + $v.FileSystemLabel + ' (' + $env:TARGET_LETTER + ':)')"
if errorlevel 1 (
    echo Target verification failed. No files were copied.
    exit /b 1
)

echo Updating WinPE boot files on %TARGET%.
echo No partition will be formatted; existing files not in the build are left untouched.
robocopy "%SOURCE_DIR%" "%TARGET%\." /E /COPY:DAT /DCOPY:DAT /R:2 /W:2 /XJ
set "COPY_RESULT=%ERRORLEVEL%"
if %COPY_RESULT% GEQ 8 (
    echo File update failed with Robocopy exit code %COPY_RESULT%.
    exit /b %COPY_RESULT%
)

echo WinPE boot files updated on %TARGET%.
exit /b 0
