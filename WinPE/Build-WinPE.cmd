@echo off
setlocal EnableExtensions

set "ADK_ROOT=%ProgramFiles(x86)%\Windows Kits\10\Assessment and Deployment Kit"
set "ARTIFACTS=%~dp0artifacts"
set "WORK_DIR=%ARTIFACTS%\work-amd64"
set "BOOT_WIM=%WORK_DIR%\media\sources\boot.wim"
set "MOUNT_DIR=%WORK_DIR%\mount"
set "ISO_PATH=%ARTIFACTS%\HoangPhucITToolkit_WinPE.iso"
set "PENDING_ISO=%ARTIFACTS%\HoangPhucITToolkit_WinPE.pending.iso"
set "OC_ROOT=%ADK_ROOT%\Windows Preinstallation Environment\amd64\WinPE_OCs"
set "GUI_MARKER=%WORK_DIR%\.hpit-gui-components-installed"
set "IMAGE_MOUNTED=0"

fltmc >nul 2>&1
if errorlevel 1 (
    echo Run this builder from an elevated Command Prompt.
    exit /b 1
)

if not exist "%ADK_ROOT%\Deployment Tools\DandISetEnv.bat" (
    echo Windows ADK Deployment Tools are not installed.
    exit /b 1
)
if not exist "%ADK_ROOT%\Windows Preinstallation Environment\copype.cmd" (
    echo Windows PE add-on is not installed.
    exit /b 1
)
if not exist "%ADK_ROOT%\Windows Preinstallation Environment\MakeWinPEMedia.cmd" (
    echo MakeWinPEMedia.cmd was not found.
    exit /b 1
)
if not exist "%~dp0Media\Winpeshl.ini" (
    echo WinPE shell configuration is missing from the Media folder.
    exit /b 1
)
if not exist "%~dp0Media\HoangPhucToolkit.hta" (
    echo WinPE graphical shell is missing from the Media folder.
    exit /b 1
)
for %%P in (
    "%OC_ROOT%\WinPE-Scripting.cab"
    "%OC_ROOT%\en-us\WinPE-Scripting_en-us.cab"
    "%OC_ROOT%\WinPE-HTA.cab"
    "%OC_ROOT%\en-us\WinPE-HTA_en-us.cab"
) do (
    if not exist "%%~P" (
        echo Required WinPE optional component was not found: %%~P
        exit /b 1
    )
)

call "%ADK_ROOT%\Deployment Tools\DandISetEnv.bat"
if errorlevel 1 (
    echo Failed to initialize the ADK environment.
    exit /b 1
)

if not exist "%ARTIFACTS%" mkdir "%ARTIFACTS%"
if errorlevel 1 (
    echo Failed to create the artifacts directory.
    exit /b 1
)

if not exist "%WORK_DIR%" (
    call "%ADK_ROOT%\Windows Preinstallation Environment\copype.cmd" amd64 "%WORK_DIR%"
    if errorlevel 1 (
        echo copype failed.
        exit /b 1
    )
) else if not exist "%BOOT_WIM%" (
    echo The existing build workspace is incomplete: "%WORK_DIR%"
    echo Inspect it before removing or rebuilding it.
    exit /b 1
)

if not exist "%MOUNT_DIR%" mkdir "%MOUNT_DIR%"
if errorlevel 1 (
    echo Failed to create the mount directory.
    exit /b 1
)

dism /Mount-Image /ImageFile:"%BOOT_WIM%" /Index:1 /MountDir:"%MOUNT_DIR%"
if errorlevel 1 (
    echo DISM failed to mount boot.wim.
    exit /b 1
)
set "IMAGE_MOUNTED=1"

if not exist "%GUI_MARKER%" (
    call :AddPackage "%OC_ROOT%\WinPE-Scripting.cab"
    if errorlevel 1 goto discard_image
    call :AddPackage "%OC_ROOT%\en-us\WinPE-Scripting_en-us.cab"
    if errorlevel 1 goto discard_image
    call :AddPackage "%OC_ROOT%\WinPE-HTA.cab"
    if errorlevel 1 goto discard_image
    call :AddPackage "%OC_ROOT%\en-us\WinPE-HTA_en-us.cab"
    if errorlevel 1 goto discard_image
)

copy /Y "%~dp0Media\Winpeshl.ini" "%MOUNT_DIR%\Windows\System32\Winpeshl.ini" >nul
if errorlevel 1 goto discard_image
copy /Y "%~dp0Media\HoangPhucToolkit.hta" "%MOUNT_DIR%\Windows\System32\HoangPhucToolkit.hta" >nul
if errorlevel 1 goto discard_image

dism /Unmount-Image /MountDir:"%MOUNT_DIR%" /Commit
if errorlevel 1 goto discard_image
set "IMAGE_MOUNTED=0"
if not exist "%GUI_MARKER%" echo installed>"%GUI_MARKER%"
if errorlevel 1 (
    echo Failed to save the WinPE GUI component marker.
    exit /b 1
)

if exist "%PENDING_ISO%" del /F /Q "%PENDING_ISO%"
if errorlevel 1 (
    echo Could not remove the previous pending ISO.
    exit /b 1
)

call "%ADK_ROOT%\Windows Preinstallation Environment\MakeWinPEMedia.cmd" /ISO "%WORK_DIR%" "%PENDING_ISO%"
if errorlevel 1 (
    echo MakeWinPEMedia failed.
    exit /b 1
)
if not exist "%PENDING_ISO%" (
    echo MakeWinPEMedia did not create the expected ISO.
    exit /b 1
)

move /Y "%PENDING_ISO%" "%ISO_PATH%" >nul
if errorlevel 1 (
    echo Could not update the output ISO.
    exit /b 1
)

echo Created WinPE ISO:
echo %ISO_PATH%
exit /b 0

:AddPackage
echo Adding WinPE component: %~nx1
dism /Image:"%MOUNT_DIR%" /Add-Package /PackagePath:"%~1"
if errorlevel 1 exit /b 1
exit /b 0

:discard_image
if "%IMAGE_MOUNTED%"=="1" (
    dism /Unmount-Image /MountDir:"%MOUNT_DIR%" /Discard
)
echo WinPE image customization failed.
exit /b 1
