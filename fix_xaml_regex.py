import os
import re

dir_path = r"C:\Users\HP\Desktop\TEST antigravity\HoangPhucITToolkit\Views"

def fix_network_view():
    filepath = os.path.join(dir_path, "NetworkInfoView.xaml")
    with open(filepath, "r", encoding="utf-8", errors="ignore") as f:
        content = f.read()
        
    # Headers
    content = re.sub(r'<TextBlock Text="[^"]*?Network Adapter[^"]*?".*?Style="{StaticResource MaterialDesignSubtitle1TextBlock}".*?/>', 
        r'<TextBlock Text="Danh sách Network Adapter" Style="{StaticResource MaterialDesignSubtitle1TextBlock}" Margin="8,0,0,0" FontWeight="Bold"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?Ping[^"]*?".*?Style="{StaticResource MaterialDesignSubtitle1TextBlock}".*?/>', 
        r'<TextBlock Text="Kiểm tra kết nối (Ping)" Style="{StaticResource MaterialDesignSubtitle1TextBlock}" Margin="8,0,0,0" FontWeight="Bold"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?Speedtest[^"]*?".*?Style="{StaticResource MaterialDesignSubtitle1TextBlock}".*?/>', 
        r'<TextBlock Text="Đo tốc độ mạng (Speedtest)" Style="{StaticResource MaterialDesignSubtitle1TextBlock}" Margin="8,0,0,0" FontWeight="Bold"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?Ti[^"]*?n A-ch m[^"]*?ng[^"]*?".*?Style="{StaticResource MaterialDesignSubtitle1TextBlock}".*?/>', 
        r'<TextBlock Text="Tiện ích mạng" Style="{StaticResource MaterialDesignSubtitle1TextBlock}" Margin="8,0,0,0" FontWeight="Bold"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?LAN Scanner[^"]*?".*?Style="{StaticResource MaterialDesignSubtitle1TextBlock}".*?/>', 
        r'<TextBlock Text="Quét IP nội bộ (LAN Scanner)" Style="{StaticResource MaterialDesignSubtitle1TextBlock}" Margin="8,0,0,0" FontWeight="Bold"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?TraceRoute[^"]*?".*?Style="{StaticResource MaterialDesignSubtitle1TextBlock}".*?/>', 
        r'<TextBlock Text="Dò đường truyền (TraceRoute)" Style="{StaticResource MaterialDesignSubtitle1TextBlock}" Margin="8,0,0,0" FontWeight="Bold"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?Port Scanner[^"]*?".*?Style="{StaticResource MaterialDesignSubtitle1TextBlock}".*?/>', 
        r'<TextBlock Text="Kiểm tra Port (Port Scanner)" Style="{StaticResource MaterialDesignSubtitle1TextBlock}" Margin="8,0,0,0" FontWeight="Bold"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?NSLookup[^"]*?".*?Style="{StaticResource MaterialDesignSubtitle1TextBlock}".*?/>', 
        r'<TextBlock Text="Phân giải DNS (NSLookup)" Style="{StaticResource MaterialDesignSubtitle1TextBlock}" Margin="8,0,0,0" FontWeight="Bold"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?Wi-Fi[^"]*?".*?Style="{StaticResource MaterialDesignSubtitle1TextBlock}".*?/>', 
        r'<TextBlock Text="Mật khẩu Wi-Fi đã lưu" Style="{StaticResource MaterialDesignSubtitle1TextBlock}" Margin="8,0,0,0" FontWeight="Bold"/>', content)

    # Descriptions
    content = re.sub(r'<TextBlock Text="[^"]*?card m[^"]*?ng[^"]*?".*?Foreground="{DynamicResource MaterialDesignBodyLight}".*?/>', 
        r'<TextBlock Text="Hiển thị chi tiết các card mạng (Wifi, LAN, VPN...) đang có trên máy." Foreground="{DynamicResource MaterialDesignBodyLight}" TextWrapping="Wrap" Margin="0,0,0,8"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?Ping li[^"]*?n t[^"]*?c[^"]*?".*?Foreground="{DynamicResource MaterialDesignBodyLight}".*?/>', 
        r'<TextBlock Text="Kiểm tra xem máy tính có kết nối được tới một địa chỉ IP/Website hay không. Chọn ''Ping liên tục'' để theo dõi sự ổn định của mạng." Foreground="{DynamicResource MaterialDesignBodyLight}" TextWrapping="Wrap" Margin="0,0,0,8"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?Ookla[^"]*?".*?Foreground="{DynamicResource MaterialDesignBodyLight}".*?/>', 
        r'<TextBlock Text="Đo tốc độ tải xuống (Download) và tải lên (Upload) của đường truyền Internet hiện tại bằng hệ thống máy chủ chuẩn (Ookla)." Foreground="{DynamicResource MaterialDesignBodyLight}" TextWrapping="Wrap" Margin="0,0,0,8"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?Flush DNS[^"]*?".*?Foreground="{DynamicResource MaterialDesignBodyLight}".*?/>', 
        r'<TextBlock Text="Các lệnh sửa lỗi mạng nhanh: Flush DNS (xóa bộ nhớ đệm phân giải tên miền) và Release/Renew (xin cấp lại IP mới từ Router)." Foreground="{DynamicResource MaterialDesignBodyLight}" TextWrapping="Wrap" Margin="0,0,0,8"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?LAN[^"]*?".*?Foreground="{DynamicResource MaterialDesignBodyLight}".*?/>', 
        r'<TextBlock Text="Quét toàn bộ dải IP nội bộ để tìm các thiết bị (máy tính, điện thoại, máy in...) đang hoạt động trong mạng LAN." Foreground="{DynamicResource MaterialDesignBodyLight}" TextWrapping="Wrap" Margin="0,0,0,8"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?router/hop[^"]*?".*?Foreground="{DynamicResource MaterialDesignBodyLight}".*?/>', 
        r'<TextBlock Text="Kiểm tra đường đi của dữ liệu từ máy tính đến đích thông qua các trạm (router/hop), giúp xác định đoạn mạng bị nghẽn." Foreground="{DynamicResource MaterialDesignBodyLight}" TextWrapping="Wrap" Margin="0,0,0,8"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?Remote Desktop[^"]*?".*?Foreground="{DynamicResource MaterialDesignBodyLight}".*?/>', 
        r'<TextBlock Text="Kiểm tra trạng thái đóng/mở của các cổng mạng (Port) trên một IP cụ thể (VD: Port 80 cho Web, 3389 cho Remote Desktop)." Foreground="{DynamicResource MaterialDesignBodyLight}" TextWrapping="Wrap" Margin="0,0,0,8"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?google\.com[^"]*?".*?Foreground="{DynamicResource MaterialDesignBodyLight}".*?/>', 
        r'<TextBlock Text="Truy vấn hệ thống DNS để lấy danh sách các địa chỉ IP thực thụ đứng sau một tên miền website (VD: google.com)." Foreground="{DynamicResource MaterialDesignBodyLight}" TextWrapping="Wrap" Margin="0,0,0,8"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?Clear-text[^"]*?".*?Foreground="{DynamicResource MaterialDesignBodyLight}".*?/>', 
        r'<TextBlock Text="Trích xuất và hiển thị mật khẩu dạng rõ (Clear-text) của tất cả các mạng Wi-Fi mà máy tính này đã từng kết nối." Foreground="{DynamicResource MaterialDesignBodyLight}" TextWrapping="Wrap" Margin="0,0,0,8"/>', content)
    
    with open(filepath, "w", encoding="utf-8") as f:
        f.write(content)


