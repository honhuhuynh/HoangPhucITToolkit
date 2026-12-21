using System.Net.NetworkInformation;

namespace HoangPhucITToolkit.Models
{
    public class NetworkAdapterItem
    {
        public NetworkInterface Interface { get; set; } = null!;
        public string Id => Interface?.Id ?? string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;

        public override string ToString() => DisplayName;
    }
}
