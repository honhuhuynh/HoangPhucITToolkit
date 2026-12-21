using System.Collections.Generic;
using System.Threading.Tasks;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface IPreviewFixService
    {
        /// <summary>
        /// Mở khóa tất cả file bị cờ Zone.Identifier trong một thư mục (hỗ trợ đệ quy)
        /// </summary>
        Task<(int unblockedCount, int totalFiles, string message)> UnblockDirectoryAsync(string directoryPath, bool recursive = true);

        /// <summary>
        /// Mở khóa nhanh toàn bộ thư mục Downloads và Desktop của người dùng hiện tại
        /// </summary>
        Task<(int unblockedCount, int totalFiles, string message)> QuickUnblockDownloadsAndDesktopAsync();

        /// <summary>
        /// Đăng ký Context Menu "Mở khóa xem trước (Unblock Preview)" vào Windows Explorer (HKCU)
        /// </summary>
        Task<(bool success, string message)> InstallContextMenuAsync();

        /// <summary>
        /// Gỡ bỏ Context Menu khỏi Windows Explorer (HKCU)
        /// </summary>
        Task<(bool success, string message)> UninstallContextMenuAsync();

        /// <summary>
        /// Xuất file Fix 1-Click độc lập (không cần Admin, không cần .NET) để gửi cho nhân viên
        /// </summary>
        Task<(bool success, string filePath, string message)> ExportUserFixToolAsync(string? targetDirectory = null);
    }
}
