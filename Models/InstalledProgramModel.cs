namespace HoangPhucITToolkit.Models
{
    /// <summary>
    /// Thông tin phần mềm đã cài đặt (đọc từ Registry Uninstall).
    /// </summary>
    public class InstalledProgramModel
    {
        public string Name { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Publisher { get; set; } = string.Empty;
        public string InstallDate { get; set; } = string.Empty;
    }
}
