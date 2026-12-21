@echo off
chcp 65001 >nul
title Go Bo Menu Fix Loi Preview Pane - Hoang Phuc IT
cd /d "%~dp0"

echo ====================================================================
echo    GỠ BỎ MENU MỞ KHÓA XEM TRƯỚC - HOÀNG PHÚC IT
echo ====================================================================
echo.

reg import "%~dp0RemoveUnblockPreview.reg" >nul 2>&1
echo [+] Đã gỡ bỏ sạch sẽ Menu chuột phải và khôi phục cài đặt mặc định.
echo.
pause
