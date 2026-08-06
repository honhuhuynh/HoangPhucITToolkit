namespace HoangPhucITToolkit.Models
{
    public class NetworkAdapterModel
    {
        public string Name { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public string IPv4 { get; set; } = string.Empty;
        public string SubnetMask { get; set; } = string.Empty;
        public string DefaultGateway { get; set; } = string.Empty;
        public string DnsServers { get; set; } = string.Empty;
        public string MacAddress { get; set; } = string.Empty;
        public bool IsEnabled => !Status.Contains("Bị vô hiệu hóa");
    }
}
