using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Prism.Commands;
using Prism.Mvvm;

namespace HoangPhucITToolkit.ViewModels
{
    public class SmbShareUnlockViewModel : BindableBase
    {
        private readonly ISmbShareUnlockService _smbShareUnlockService;

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set => SetProperty(ref _isBusy, value);
        }

        private SmbUnlockStatusModel _status = new();
        public SmbUnlockStatusModel Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        private string _logOutput = string.Empty;
        public string LogOutput
        {
            get => _logOutput;
            set => SetProperty(ref _logOutput, value);
        }

        // Remote PC properties
        private string _remoteTargetHost = "192.168.10.";
        public string RemoteTargetHost
        {
            get => _remoteTargetHost;
            set => SetProperty(ref _remoteTargetHost, value);
        }

        private string _remoteUsername = "Administrator";
        public string RemoteUsername
        {
            get => _remoteUsername;
            set => SetProperty(ref _remoteUsername, value);
        }

        private string _remotePassword = string.Empty;
        public string RemotePassword
        {
            get => _remotePassword;
            set => SetProperty(ref _remotePassword, value);
        }

        private bool _useCurrentCredentials;
        public bool UseCurrentCredentials
        {
            get => _useCurrentCredentials;
            set => SetProperty(ref _useCurrentCredentials, value);
        }

        private RemoteSmbTestResult? _remoteTestResult;
        public RemoteSmbTestResult? RemoteTestResult
        {
            get => _remoteTestResult;
            set => SetProperty(ref _remoteTestResult, value);
        }

        public DelegateCommand RefreshStatusCommand { get; }
        public DelegateCommand UnlockLocalCommand { get; }
        public DelegateCommand UnlockVmFirewallCommand { get; }
        public DelegateCommand TestRemoteCommand { get; }
        public DelegateCommand UnlockRemoteCommand { get; }
        public DelegateCommand ExportScriptCommand { get; }
        public DelegateCommand CopyCommand { get; }
        public DelegateCommand OpenHpDriveOpenerCommand { get; }

        public SmbShareUnlockViewModel(ISmbShareUnlockService smbShareUnlockService)
        {
            _smbShareUnlockService = smbShareUnlockService;

            RefreshStatusCommand = new DelegateCommand(async () => await RefreshStatusAsync(), () => !IsBusy)
                .ObservesProperty(() => IsBusy);

            UnlockLocalCommand = new DelegateCommand(async () => await UnlockLocalAsync(), () => !IsBusy)
                .ObservesProperty(() => IsBusy);

            UnlockVmFirewallCommand = new DelegateCommand(async () => await UnlockVmFirewallAsync(), () => !IsBusy)
                .ObservesProperty(() => IsBusy);

            TestRemoteCommand = new DelegateCommand(async () => await TestRemoteAsync(), () => !IsBusy && !string.IsNullOrWhiteSpace(RemoteTargetHost))
                .ObservesProperty(() => IsBusy)
                .ObservesProperty(() => RemoteTargetHost);

            UnlockRemoteCommand = new DelegateCommand(async () => await UnlockRemoteAsync(), () => !IsBusy && !string.IsNullOrWhiteSpace(RemoteTargetHost))
                .ObservesProperty(() => IsBusy)
                .ObservesProperty(() => RemoteTargetHost);

            ExportScriptCommand = new DelegateCommand(async () => await ExportScriptAsync());
            CopyCommand = new DelegateCommand(CopyQuickCommand);
            OpenHpDriveOpenerCommand = new DelegateCommand(OpenHpDriveOpener);

            // Tự động kiểm tra trạng thái lúc khởi động
            _ = RefreshStatusAsync();
        }

