using System;

namespace HoangPhucITToolkit.Models
{
    public class RouteItemModel
    {
        public string NetworkDestination { get; set; } = string.Empty;
        public string Netmask { get; set; } = string.Empty;
        public string Gateway { get; set; } = string.Empty;
        public string Interface { get; set; } = string.Empty;
        public string Metric { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty; // Active or Persistent
        public string Description { get; set; } = string.Empty; // Ý nghĩa / Giải thích chức năng

        public static string GenerateExplanation(string dest, string mask, string gateway, string type)
        {
            if (dest == "0.0.0.0") 
                return "Cổng ra Internet mặc định của máy (Default Gateway)";

            if (dest.StartsWith("127."))
            {
                if (dest == "127.0.0.1") return "Vòng lặp nội bộ hệ thống (Localhost)";
                if (dest == "127.255.255.255") return "Địa chỉ Broadcast cục bộ máy tính (Loopback)";
                return "Mạng nội bộ hệ thống (Loopback Network)";
            }

            if (dest == "192.168.10.0")
            {
                if (gateway.StartsWith("10.20.") || gateway.StartsWith("10."))
                    return $"Mạng Công ty / Revit Server chính (qua VPN Gateway {gateway})";
                if (type == "Persistent")
                    return $"Định tuyến cố định (Persistent) tới mạng Revit Server qua {gateway}";
                return "Dải mạng nội bộ Công ty / Revit Server (192.168.10.0/24)";
            }

            if (dest == "192.168.20.0")
            {
                if (gateway.StartsWith("10.20.") || gateway.StartsWith("10."))
                    return $"Mạng Server phụ / Chi nhánh Công ty (qua VPN Gateway {gateway})";
                return "Dải mạng Server phụ / Chi nhánh (192.168.20.0/24)";
            }

            if (dest.StartsWith("192.168.0.") || dest.StartsWith("192.168.1."))
            {
                if (mask == "255.255.255.255")
                {
                    if (dest.EndsWith(".255")) return "Địa chỉ Broadcast của mạng LAN nội bộ";
                    return $"Địa chỉ IP của chính máy tính này trên mạng LAN ({dest})";
                }
                if (mask == "255.255.255.0")
                {
                    return "Mạng LAN nội bộ hiện tại (kết nối trực tiếp qua Wifi/Dây mạng)";
                }
            }

            if (mask == "255.255.255.255")
            {
                if (dest == "255.255.255.255") return "Địa chỉ Broadcast toàn cục (Limited Broadcast)";
                if (dest.EndsWith(".255")) return $"Địa chỉ Broadcast dải mạng ({dest})";
                return $"Địa chỉ IP máy chủ / Thiết bị cụ thể ({dest})";
            }

            if (dest.StartsWith("224.")) return "Mạng truyền thông đa hướng (Multicast)";

            if (gateway.StartsWith("10.") || gateway.StartsWith("172.16.") || gateway.StartsWith("172.20."))
                return $"Đường truyền định tuyến qua mạng riêng ảo VPN (Gateway {gateway})";

            if (gateway.Equals("On-link", StringComparison.OrdinalIgnoreCase))
                return $"Mạng kết nối trực tiếp trên cùng card mạng ({dest}/{mask})";

            if (type == "Persistent")
                return $"Định tuyến cố định (Persistent) tới mạng {dest} qua {gateway}";

            return $"Định tuyến tới dải mạng {dest} qua Gateway {gateway}";
        }
    }
}
