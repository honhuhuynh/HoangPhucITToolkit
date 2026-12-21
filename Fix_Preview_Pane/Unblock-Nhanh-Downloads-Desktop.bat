@echo off
chcp 65001 >nul
title Quet & Mo Khoa Nhanh Downloads va Desktop - Hoang Phuc IT
cd /d "%~dp0"

echo ====================================================================
echo    QUÉT & MỞ KHÓA NHANH DOWNLOADS VA DESKTOP - HOÀNG PHÚC IT
echo ====================================================================
echo.
echo Dang mo khoa toan bo tep trong Downloads va Desktop...

powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "Add-Type -AssemblyName System.Windows.Forms; $files = Get-ChildItem -Path \"$env:USERPROFILE\Downloads\", \"$env:USERPROFILE\Desktop\" -Recurse -File -ErrorAction SilentlyContinue; if ($files) { $files | Unblock-File; [System.Windows.Forms.MessageBox]::Show('Đã mở khóa thành công ' + $files.Count + ' tệp trong Downloads và Desktop!', 'Hoàng Phúc IT', 'OK', 'Information') } else { [System.Windows.Forms.MessageBox]::Show('Không có tệp nào bị khóa!', 'Hoàng Phúc IT', 'OK', 'Information') }"

echo Hoan tat!
