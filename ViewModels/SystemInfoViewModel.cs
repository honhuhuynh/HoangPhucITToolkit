using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Prism.Commands;
using Prism.Mvvm;
using System.Collections.ObjectModel;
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

        public SystemInfoViewModel(ISystemInfoService systemInfoService)
        {
            _systemInfoService = systemInfoService;
            RefreshCommand = new DelegateCommand(async () => await LoadDataAsync());
            CopyCommand = new DelegateCommand(CopyToClipboard);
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
