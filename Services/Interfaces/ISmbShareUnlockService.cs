using System;
using System.Threading.Tasks;
using HoangPhucITToolkit.Models;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface ISmbShareUnlockService
    {
        /// <summary>
        /// Kiểm tra chi tiết trạng thái cổng 445, dịch vụ chia sẻ và firewall trên máy hiện tại
        /// </summary>
        Task<SmbUnlockStatusModel> CheckLocalStatusAsync();

        /// <summary>
        /// Thực hiện mở khóa toàn diện File & Printer Sharing, cổng 445 và ổ đĩa C$, D$ trên máy cục bộ
        /// </summary>
        Task<string> UnlockLocalSmbShareAsync(IProgress<string>? progress = null);

        /// <summary>
        /// Mở nhanh Firewall cổng 445, 135 cho máy VM (192.168.20.30) và dải VLAN 20 mà không khởi động lại dịch vụ
        /// </summary>
        Task<string> UnlockVmFirewallAccessAsync(string vmIp = "192.168.20.30", IProgress<string>? progress = null);

        /// <summary>
        /// Kiểm tra kết nối mạng và các cổng 445 (SMB), 135 (RPC/WMI), 5985 (WinRM) đến một máy từ xa
        /// </summary>
        Task<RemoteSmbTestResult> TestRemoteSmbAsync(string targetHost, int timeoutMs = 2500);

        /// <summary>
        /// Mở khóa chia sẻ file và cổng 445 trên máy từ xa qua mạng LAN (dùng WMI hoặc WinRM)
        /// </summary>
        Task<string> UnlockRemoteSmbShareAsync(string targetHost, string? username, string? password, IProgress<string>? progress = null);

        /// <summary>
        /// Xuất file script batch (.bat) 1-click tự động mở khóa ra Desktop hoặc đường dẫn chỉ định
        /// </summary>
        Task<(bool Success, string Path, string Message)> ExportFixScriptAsync(string? targetDirectory = null);

        /// <summary>
        /// Trả về câu lệnh PowerShell 1-dòng tự nâng quyền để copy dán nhanh qua UltraViewer/TeamViewer
        /// </summary>
        string GetQuickPowerShellCommand();
    }
}
