namespace HoangPhucITToolkit.Models
{
    public class SoftwareItemModel
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string FilePath { get; set; } = string.Empty;
        public string IconKind { get; set; } = "Application";
        public string Category { get; set; } = "Tiện ích";
        public string DownloadUrl { get; set; } = string.Empty;
    }
}
