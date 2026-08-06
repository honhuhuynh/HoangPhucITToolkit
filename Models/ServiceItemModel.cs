namespace HoangPhucITToolkit.Models
{
    /// <summary>
    /// Thông tin một Windows Service.
    /// </summary>
    public class ServiceItemModel
    {
        public string DisplayName { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string StartType { get; set; } = string.Empty;
    }
}