def fix_optimize_view():
    filepath = os.path.join(dir_path, "OptimizeView.xaml")
    with open(filepath, "r", encoding="utf-8", errors="ignore") as f:
        content = f.read()

    content = re.sub(r'<TextBlock Text="[^"]*?ph[^"]*?n m[^"]*?m[^"]*?".*?Style="{StaticResource MaterialDesignSubtitle1TextBlock}".*?/>', 
        r'<TextBlock Text="Các phần mềm đã cài đặt (Nặng nhất)" Style="{StaticResource MaterialDesignSubtitle1TextBlock}" Margin="8,0,0,0" FontWeight="Bold"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?d[^"]*?n d[^"]*?p[^"]*?".*?Foreground="{DynamicResource MaterialDesignBodyLight}".*?/>', 
        r'<TextBlock Text="Tự động quét và liệt kê tất cả phần mềm đang cài trên máy. Danh sách sắp xếp giảm dần theo dung lượng để bạn dễ dàng dọn dẹp các ứng dụng nặng." Foreground="{DynamicResource MaterialDesignBodyLight}" TextWrapping="Wrap" Margin="0,0,0,8"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?Th[^"]*? m[^"]*?c[^"]*?".*?Style="{StaticResource MaterialDesignSubtitle1TextBlock}".*?/>', 
        r'<TextBlock Text="Thư mục cá nhân" Style="{StaticResource MaterialDesignSubtitle1TextBlock}" Margin="8,0,0,0" FontWeight="Bold"/>', content)
    content = re.sub(r'<TextBlock Text="[^"]*?Downloads, Documents[^"]*?".*?Foreground="{DynamicResource MaterialDesignBodyLight}".*?/>', 
        r'<TextBlock Text="Phân tích nhanh dung lượng của các thư mục cá nhân hay bị đầy (Downloads, Documents, Desktop)." Foreground="{DynamicResource MaterialDesignBodyLight}" TextWrapping="Wrap" Margin="0,0,0,8"/>', content)

    with open(filepath, "w", encoding="utf-8") as f:
        f.write(content)

fix_network_view()
fix_optimize_view()
print("Success Regex Replace")
