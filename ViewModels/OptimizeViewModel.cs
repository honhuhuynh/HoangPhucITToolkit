using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Prism.Commands;
using Prism.Mvvm;

namespace HoangPhucITToolkit.ViewModels
{
    public class OptimizeViewModel : BindableBase
    {
        private readonly IOptimizeService _optimizeService;

        private bool _isCleaning;
        public bool IsCleaning { get => _isCleaning; set => SetProperty(ref _isCleaning, value); }

        private string _cleanupOutput = "Sẵn sàng dọn dẹp hệ thống.";
        public string CleanupOutput { get => _cleanupOutput; set => SetProperty(ref _cleanupOutput, value); }

        private bool _isAnalyzingApps;
        public bool IsAnalyzingApps { get => _isAnalyzingApps; set => SetProperty(ref _isAnalyzingApps, value); }

        private bool _isAnalyzingFolders;
        public bool IsAnalyzingFolders { get => _isAnalyzingFolders; set => SetProperty(ref _isAnalyzingFolders, value); }

        public ObservableCollection<AppUsageModel> InstalledApps { get; } = new();
        public ObservableCollection<FolderUsageModel> LargeFolders { get; } = new();

        private string _customFolderPath = string.Empty;
        public string CustomFolderPath { get => _customFolderPath; set => SetProperty(ref _customFolderPath, value); }

        private FolderUsageModel? _selectedFolder;
        public FolderUsageModel? SelectedFolder { get => _selectedFolder; set => SetProperty(ref _selectedFolder, value); }

        private AppUsageModel? _selectedApp;
        public AppUsageModel? SelectedApp { get => _selectedApp; set => SetProperty(ref _selectedApp, value); }

        public DelegateCommand CleanJunkCommand { get; }
        public DelegateCommand AnalyzeAppsCommand { get; }
        public DelegateCommand AnalyzeFoldersCommand { get; }
        public DelegateCommand BrowseFolderCommand { get; }
        public DelegateCommand AnalyzeCustomFolderCommand { get; }
        public DelegateCommand GoUpCommand { get; }
        public DelegateCommand OpenFolderCommand { get; }
        public DelegateCommand DeleteFolderCommand { get; }
        public DelegateCommand DrillDownCommand { get; }
        public DelegateCommand UninstallAppCommand { get; }

        public OptimizeViewModel(IOptimizeService optimizeService)
        {
            _optimizeService = optimizeService;

            CleanJunkCommand = new DelegateCommand(async () => await DoCleanJunkAsync());
            AnalyzeAppsCommand = new DelegateCommand(async () => await DoAnalyzeAppsAsync());
            AnalyzeFoldersCommand = new DelegateCommand(async () => await DoAnalyzeFoldersAsync());
            BrowseFolderCommand = new DelegateCommand(DoBrowseFolder);
            AnalyzeCustomFolderCommand = new DelegateCommand(async () => await DoAnalyzeCustomFolderAsync());
            GoUpCommand = new DelegateCommand(async () => await DoGoUpAsync());
            OpenFolderCommand = new DelegateCommand(DoOpenFolder);
            DeleteFolderCommand = new DelegateCommand(DoDeleteFolder);
            DrillDownCommand = new DelegateCommand(async () => await DoDrillDownAsync());
            UninstallAppCommand = new DelegateCommand(async () => await DoUninstallAppAsync());

            // Auto load analysis on start
            _ = DoAnalyzeFoldersAsync();
            _ = DoAnalyzeAppsAsync();
        }

        private void DoBrowseFolder()
        {
            var dialog = new Microsoft.Win32.OpenFolderDialog
            {
                Title = "Chọn thư mục cần phân tích"
            };
            if (dialog.ShowDialog() == true)
            {
                CustomFolderPath = dialog.FolderName;
                _ = DoAnalyzeCustomFolderAsync();
            }
        }

        private void DoOpenFolder()
        {
            var folder = SelectedFolder;
            if (folder == null || string.IsNullOrWhiteSpace(folder.Path)) return;
            try
            {
                // Select the file/folder in Explorer
                System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{folder.Path}\"");
            }
            catch { }
        }

        private async Task DoDrillDownAsync()
        {
            var folder = SelectedFolder;
            if (folder == null || string.IsNullOrWhiteSpace(folder.Path)) return;
            if (System.IO.Directory.Exists(folder.Path))
            {
                CustomFolderPath = folder.Path;
                await DoAnalyzeCustomFolderAsync();
            }
        }

        private async Task DoGoUpAsync()
        {
            if (string.IsNullOrWhiteSpace(CustomFolderPath)) return;
            try
            {
                var parent = System.IO.Directory.GetParent(CustomFolderPath);
                if (parent != null)
                {
                    CustomFolderPath = parent.FullName;
                    await DoAnalyzeCustomFolderAsync();
                }
            }
            catch { }
        }

