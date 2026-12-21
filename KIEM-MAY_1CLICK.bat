@echo off
REM ============================================================
REM  KIEM-MAY 1-CLICK  (viec BM-017)
REM  Kiem 3 cho co the con luu mat khau quan tri tren may user:
REM    [1] Credential Manager   [2] O mang co dinh   [3] Task/Dich vu
REM  CHAY: double-click TRONG PHIEN NGUOI DUNG (khong can Admin).
REM  KET QUA luu ve: K:\IT\_KQ-KIEM-MAY  (fallback UNC, roi Desktop)
REM ============================================================
setlocal

REM --- Chon noi luu (uu tien K:\IT, roi UNC, roi Desktop) ---
set "OUTDIR=K:\IT\_KQ-KIEM-MAY"
call :trydir "%OUTDIR%" || set "OUTDIR=\\192.168.20.20\HPSoftware\IT\_KQ-KIEM-MAY"
call :trydir "%OUTDIR%" || set "OUTDIR=%USERPROFILE%\Desktop"

REM --- Timestamp ---
for /f %%i in ('powershell -NoProfile -Command "Get-Date -Format yyyyMMdd-HHmmss"') do set "TS=%%i"
set "OUT=%OUTDIR%\KQ_%COMPUTERNAME%_%USERNAME%_%TS%.txt"

>"%OUT%" echo ============================================================
>>"%OUT%" echo  KIEM MAY: %COMPUTERNAME%  ^|  USER: %USERNAME%  ^|  %TS%
>>"%OUT%" echo ============================================================
>>"%OUT%" echo.
>>"%OUT%" echo [1] CREDENTIAL MANAGER  (cmdkey /list)
>>"%OUT%" echo ------------------------------------------------------------
cmdkey /list >>"%OUT%" 2>&1

>>"%OUT%" echo.
>>"%OUT%" echo [2] O MANG DANG NOI  (net use)
>>"%OUT%" echo ------------------------------------------------------------
net use >>"%OUT%" 2>&1
>>"%OUT%" echo.
>>"%OUT%" echo [2b] O MANG CO DINH  (registry HKCU\Network)
>>"%OUT%" echo ------------------------------------------------------------
reg query "HKCU\Network" /s >>"%OUT%" 2>&1

>>"%OUT%" echo.
>>"%OUT%" echo [3a] TASK THEO LICH  (TaskName / Run As User)
>>"%OUT%" echo ------------------------------------------------------------
schtasks /query /v /fo LIST 2>nul | findstr /i /c:"TaskName" /c:"Run As User" >>"%OUT%" 2>&1

>>"%OUT%" echo.
>>"%OUT%" echo [3b] DICH VU chay bang tai khoan rieng (moi dong = 1 dich vu)
>>"%OUT%" echo ------------------------------------------------------------
powershell -NoProfile -Command "Get-CimInstance Win32_Service | Where-Object { $_.StartName -and $_.StartName -notmatch 'LocalSystem|LocalService|NetworkService|^NT ' } | ForEach-Object { 'SVC>> ' + $_.Name + '  |  ' + $_.StartName + '  |  ' + $_.State }" >>"%OUT%" 2>&1

REM --- Tom tat so luong (de doi chieu, KHONG phai ket luan) ---
set "NCRED=0"
for /f %%c in ('cmdkey /list ^| find /c "Target:"') do set "NCRED=%%c"
set "NDRIVE=0"
for /f %%c in ('reg query "HKCU\Network" 2^>nul ^| find /c "HKEY_"') do set "NDRIVE=%%c"
set "NSVC=0"
for /f %%c in ('find /c "SVC>> " ^< "%OUT%"') do set "NSVC=%%c"

>>"%OUT%" echo.
>>"%OUT%" echo ============================================================
>>"%OUT%" echo  TOM TAT SO LUONG (doi chieu - KHONG phai ket luan)
>>"%OUT%" echo    - Cred da luu (Target:)         : %NCRED%
>>"%OUT%" echo    - O mang co dinh (HKCU\Network) : %NDRIVE%
>>"%OUT%" echo    - Dich vu chay bang TK rieng    : %NSVC%
>>"%OUT%" echo ------------------------------------------------------------
>>"%OUT%" echo  LUU Y: dong nao gan TAI KHOAN QUAN TRI / TEN MAY CHU = CON LUU.
>>"%OUT%" echo         IT doc tai cho, bao BM theo SO LUONG, khong ghi ten.
>>"%OUT%" echo ============================================================

echo.
echo ================================================================
echo   DA KIEM XONG:  %COMPUTERNAME% / %USERNAME%
echo   Ket qua luu tai:
echo     %OUT%
echo.
echo   Tom tat:  Cred=%NCRED%   O-mang=%NDRIVE%   Dich-vu=%NSVC%
echo ================================================================
echo.
echo  (Nhan phim bat ky de dong)
pause >nul
endlocal
goto :eof

:trydir
mkdir "%~1" 2>nul
if not exist "%~1\" exit /b 1
break>"%~1\_wtest.tmp" 2>nul
if exist "%~1\_wtest.tmp" ( del "%~1\_wtest.tmp" >nul 2>nul & exit /b 0 )
exit /b 1
