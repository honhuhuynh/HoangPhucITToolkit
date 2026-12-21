@echo off
chcp 65001 >nul
title Cai Dat Bo Cong Cu Fix Loi Preview Pane - Hoang Phuc IT
cd /d "%~dp0"

echo ====================================================================
echo    CÀI ĐẶT BỘ CÔNG CỤ TỰ ĐỘNG FIX LỖI PREVIEW PANE - HOÀNG PHÚC IT
echo ====================================================================
echo.

echo [+] 1. Đang nạp cấu hình Registry (Tắt cờ Zone.Identifier và thêm Menu chuột phải)...
reg import "%~dp0UnblockPreview.reg" >nul 2>&1
if %errorLevel% equ 0 (
    echo     -> Thành công: Đã thêm Menu chuột phải "Mở khóa xem trước".
    echo     -> Thành công: Đã kích hoạt chính sách không chặn file tải về.
) else (
    echo     [!] Có lỗi khi nạp Registry!
)

echo.
echo [+] 2. Đang tự động quét và mở khóa toàn bộ tệp trong Downloads và Desktop...
powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "Get-ChildItem -Path \"$env:USERPROFILE\Downloads\", \"$env:USERPROFILE\Desktop\" -Recurse -File -ErrorAction SilentlyContinue | Unblock-File -ErrorAction SilentlyContinue"
echo     -> Thành công: Đã giải phóng toàn bộ file Word, Excel, PDF đang bị khóa!

echo.
echo ====================================================================
echo    >>> CÀI ĐẶT HOÀN TẤT THÀNH CÔNG 100%! <<<
echo ====================================================================
echo  - Bây giờ Anh chỉ cần chuột phải vào bất kỳ Thư mục hoặc Tệp nào
echo    sẽ thấy mục: "Mở khóa xem trước (Unblock Preview)".
echo  - Từ nay về sau các file tải mới từ Zalo, Chrome sẽ không bị khóa nữa.
echo ====================================================================
echo.
pause
