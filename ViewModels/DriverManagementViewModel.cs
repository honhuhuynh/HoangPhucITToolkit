using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Windows;
using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Prism.Commands;
using Prism.Mvvm;

namespace HoangPhucITToolkit.ViewModels
{
    public class DriverManagementViewModel : BindableBase
    {
        private readonly IDriverService _driverService;

        private bool _isLoading;
        public bool IsLoading
        {
            get => _isLoading;
            set => SetProperty(ref _isLoading, value);
        }

        private string _oemName = "Đang kiểm tra...";
        public string OemName
        {
            get => _oemName;
            set => SetProperty(ref _oemName, value);
        }

        public ObservableCollection<ErrorDevice> ErrorDevices { get; } = new();
        public ObservableCollection<OemDriver> OemDrivers { get; } = new();

        public DelegateCommand RefreshCommand { get; }
        public DelegateCommand OpenOemToolCommand { get; }
        public DelegateCommand InstallDriverBoosterCommand { get; }
        public DelegateCommand InstallDriverEasyCommand { get; }
        public DelegateCommand OpenWindowsUpdateCommand { get; }
        public DelegateCommand OpenDeviceManagerCommand { get; }
        public DelegateCommand BackupDriversCommand { get; }
        public DelegateCommand RestoreDriversCommand { get; }
        public DelegateCommand<ErrorDevice> SearchDriverCommand { get; }
        public DelegateCommand<ErrorDevice> RemoveDeviceCommand { get; }
        public DelegateCommand<OemDriver> RemoveDriverCommand { get; }

        public DriverManagementViewModel(IDriverService driverService)
        {
            _driverService = driverService;

            RefreshCommand = new DelegateCommand(async () => await LoadDataAsync());
            OpenOemToolCommand = new DelegateCommand(() => _driverService.OpenOemSupportTool(OemName));
            InstallDriverBoosterCommand = new DelegateCommand(async () => await _driverService.InstallDriverBoosterAsync());
            InstallDriverEasyCommand = new DelegateCommand(async () => await _driverService.InstallDriverEasyAsync());
            OpenWindowsUpdateCommand = new DelegateCommand(() => _driverService.OpenWindowsUpdate());
            OpenDeviceManagerCommand = new DelegateCommand(() => Process.Start(new ProcessStartInfo("devmgmt.msc") { UseShellExecute = true }));
            
            BackupDriversCommand = new DelegateCommand(BackupDrivers);
            RestoreDriversCommand = new DelegateCommand(RestoreDrivers);
            
            SearchDriverCommand = new DelegateCommand<ErrorDevice>(SearchDriver);
            RemoveDeviceCommand = new DelegateCommand<ErrorDevice>(RemoveDevice);
            RemoveDriverCommand = new DelegateCommand<OemDriver>(RemoveDriver);

            _ = LoadDataAsync();
        }

        private async Task LoadDataAsync()
        {
            if (IsLoading) return;
            IsLoading = true;

            try
            {
                OemName = await _driverService.GetOemNameAsync();

                var errors = await _driverService.GetErrorDevicesAsync();
                ErrorDevices.Clear();
                foreach (var err in errors) ErrorDevices.Add(err);

                var oems = await _driverService.GetInstalledOemDriversAsync();
                OemDrivers.Clear();
                foreach (var oem in oems) OemDrivers.Add(oem);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void BackupDrivers()
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog
            {
                Title = "Chọn thư mục để lưu bản Backup Driver"
            };

            if (dialog.ShowDialog() == true)
            {
                _driverService.BackupDrivers(dialog.FolderName);
                MessageBox.Show("Đã khởi chạy tiến trình Backup (Cửa sổ CMD nền đen). Quá trình này có thể mất vài phút. Hãy đợi nó tự đóng.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void RestoreDrivers()
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog
            {
                Title = "Chọn thư mục chứa bản Backup Driver để phục hồi"
            };

            if (dialog.ShowDialog() == true)
            {
                _driverService.RestoreDrivers(dialog.FolderName);
                MessageBox.Show("Đã khởi chạy tiến trình Restore (Cửa sổ CMD nền đen). Quá trình này có thể mất vài phút.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void SearchDriver(ErrorDevice device)
        {
            if (device == null || string.IsNullOrEmpty(device.HardwareId)) return;
            string query = $"https://www.google.com/search?q=download+driver+\"{Uri.EscapeDataString(device.HardwareId)}\"";
            Process.Start(new ProcessStartInfo(query) { UseShellExecute = true });
        }

        private void RemoveDevice(ErrorDevice device)
        {
            if (device == null || string.IsNullOrEmpty(device.DeviceId)) return;

            var result = MessageBox.Show($"Bạn có chắc chắn muốn gỡ thiết bị {device.Name} khỏi hệ thống không?", "Cảnh báo", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            
            if (result == MessageBoxResult.Yes)
            {
                _driverService.RemoveDevice(device.DeviceId);
                MessageBox.Show("Đã gọi lệnh gỡ thiết bị. Vui lòng làm mới danh sách sau khi thao tác hoàn tất.", "Thông báo");
            }
        }

        private void RemoveDriver(OemDriver driver)
        {
            if (driver == null || string.IsNullOrEmpty(driver.PublishedName)) return;

            var result = MessageBox.Show($"Bạn có chắc chắn muốn xóa driver {driver.PublishedName} ({driver.OriginalName})?\nLưu ý: Nếu đây là driver đang sử dụng, thiết bị có thể ngừng hoạt động.", "Cảnh báo", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            
            if (result == MessageBoxResult.Yes)
            {
                _driverService.RemoveDriver(driver.PublishedName);
                MessageBox.Show("Đã gọi lệnh gỡ Driver. Vui lòng làm mới danh sách sau khi thao tác hoàn tất.", "Thông báo");
            }
        }
    }
}