        public async Task RefreshStatusAsync()
        {
            IsBusy = true;
            try
            {
                LogOutput += $"[{DateTime.Now:HH:mm:ss}] Đang kiểm tra trạng thái cổng 445 & File Sharing máy này...\n";
                Status = await _smbShareUnlockService.CheckLocalStatusAsync();
                LogOutput += $"[{DateTime.Now:HH:mm:ss}] {Status.Summary}\n";
            }
            catch (Exception ex)
            {
                LogOutput += $"[{DateTime.Now:HH:mm:ss}] Lỗi kiểm tra: {ex.Message}\n";
            }
            finally
            {
                IsBusy = false;
            }
        }

        public async Task UnlockLocalAsync()
        {
            var confirm = MessageBox.Show(
                "Bạn có chắc muốn thực hiện mở khóa toàn diện File Sharing, cổng 445 (SMB) và ổ đĩa C$, D$ trên máy này?\n\n" +
                "Quá trình này sẽ:\n" +
                "1. Chuyển cấu hình mạng sang Private\n" +
                "2. Bật các dịch vụ Server, Workstation, NetBIOS, Discovery\n" +
                "3. Mở cổng 445 & 139 trên Windows Firewall\n" +
                "4. Kích hoạt LocalAccountTokenFilterPolicy & AutoShareWks\n" +
                "5. Khởi động lại dịch vụ LanmanServer",
                "Xác nhận mở khóa cổng 445 & Chia sẻ File",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            IsBusy = true;
            var progress = new Progress<string>(line => LogOutput += line);

            try
            {
                await _smbShareUnlockService.UnlockLocalSmbShareAsync(progress);
                await RefreshStatusAsync();
                MessageBox.Show(
                    "Đã hoàn tất mở khóa File Sharing & Cổng 445!\n\n" +
                    "Bạn có thể mở lại HP Drive Opener để quét các ổ đĩa C$, D$.",
                    "Thành công",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                LogOutput += $"[{DateTime.Now:HH:mm:ss}] Lỗi mở khóa: {ex.Message}\n";
                MessageBox.Show($"Có lỗi xảy ra: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        public async Task UnlockVmFirewallAsync()
        {
            IsBusy = true;
            var progress = new Progress<string>(line => LogOutput += line);

            try
            {
                await _smbShareUnlockService.UnlockVmFirewallAccessAsync("192.168.20.30", progress);
                await RefreshStatusAsync();
                MessageBox.Show(
                    "Đã mở Firewall cổng 445, 135 cho máy VM (192.168.20.30 & dải 192.168.20.0/24) mà không cần khởi động lại máy!",
                    "Thành công",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                LogOutput += $"[{DateTime.Now:HH:mm:ss}] Lỗi mở Firewall cho VM: {ex.Message}\n";
                MessageBox.Show($"Có lỗi xảy ra: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        public async Task TestRemoteAsync()
        {
            if (string.IsNullOrWhiteSpace(RemoteTargetHost))
            {
                MessageBox.Show("Vui lòng nhập IP hoặc Tên máy tính đích.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            IsBusy = true;
            LogOutput += $"[{DateTime.Now:HH:mm:ss}] Đang kiểm tra kết nối tới: {RemoteTargetHost}...\n";

            try
            {
                RemoteTestResult = await _smbShareUnlockService.TestRemoteSmbAsync(RemoteTargetHost);
                LogOutput += $"[{DateTime.Now:HH:mm:ss}] Kết quả kiểm tra {RemoteTestResult.TargetHost} ({RemoteTestResult.ResolvedIp}):\n" +
                             $"  - Ping: {(RemoteTestResult.PingSuccess ? $"OK ({RemoteTestResult.PingRoundtripMs}ms)" : "Không phản hồi")}\n" +
                             $"  - Cổng 445 (SMB): {(RemoteTestResult.Port445Open ? "MỞ [OK]" : "ĐÓNG / BỊ CHẶN [X]")}\n" +
                             $"  - Cổng 135 (WMI/RPC): {(RemoteTestResult.Port135Open ? "MỞ [OK]" : "ĐÓNG [X]")}\n" +
                             $"  - Cổng 5985 (WinRM): {(RemoteTestResult.Port5985Open ? "MỞ [OK]" : "ĐÓNG [X]")}\n" +
                             $"  => {RemoteTestResult.Message}\n";
            }
            catch (Exception ex)
            {
                LogOutput += $"[{DateTime.Now:HH:mm:ss}] Lỗi kiểm tra máy từ xa: {ex.Message}\n";
            }
            finally
            {
                IsBusy = false;
            }
        }

        public async Task UnlockRemoteAsync()
        {
            if (string.IsNullOrWhiteSpace(RemoteTargetHost))
            {
                MessageBox.Show("Vui lòng nhập IP hoặc Tên máy tính đích.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show(
                $"Bạn có chắc muốn thực hiện mở khóa cổng 445 và File Sharing từ xa trên máy: {RemoteTargetHost}?\n\n" +
                "ITTool sẽ kết nối qua WMI / WinRM để kích hoạt dịch vụ LanmanServer, mở Firewall và bật chia sẻ ổ đĩa C$, D$.",
                "Xác nhận mở khóa từ xa",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            IsBusy = true;
            var progress = new Progress<string>(line => LogOutput += line);

            try
            {
                string? user = UseCurrentCredentials ? null : RemoteUsername;
                string? pass = UseCurrentCredentials ? null : RemotePassword;

                await _smbShareUnlockService.UnlockRemoteSmbShareAsync(RemoteTargetHost, user, pass, progress);
                await TestRemoteAsync();
            }
            catch (Exception ex)
            {
                LogOutput += $"[{DateTime.Now:HH:mm:ss}] Lỗi mở khóa từ xa: {ex.Message}\n";
                MessageBox.Show($"Lỗi mở khóa từ xa: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsBusy = false;
            }
        }

        public async Task ExportScriptAsync()
        {
            var res = await _smbShareUnlockService.ExportFixScriptAsync();
            if (res.Success)
            {
                LogOutput += $"[{DateTime.Now:HH:mm:ss}] {res.Message}\n";
                var ask = MessageBox.Show(
                    $"{res.Message}\n\nBạn có muốn mở thư mục chứa file script ngay bây giờ không?",
                    "Xuất Script Sửa Lỗi Thành Công",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Information);

                if (ask == MessageBoxResult.Yes)
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = "explorer.exe",
                            Arguments = $"/select,\"{res.Path}\"",
                            UseShellExecute = true
                        });
                    }
                    catch { }
                }
            }
            else
            {
                MessageBox.Show(res.Message, "Lỗi xuất file", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void CopyQuickCommand()
        {
            try
            {
                string cmd = _smbShareUnlockService.GetQuickPowerShellCommand();
                Clipboard.SetText(cmd);
                LogOutput += $"[{DateTime.Now:HH:mm:ss}] Đã sao chép lệnh PowerShell mở khóa 1-dòng vào Clipboard!\n";
                MessageBox.Show(
                    "Đã sao chép lệnh PowerShell mở khóa 1-dòng vào Clipboard!\n\n" +
                    "Bạn có thể dán vào hộp thoại Run (Win + R) hoặc PowerShell trên máy đích (qua UltraViewer/TeamViewer/AnyDesk) để mở khóa tức thì.",
                    "Đã copy lệnh",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi sao chép: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void OpenHpDriveOpener()
        {
            string[] possiblePaths = new[]
            {
                @"C:\Users\HP\Desktop\TEST antigravity\01_Projects\HP-DriveOpener\HP-DriveOpener.exe",
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "HP-DriveOpener.exe"),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\HP-DriveOpener\HP-DriveOpener.exe")
            };

            foreach (var path in possiblePaths)
            {
                if (File.Exists(path))
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = path,
                            UseShellExecute = true
                        });
                        LogOutput += $"[{DateTime.Now:HH:mm:ss}] Đã khởi chạy HP Drive Opener ({path}).\n";
                        return;
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Không thể mở HP Drive Opener: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                        return;
                    }
                }
            }

            MessageBox.Show("Không tìm thấy tệp HP-DriveOpener.exe trên máy tính.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
