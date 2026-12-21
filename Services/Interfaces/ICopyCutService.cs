using System.Threading.Tasks;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public class CopyCutStatusInfo
    {
        public bool IsInstalled { get; set; }
        public string CurrentUser { get; set; } = string.Empty;
        public string InstallDir { get; set; } = string.Empty;
        public string DataDir { get; set; } = string.Empty;
        public string? RegisteredClsid { get; set; }
        public string? RegisteredDllPath { get; set; }
        public bool ExeExists { get; set; }
        public bool DllExists { get; set; }
        public int LogEntryCount { get; set; }
        public int RecentCount { get; set; }
        public string SummaryText { get; set; } = string.Empty;
    }

    public interface ICopyCutService
    {
        /// <summary>
        /// Kiểm tra trạng thái cài đặt Shell Extension HP-CopyCut trong HKCU và LocalAppData.
        /// </summary>
        Task<CopyCutStatusInfo> GetStatusAsync();

        /// <summary>
        /// Giải nén HP-CopyCut.exe và HPCopyCutMenu.dll vào %LocalAppData%\HP-CopyCut và đăng ký menu chuột phải (HKCU).
        /// </summary>
        Task<(bool success, string message)> InstallAsync();

        /// <summary>
        /// Gỡ bỏ đăng ký menu chuột phải HP-CopyCut khỏi HKCU và dọn tệp cài đặt.
        /// </summary>
        Task<(bool success, string message)> UninstallAsync();

        /// <summary>
        /// Đọc các dòng nhật ký thao tác mới nhất từ %AppData%\HP-CopyCut\nhatky.csv.
        /// </summary>
        Task<(bool success, string content)> ReadRecentLogsAsync(int maxEntries = 40);

        /// <summary>
        /// Xóa danh sách đích vừa dùng (%AppData%\HP-CopyCut\gan-day.txt).
        /// </summary>
        Task<(bool success, string message)> ClearRecentDestinationsAsync();

        /// <summary>
        /// Mở thư mục dữ liệu/nhật ký (%AppData%\HP-CopyCut) trong Windows Explorer.
        /// </summary>
        void OpenDataFolder();

        /// <summary>
        /// Xuất gói cài đặt 1-Click độc lập (Cai-Dat-HP-CopyCut-1Click.bat) không cần quyền Admin để gửi nhân viên.
        /// </summary>
        Task<(bool success, string filePath, string message)> ExportInstallerBatAsync(string? targetDirectory = null);
    }
}