        private void DoDeleteFolder()
        {
            var folder = SelectedFolder;
            if (folder == null || string.IsNullOrWhiteSpace(folder.Path)) return;
            
            var path = folder.Path;
            var fileName = System.IO.Path.GetFileName(path).ToLower();

            if (fileName == "hiberfil.sys")
            {
                var hResult = MessageBox.Show("hiberfil.sys là file hệ thống dùng cho tính năng Ngủ đông (Hibernation) và Khởi động nhanh (Fast Startup) của Windows. Việc xoá file này thủ công sẽ bị Windows chặn.\n\nBạn có muốn tắt tính năng Hibernation để Windows tự động xóa file này (giải phóng nhiều GB dung lượng) không?", "Xử lý hiberfil.sys", MessageBoxButton.YesNo, MessageBoxImage.Question);
                if (hResult == MessageBoxResult.Yes)
                {
                    try
                    {
                        var psi = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "powercfg.exe",
                            Arguments = "/hibernate off",
                            Verb = "runas",
                            UseShellExecute = true,
                            WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                        };
                        System.Diagnostics.Process.Start(psi)?.WaitForExit();
                        LargeFolders.Remove(folder);
                        MessageBox.Show("Đã tắt Hibernation và giải phóng thành công hiberfil.sys!", "Hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Lỗi khi tắt Hibernation: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                return;
            }
            else if (fileName == "pagefile.sys" || fileName == "swapfile.sys")
            {
                MessageBox.Show($"{fileName} là file RAM ảo (Virtual Memory) đang được Windows sử dụng. Không thể xóa thủ công file này.\n\nĐể giảm dung lượng, bạn cần cấu hình lại Virtual Memory trong SystemPropertiesAdvanced.exe -> Performance -> Advanced -> Virtual Memory.", "Không thể xóa file hệ thống", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var result = MessageBox.Show($"Bạn có chắc chắn muốn xóa vĩnh viễn:\n{path}\n\nHành động này không thể hoàn tác!", "Xác nhận xóa", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                try
                {
                    if (System.IO.Directory.Exists(path))
                    {
                        System.IO.Directory.Delete(path, true);
                    }
                    else if (System.IO.File.Exists(path))
                    {
                        System.IO.File.Delete(path);
                    }
                    
                    LargeFolders.Remove(folder);
                    MessageBox.Show("Đã xóa thành công!", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi xóa:\n{ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private async Task DoAnalyzeCustomFolderAsync()
        {
            if (string.IsNullOrWhiteSpace(CustomFolderPath))
                return;

            IsAnalyzingFolders = true;
            LargeFolders.Clear();
            var folders = await _optimizeService.AnalyzeCustomFolderAsync(CustomFolderPath);
            foreach (var f in folders)
            {
                LargeFolders.Add(f);
            }
            IsAnalyzingFolders = false;
        }

        private async Task DoCleanJunkAsync()
        {
            IsCleaning = true;
            CleanupOutput = "Đang dọn dẹp hệ thống...\n";
            try
            {
                var progress = new Progress<string>(msg =>
                {
                    Application.Current.Dispatcher.Invoke(() => CleanupOutput += msg);
                });

                long freedBytes = await _optimizeService.CleanSystemJunkAsync(progress);
                double mb = freedBytes / 1024.0 / 1024.0;
                CleanupOutput += $"\n[Hoàn tất] Đã giải phóng: {Math.Round(mb, 2)} MB không gian lưu trữ.";
            }
            finally
            {
                IsCleaning = false;
            }
        }

        private async Task DoAnalyzeAppsAsync()
        {
            IsAnalyzingApps = true;
            try
            {
                var apps = await _optimizeService.GetInstalledAppsSizeAsync();
                Application.Current.Dispatcher.Invoke(() =>
                {
                    InstalledApps.Clear();
                    foreach (var app in apps) InstalledApps.Add(app);
                });
            }
            finally
            {
                IsAnalyzingApps = false;
            }
        }

        private async Task DoAnalyzeFoldersAsync()
        {
            IsAnalyzingFolders = true;
            try
            {
                var folders = await _optimizeService.GetLargeFoldersAsync();
                Application.Current.Dispatcher.Invoke(() =>
                {
                    LargeFolders.Clear();
                    foreach (var f in folders) LargeFolders.Add(f);
                });
            }
            finally
            {
                IsAnalyzingFolders = false;
            }
        }

        private async Task DoUninstallAppAsync()
        {
            var app = SelectedApp;
            if (app == null) return;
            
            if (string.IsNullOrWhiteSpace(app.UninstallString) && string.IsNullOrWhiteSpace(app.QuietUninstallString))
            {
                MessageBox.Show($"Không tìm thấy lệnh gỡ cài đặt cho phần mềm: {app.AppName}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var result = MessageBox.Show($"Bạn có chắc chắn muốn gỡ cài đặt {app.AppName}?\n\nChú ý: Sau khi gỡ xong, hệ thống sẽ tự động quét rác để dọn dẹp phần mềm này.", "Xác nhận gỡ cài đặt", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result != MessageBoxResult.Yes) return;

            // Chạy Uninstall
            bool uninstalled = await _optimizeService.UninstallAppAsync(app);
            if (!uninstalled)
            {
                MessageBox.Show("Có lỗi xảy ra hoặc bạn đã hủy quá trình gỡ cài đặt.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Tìm rác
            var traces = await _optimizeService.FindAppTracesAsync(app);
            if (traces.Count > 0)
            {
                string tracesList = string.Join("\n", traces);
                var traceResult = MessageBox.Show($"Phát hiện các thư mục rác còn sót lại của phần mềm này:\n\n{tracesList}\n\nBạn có muốn xóa sạch sẽ các thư mục này không?", "Dọn dẹp tệp tin rác", MessageBoxButton.YesNo, MessageBoxImage.Warning);
                
                if (traceResult == MessageBoxResult.Yes)
                {
                    await _optimizeService.DeleteTracesAsync(traces);
                    MessageBox.Show("Đã dọn dẹp sạch sẽ rác phần mềm!", "Hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            else
            {
                MessageBox.Show("Đã gỡ phần mềm thành công và không phát hiện tệp tin rác sót lại.", "Hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
            }

            // Reload danh sách
            await DoAnalyzeAppsAsync();
        }
    }
}
