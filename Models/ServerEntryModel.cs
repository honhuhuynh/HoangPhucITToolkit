namespace HoangPhucITToolkit.Models
{
    public class ServerEntryModel
    {
        public string Name { get; set; } = string.Empty;
        public string IpAddress { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string PingResult { get; set; } = string.Empty;
        public bool IsReachable { get; set; }
    }
}
