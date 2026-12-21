using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Microsoft.Win32;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;

namespace HoangPhucITToolkit.ViewModels
{
    public class BackupRestoreViewModel : BindableBase
    {
        private readonly IBackupRestoreService _service;

        private string _destinationPath = Directory.Exists(@"D:\") ? @"D:\" : Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        public string DestinationPath
        {
            get => _destinationPath;
            set
            {
                if (SetProperty(ref _destinationPath, value))
                {
                    UpdateSpaceSummary();
                }
            }
        }

        private string _restoreFolderPath = string.Empty;
        public string RestoreFolderPath
        {
            get => _restoreFolderPath;
            set => SetProperty(ref _restoreFolderPath, value);
        }

        private string _spaceSummary = "Đang tính dung lượng...";
        public string SpaceSummary
        {
            get => _spaceSummary;
            set => SetProperty(ref _spaceSummary, value);
        }

        private string _manifestSummary = "Chưa chọn gói sao lưu (thư mục chứa backup_manifest.json).";
        public string ManifestSummary
        {
            get => _manifestSummary;
            set => SetProperty(ref _manifestSummary, value);
        }

        private bool _overwriteExisting = false;
        public bool OverwriteExisting
        {
            get => _overwriteExisting;
            set => SetProperty(ref _overwriteExisting, value);
        }

        private bool _isBusy = false;
        public bool IsBusy
        {
            get => _isBusy;
            set
            {
                if (SetProperty(ref _isBusy, value))
                {
                    StartBackupCommand.RaiseCanExecuteChanged();
                    StartRestoreCommand.RaiseCanExecuteChanged();
                    ScanItemsCommand.RaiseCanExecuteChanged();
                }
            }
        }

        private string _logOutput = "Sẵn sàng.\nChọn các hạng mục dữ liệu cá nhân cần sao lưu trước khi cài lại Windows.";
        public string LogOutput
        {
            get => _logOutput;
            set => SetProperty(ref _logOutput, value);
        }

        public ObservableCollection<BackupItemOption> BackupItems { get; } = new();
        public ObservableCollection<BackupItemOption> RestoreItems { get; } = new();
        private BackupManifest? _loadedManifest;

        public DelegateCommand ScanItemsCommand { get; }
        public DelegateCommand BrowseDestinationCommand { get; }
        public DelegateCommand StartBackupCommand { get; }
        public DelegateCommand BrowseRestoreFolderCommand { get; }
        public DelegateCommand LoadManifestCommand { get; }
        public DelegateCommand StartRestoreCommand { get; }
        public DelegateCommand ViewManifestDetailsCommand { get; }

        public BackupRestoreViewModel(IBackupRestoreService service)
        {
            _service = service;

            ScanItemsCommand = new DelegateCommand(ExecuteScanItems, () => !IsBusy);
            BrowseDestinationCommand = new DelegateCommand(ExecuteBrowseDestination);
            StartBackupCommand = new DelegateCommand(ExecuteStartBackup, () => !IsBusy);
            BrowseRestoreFolderCommand = new DelegateCommand(ExecuteBrowseRestoreFolder);
            LoadManifestCommand = new DelegateCommand(ExecuteLoadManifest);
            StartRestoreCommand = new DelegateCommand(ExecuteStartRestore, () => !IsBusy);
            ViewManifestDetailsCommand = new DelegateCommand(ExecuteViewManifestDetails);

            ExecuteScanItems();
        }

        private async void ExecuteScanItems()
        {
            IsBusy = true;
            LogOutput = "Đang quét dữ liệu cá nhân trên máy hiện tại...\n";
            try
            {
                BackupItems.Clear();
                var items = await _service.DiscoverBackupItemsAsync();
                foreach (var item in items)
                {
                    item.PropertyChanged += (s, e) =>
                    {
                        if (e.PropertyName == nameof(BackupItemOption.IsSelected))
                            UpdateSpaceSummary();
                    };
                    BackupItems.Add(item);
                }
                UpdateSpaceSummary();
                LogOutput += $"Đã quét xong {BackupItems.Count(i => i.Exists)}/{BackupItems.Count} hạng mục có dữ liệu.\n";
            }
            catch (Exception ex)
            {
                LogOutput += $"[Lỗi quét dữ liệu]: {ex.Message}\n";
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void UpdateSpaceSummary()
        {
            long selectedBytes = BackupItems.Where(i => i.IsSelected && i.Exists).Sum(i => i.EstimatedBytes);
            long freeBytes = _service.GetAvailableFreeSpaceBytes(DestinationPath);
            string needText = _service.FormatBytes(selectedBytes);
            string freeText = freeBytes >= 0 ? _service.FormatBytes(freeBytes) : "Không xác định (ổ mạng)";
            if (freeBytes >= 0 && selectedBytes > freeBytes)
            {
                SpaceSummary = $"Cần: {needText}  |  Còn trống ở đích: {freeText}  (KHÔNG ĐỦ DUNG LƯỢNG!)";
            }
            else
            {
                SpaceSummary = $"Dự kiến sao lưu: {needText}  |  Còn trống ở đích: {freeText}";
            }
        }

        private void ExecuteBrowseDestination()
        {
            var dlg = new OpenFolderDialog
            {
                Title = "Chọn thư mục / ổ đĩa lưu bản sao lưu (khuyên dùng ổ D:\\ hoặc USB)"
            };
            if (Directory.Exists(DestinationPath)) dlg.InitialDirectory = DestinationPath;
            if (dlg.ShowDialog() == true)
            {
                DestinationPath = dlg.FolderName;
            }
        }

        private async void ExecuteStartBackup()
        {
            if (string.IsNullOrWhiteSpace(DestinationPath) || !Directory.Exists(DestinationPath))
            {
                MessageBox.Show("Thư mục đích không tồn tại. Vui lòng chọn ổ đĩa hoặc thư mục hợp lệ.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            long selectedBytes = BackupItems.Where(i => i.IsSelected && i.Exists).Sum(i => i.EstimatedBytes);
            long freeBytes = _service.GetAvailableFreeSpaceBytes(DestinationPath);
            if (freeBytes >= 0 && selectedBytes > freeBytes)
            {
                MessageBox.Show($"Ổ đích không đủ dung lượng trống!\nCần: {_service.FormatBytes(selectedBytes)}\nCòn trống: {_service.FormatBytes(freeBytes)}", "Thiếu dung lượng", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var conflicts = _service.FindRunningConflictApps(BackupItems);
            if (conflicts.Count > 0)
            {
                var ans = MessageBox.Show(
                    $"Các ứng dụng sau đang chạy và có thể khóa file dữ liệu:\n- {string.Join(", ", conflicts)}\n\nNên đóng chúng trước khi sao lưu. Bạn vẫn muốn tiếp tục?",
                    "Cảnh báo ứng dụng đang mở",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (ans != MessageBoxResult.Yes) return;
            }

            IsBusy = true;
            LogOutput = $"Bắt đầu sao lưu vào: {DestinationPath}\n";
            var progress = new Progress<string>(line => LogOutput += line + "\n");

            try
            {
                var (ok, folderPath, _) = await _service.RunBackupAsync(DestinationPath, BackupItems, progress);
                if (!string.IsNullOrEmpty(folderPath))
                {
                    RestoreFolderPath = folderPath;
                    ExecuteLoadManifest();
                }

                MessageBox.Show(
                    ok ? $"Sao lưu hoàn tất tại:\n{folderPath}" : $"Sao lưu kết thúc nhưng có cảnh báo một số file đang bị khóa.\nĐường dẫn: {folderPath}",
                    "Kết quả Sao lưu",
                    MessageBoxButton.OK,
                    ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            finally
            {
                IsBusy = false;
            }
        }

        private void ExecuteBrowseRestoreFolder()
        {
            var dlg = new OpenFolderDialog
            {
                Title = "Chọn thư mục gói sao lưu (HP_Backup_...)"
            };
            if (Directory.Exists(RestoreFolderPath)) dlg.InitialDirectory = RestoreFolderPath;
            else if (Directory.Exists(DestinationPath)) dlg.InitialDirectory = DestinationPath;

            if (dlg.ShowDialog() == true)
            {
                RestoreFolderPath = dlg.FolderName;
                ExecuteLoadManifest();
            }
        }

        private async void ExecuteLoadManifest()
        {
            RestoreItems.Clear();
            _loadedManifest = null;
            if (string.IsNullOrWhiteSpace(RestoreFolderPath) || !Directory.Exists(RestoreFolderPath))
            {
                ManifestSummary = "Thư mục gói sao lưu không tồn tại.";
                return;
            }

            try
            {
                var manifest = await _service.LoadManifestAsync(RestoreFolderPath);
                if (manifest == null)
                {
                    ManifestSummary = "Không tìm thấy file backup_manifest.json trong thư mục này!";
                    return;
                }

                _loadedManifest = manifest;
                ManifestSummary = $"Máy cũ: {manifest.MachineName}  |  User cũ: {manifest.UserName}  |  Ngày sao lưu: {manifest.CreatedAt:dd/MM/yyyy HH:mm}  |  Phần mềm: {manifest.InstalledApps.Count}";

                foreach (var item in manifest.Items.Where(i => !i.IsVirtualMetadata))
                {
                    RestoreItems.Add(new BackupItemOption
                    {
                        Key = item.Key,
                        DisplayName = item.DisplayName,
                        Description = $"{item.Status} - {item.Note}",
                        RelativeBackupPath = item.RelativePath,
                        IsFolder = item.IsFolder,
                        EstimatedBytes = item.EstimatedBytes,
                        SizeDisplay = _service.FormatBytes(item.EstimatedBytes),
                        Exists = true,
                        IsSelected = true
                    });
                }
            }
            catch (Exception ex)
            {
                ManifestSummary = $"Lỗi đọc manifest: {ex.Message}";
            }
        }

        private void ExecuteViewManifestDetails()
        {
            if (_loadedManifest == null)
            {
                LogOutput = "Chưa nạp gói sao lưu nào để xem danh sách phần mềm & ổ mạng.\n";
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine($"=== THÔNG TIN GÓI SAO LƯU ({_loadedManifest.MachineName} / {_loadedManifest.UserName}) ===");
            sb.AppendLine("--- Ổ đĩa mạng đã kết nối trước đây ---");
            if (_loadedManifest.MappedDrives.Count == 0) sb.AppendLine("(Không có)");
            else foreach (var d in _loadedManifest.MappedDrives) sb.AppendLine("  " + d);

            sb.AppendLine($"\n--- Danh sách phần mềm đã cài ({_loadedManifest.InstalledApps.Count}) ---");
            foreach (var app in _loadedManifest.InstalledApps) sb.AppendLine("  - " + app);

            LogOutput = sb.ToString();
        }

        private async void ExecuteStartRestore()
        {
            if (_loadedManifest == null || string.IsNullOrWhiteSpace(RestoreFolderPath))
            {
                MessageBox.Show("Vui lòng chọn thư mục gói sao lưu hợp lệ trước khi phục hồi.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var confirm = MessageBox.Show(
                $"Phục hồi dữ liệu từ:\n{RestoreFolderPath}\n\nVề User hiện tại: {Environment.UserName}\nChế độ: {(OverwriteExisting ? "Ghi đè nếu bản backup mới hơn" : "Chỉ bổ sung file chưa có (An toàn)")}\n\nTiếp tục?",
                "Xác nhận Phục hồi",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            if (confirm != MessageBoxResult.Yes) return;

            IsBusy = true;
            LogOutput = "Đang phục hồi dữ liệu về máy hiện tại...\n";
            var progress = new Progress<string>(line => LogOutput += line + "\n");

            try
            {
                var (ok, _) = await _service.RunRestoreAsync(RestoreFolderPath, _loadedManifest, RestoreItems, OverwriteExisting, progress);
                MessageBox.Show(
                    ok ? "Phục hồi dữ liệu hoàn tất!" : "Phục hồi hoàn tất nhưng có cảnh báo một số file đang mở hoặc lỗi nhỏ. Xem khung Log để biết chi tiết.",
                    "Kết quả Phục hồi",
                    MessageBoxButton.OK,
                    ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
            finally
            {
                IsBusy = false;
            }
        }
    }
}
