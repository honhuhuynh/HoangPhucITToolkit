using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Prism.Commands;
using Prism.Mvvm;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;

namespace HoangPhucITToolkit.ViewModels
{
    public class SystemInfoViewModel : BindableBase
    {
        private readonly ISystemInfoService _systemInfoService;

        private bool _isLoading;
        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }

        private string _lastScanTime = "Chưa quét";
        public string LastScanTime { get => _lastScanTime; set => SetProperty(ref _lastScanTime, value); }

        private SystemInfoModel _info = new();
        public SystemInfoModel Info { get => _info; set => SetProperty(ref _info, value); }

        public ObservableCollection<DiskInfo> Disks { get; } = new();

        public DelegateCommand RefreshCommand { get; }
        public DelegateCommand CopyCommand { get; }

        public DelegateCommand<DiskInfo> OpenDiskCommand { get; }
        public DelegateCommand<DiskInfo> DiskCleanupCommand { get; }
        public DelegateCommand<DiskInfo> DiskOptimizeCommand { get; }
        public DelegateCommand<DiskInfo> CheckDiskCommand { get; }
        public DelegateCommand<DiskInfo> DiskManagementCommand { get; }
        public DelegateCommand<DiskInfo> FormatDiskCommand { get; }

        [DllImport("shell32.dll")]
        static extern uint SHFormatDrive(IntPtr hwnd, uint drive, uint fmtID, uint options);
        const uint SHFMT_ID_DEFAULT = 0xFFFF;
        const uint SHFMT_OPT_FULL = 1;

        public SystemInfoViewModel(ISystemInfoService systemInfoService)
        {
            _systemInfoService = systemInfoService;
            RefreshCommand = new DelegateCommand(async () => await LoadDataAsync());
            CopyCommand = new DelegateCommand(CopyToClipboard);

            OpenDiskCommand = new DelegateCommand<DiskInfo>(d => ExecuteProcess(d?.Letter, null));
            DiskCleanupCommand = new DelegateCommand<DiskInfo>(d => ExecuteProcess("cleanmgr.exe", $"/d {d?.Letter}"));
            DiskOptimizeCommand = new DelegateCommand<DiskInfo>(d => ExecuteProcess("dfrgui.exe", null));
            CheckDiskCommand = new DelegateCommand<DiskInfo>(d => 
            {
                if (d == null) return;
                ExecuteProcess("cmd.exe", $"/k chkdsk {d.Letter}");
            });
            DiskManagementCommand = new DelegateCommand<DiskInfo>(d => ExecuteProcess("diskmgmt.msc", null));
            FormatDiskCommand = new DelegateCommand<DiskInfo>(FormatDisk);
        }

        private void ExecuteProcess(string fileName, string arguments)
        {
            if (string.IsNullOrEmpty(fileName)) return;
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = fileName,
                    Arguments = arguments ?? string.Empty,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Không thể mở công cụ: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void FormatDisk(DiskInfo disk)
        {
            if (disk == null) return;

            if (disk.Letter.StartsWith("C:", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show("Không thể Format ổ đĩa hệ thống (Ổ C).", "Cảnh báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"CẢNH BÁO: Bạn chuẩn bị Format ổ {disk.Letter}.\nToàn bộ dữ liệu trên ổ đĩa này sẽ bị XÓA VĨNH VIỄN!\n\nBạn có chắc chắn muốn tiếp tục không?", 
                "Xác nhận Format", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    uint driveIndex = (uint)(char.ToUpper(disk.Letter[0]) - 'A');
                    // IntPtr.Zero for hwnd, drive index, format ID default, 0 for default options
                    SHFormatDrive(IntPtr.Zero, driveIndex, SHFMT_ID_DEFAULT, 0);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi gọi hộp thoại Format: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        public async Task LoadDataAsync()
        {
            IsLoading = true;
            try
            {
                Info = await _systemInfoService.GetSystemInfoAsync();
                Disks.Clear();
                foreach (var d in Info.Disks) Disks.Add(d);
                LastScanTime = DateTime.Now.ToString("HH:mm:ss dd/MM/yyyy");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void CopyToClipboard()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== THÔNG TIN MÁY TÍNH - Hoàng Phúc IT Toolkit ===");
            sb.AppendLine($"Tên máy: {Info.HostName}");
            sb.AppendLine($"Hãng/Model: {Info.Manufacturer} {Info.MachineModel}");
            sb.AppendLine($"CPU: {Info.CpuName} ({Info.CpuCores})");
            sb.AppendLine($"RAM: {Info.RamUsed}");
            sb.AppendLine($"GPU: {Info.GpuName}");
            sb.AppendLine($"OS: {Info.OsVersion} {Info.Edition} (Build {Info.BuildNumber})");
            sb.AppendLine($"Ngày cài: {Info.InstallDate}");
            sb.AppendLine($"Uptime: {Info.Uptime}");
            sb.AppendLine($"Domain/Workgroup: {Info.DomainOrWorkgroup}");
            sb.AppendLine("\nỔ Đĩa:");
            foreach (var d in Info.Disks)
                sb.AppendLine($"  {d.Letter} — Tổng: {d.TotalSize}, Trống: {d.FreeSpace}");
            sb.AppendLine($"\nThời gian quét: {LastScanTime}");

            Clipboard.SetText(sb.ToString());
        }
    }
}
