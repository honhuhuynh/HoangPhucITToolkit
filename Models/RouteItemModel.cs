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
    }
}
