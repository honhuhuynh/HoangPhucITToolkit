namespace HoangPhucITToolkit.Models
{
    public class AppUsageModel
    {
        public string AppName { get; set; } = string.Empty;
        public string Publisher { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public double SizeMB { get; set; }
        public string InstallDate { get; set; } = string.Empty;
        public string UninstallString { get; set; } = string.Empty;
        public string QuietUninstallString { get; set; } = string.Empty;
    }
}
