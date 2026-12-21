@echo off
chcp 65001 >nul
cd /d "H:\_CONG-KET-NOI-DU-AN-HP\HP-Navigator\module-cdt"
title CONG CDE CHIA SE HO SO CHO CHU DAU TU (MODULE-CDT) - HOANG PHUC

echo ===============================================================================
echo   🚀 KHỞI ĐỘNG CỔNG CDE CHIA SẺ HỒ SƠ DỰ ÁN CHO CHỦ ĐẦU TƯ (MODULE-CDT)
echo   Công ty TNHH MTV Hoàng Phúc
echo ===============================================================================
echo.
echo   [1] Cổng tra cứu CĐT : http://127.0.0.1:8088/
echo   [2] Bảng Quản trị    : http://127.0.0.1:8088/admin
echo.
echo   Đang tự động mở trình duyệt...
echo ===============================================================================

start "" "http://127.0.0.1:8088/"
python server.py --port 8088

if %ERRORLEVEL% NEQ 0 (
    echo [LOI] Khong the chay server.py bang lenh python mac dinh. Thu goi py -3...
    py -3 server.py --port 8088
)

pause
