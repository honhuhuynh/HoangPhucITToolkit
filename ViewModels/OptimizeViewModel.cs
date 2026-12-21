using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Linq;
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

        #region Drive C Metrics Banner
        private string _driveUsageText = "Đang đọc thông số ổ C:...";
        public string DriveUsageText
        {
            get => _driveUsageText;
            set => SetProperty(ref _driveUsageText, value);
        }

        private string _driveFreeBadgeText = "--% TRỐNG";
        public string DriveFreeBadgeText
        {
            get => _driveFreeBadgeText;
            set => SetProperty(ref _driveFreeBadgeText, value);
        }

        private string _driveFreeBadgeBackground = "#E8F5E9";
        public string DriveFreeBadgeBackground
        {
            get => _driveFreeBadgeBackground;
            set => SetProperty(ref _driveFreeBadgeBackground, value);
        }

        private string _driveFreeBadgeForeground = "#2E7D32";
        public string DriveFreeBadgeForeground
        {
            get => _driveFreeBadgeForeground;
            set => SetProperty(ref _driveFreeBadgeForeground, value);
        }

        private double _driveUsedPercentage = 0;
        public double DriveUsedPercentage
        {
            get => _driveUsedPercentage;
            set => SetProperty(ref _driveUsedPercentage, value);
        }

        private string _driveProgressBarColor = "#2E7D32";
        public string DriveProgressBarColor
        {
            get => _driveProgressBarColor;
            set => SetProperty(ref _driveProgressBarColor, value);
        }
        #endregion

        #region Tab 1: Dọn Dẹp An Toàn
        private ObservableCollection<JunkItemModel> _junkItems = new();
        public ObservableCollection<JunkItemModel> JunkItems
        {
            get => _junkItems;
            set => SetProperty(ref _junkItems, value);
        }

        private string _cleanableSummaryText = "Tổng dung lượng có thể giải phóng: 0 MB";
        public string CleanableSummaryText
        {
            get => _cleanableSummaryText;
            set => SetProperty(ref _cleanableSummaryText, value);
        }

        private bool _isScanningJunk;
        public bool IsScanningJunk
        {
            get => _isScanningJunk;
            set => SetProperty(ref _isScanningJunk, value);
        }

        private bool _isCleaningJunk;
        public bool IsCleaningJunk
        {
            get => _isCleaningJunk;
            set => SetProperty(ref _isCleaningJunk, value);
        }

        private string _cleanupOutput = "Nhật ký dọn dẹp sẵn sàng. Bấm 'Quét Rác' để bắt đầu kiểm tra.\n";
        public string CleanupOutput
        {
            get => _cleanupOutput;
            set => SetProperty(ref _cleanupOutput, value);
        }

        public DelegateCommand ScanJunkCommand { get; }
        public DelegateCommand CleanSelectedJunkCommand { get; }
        #endregion

        #region Tab 2: Phân Tích File Lớn & Thư Mục
        private string _customFolderPath = @"C:\";
        public string CustomFolderPath
        {
            get => _customFolderPath;
            set => SetProperty(ref _customFolderPath, value);
        }

        private ObservableCollection<FolderUsageModel> _largeFolders = new();
        public ObservableCollection<FolderUsageModel> LargeFolders
        {
            get => _largeFolders;
            set => SetProperty(ref _largeFolders, value);
        }

        private FolderUsageModel? _selectedFolder;
        public FolderUsageModel? SelectedFolder
        {
            get => _selectedFolder;
            set => SetProperty(ref _selectedFolder, value);
        }

        private bool _isAnalyzingFolders;
        public bool IsAnalyzingFolders
        {
            get => _isAnalyzingFolders;
            set => SetProperty(ref _isAnalyzingFolders, value);
        }

        private string _largeFilesStatusText = "Bấm 'Quét File Lớn' để tìm các file > 300 MB hoặc chọn thư mục để duyệt.";
        public string LargeFilesStatusText
        {
            get => _largeFilesStatusText;
            set => SetProperty(ref _largeFilesStatusText, value);
        }

        private int _selectedItemsCount = 0;
        public int SelectedItemsCount
        {
            get => _selectedItemsCount;
            set => SetProperty(ref _selectedItemsCount, value);
        }

        private string _selectedItemsTotalSizeText = "0 MB";
        public string SelectedItemsTotalSizeText
        {
            get => _selectedItemsTotalSizeText;
            set => SetProperty(ref _selectedItemsTotalSizeText, value);
        }

        public DelegateCommand ScanLargeFilesCommand { get; }
        public DelegateCommand AnalyzeCustomFolderCommand { get; }
        public DelegateCommand BrowseFolderCommand { get; }
        public DelegateCommand GoUpCommand { get; }
        public DelegateCommand OpenFolderCommand { get; }
        public DelegateCommand DeleteFolderCommand { get; }
        public DelegateCommand SelectAllFoldersCommand { get; }
        public DelegateCommand DeselectAllFoldersCommand { get; }
        public DelegateCommand DrillDownCommand { get; }
        #endregion

        #region Tab 3: Tối Ưu Hệ Thống
        private string _hibernateStatusText = "Trạng thái: Đang kiểm tra...";
        public string HibernateStatusText
        {
            get => _hibernateStatusText;
            set => SetProperty(ref _hibernateStatusText, value);
        }

        private string _hibernateStatusForeground = "#FF8F00";
        public string HibernateStatusForeground
        {
            get => _hibernateStatusForeground;
            set => SetProperty(ref _hibernateStatusForeground, value);
        }

        private string _hibernateButtonText = "Tắt Hibernate (Tiết kiệm ~6.4 GB)";
        public string HibernateButtonText
        {
            get => _hibernateButtonText;
            set => SetProperty(ref _hibernateButtonText, value);
        }

        private string _hibernateButtonBackground = "#D32F2F";
        public string HibernateButtonBackground
        {
            get => _hibernateButtonBackground;
            set => SetProperty(ref _hibernateButtonBackground, value);
        }

        private bool _isHibernateOn;
        public bool IsHibernateOn
        {
            get => _isHibernateOn;
            set => SetProperty(ref _isHibernateOn, value);
        }

        public DelegateCommand ToggleHibernateCommand { get; }
        public DelegateCommand LaunchCleanmgrCommand { get; }
        public DelegateCommand LaunchStorageSenseCommand { get; }
        #endregion

        #region Tab 4: Quản Lý Phần Mềm Đã Cài
        private ObservableCollection<AppUsageModel> _installedApps = new();
        public ObservableCollection<AppUsageModel> InstalledApps
        {
            get => _installedApps;
            set => SetProperty(ref _installedApps, value);
        }

        private AppUsageModel? _selectedApp;
        public AppUsageModel? SelectedApp
        {
            get => _selectedApp;
            set => SetProperty(ref _selectedApp, value);
        }

        private bool _isAnalyzingApps;
        public bool IsAnalyzingApps
        {
            get => _isAnalyzingApps;
            set => SetProperty(ref _isAnalyzingApps, value);
        }

        public DelegateCommand AnalyzeAppsCommand { get; }
        public DelegateCommand UninstallAppCommand { get; }
        #endregion

        public OptimizeViewModel(IOptimizeService optimizeService)
        {
            _optimizeService = optimizeService;

            // Tab 1 Commands
            ScanJunkCommand = new DelegateCommand(async () => await DoScanJunkAsync());
            CleanSelectedJunkCommand = new DelegateCommand(async () => await DoCleanSelectedJunkAsync());

            // Tab 2 Commands
            ScanLargeFilesCommand = new DelegateCommand(async () => await DoScanLargeFilesAsync());
            AnalyzeCustomFolderCommand = new DelegateCommand(async () => await DoAnalyzeCustomFolderAsync());
            BrowseFolderCommand = new DelegateCommand(DoBrowseFolder);
            GoUpCommand = new DelegateCommand(async () => await DoGoUpAsync());
            OpenFolderCommand = new DelegateCommand(DoOpenFolder);
            DeleteFolderCommand = new DelegateCommand(DoDeleteFolder);
            SelectAllFoldersCommand = new DelegateCommand(DoSelectAllFolders);
            DeselectAllFoldersCommand = new DelegateCommand(DoDeselectAllFolders);
            DrillDownCommand = new DelegateCommand(async () => await DoDrillDownAsync());

            // Tab 3 Commands
            ToggleHibernateCommand = new DelegateCommand(async () => await DoToggleHibernateAsync());
            LaunchCleanmgrCommand = new DelegateCommand(() => _optimizeService.LaunchCleanmgr());
            LaunchStorageSenseCommand = new DelegateCommand(() => _optimizeService.LaunchStorageSense());

            // Tab 4 Commands
            AnalyzeAppsCommand = new DelegateCommand(async () => await DoAnalyzeAppsAsync());
            UninstallAppCommand = new DelegateCommand(async () => await DoUninstallAppAsync());

            InitJunkItems();
            RefreshDiskInfo();
            CheckHibernateStatus();

            // Auto initial scans
            _ = DoScanJunkAsync();
            _ = LoadInitialFoldersAsync();
            _ = DoAnalyzeAppsAsync();
        }

        private void InitJunkItems()
        {
            JunkItems = new ObservableCollection<JunkItemModel>
            {
                new JunkItemModel
                {
                    Key = "user_temp",
                    Name = "File tạm người dùng (%TEMP%)",
                    Description = "Tập tin tạm thời của các phần mềm đang hoặc đã sử dụng.",
                    IsChecked = true
                },
                new JunkItemModel
                {
                    Key = "win_temp",
                    Name = "File tạm hệ điều hành (Windows Temp)",
                    Description = "File tạm thời được Windows tạo trong quá trình hoạt động.",
                    IsChecked = true
                },
                new JunkItemModel
                {
                    Key = "browser_cache",
                    Name = "Bộ nhớ đệm trình duyệt (Chrome, Edge Cache)",
                    Description = "Hình ảnh, file mã nguồn web tạm lưu trữ khi duyệt web.",
                    IsChecked = true
                },
                new JunkItemModel
                {
                    Key = "crash_dumps",
                    Name = "Báo cáo lỗi & Crash Dumps (WER / Minidumps)",
                    Description = "File lưu lỗi ứng dụng khi phần mềm bị đóng đột ngột hoặc crash.",
                    IsChecked = true
                },
                new JunkItemModel
                {
                    Key = "thumb_cache",
                    Name = "Bộ đệm hình thu nhỏ (Thumbnail Cache)",
                    Description = "Bộ đệm xem trước icon hình ảnh và video trong Windows Explorer.",
                    IsChecked = true
                },
                new JunkItemModel
                {
                    Key = "soft_dist",
                    Name = "Bản tải Windows Update đã xong (SoftwareDistribution)",
                    Description = "Tệp cài đặt bản vá Windows đã tải về và cài đặt hoàn tất.",
                    IsChecked = true
                },
                new JunkItemModel
                {
                    Key = "recycle_bin",
                    Name = "Thùng rác hệ thống (Recycle Bin)",
                    Description = "Tập tin đã xóa tạm thời đang nằm trong Thùng rác của máy.",
                    IsChecked = false
                }
            };

            foreach (var item in JunkItems)
            {
                item.PropertyChanged += (s, e) =>
                {
                    if (e.PropertyName == nameof(JunkItemModel.IsChecked) || e.PropertyName == nameof(JunkItemModel.SizeBytes))
                    {
                        UpdateCleanableSummary();
                    }
                };
            }
        }

        private void RefreshDiskInfo()
        {
            var (total, used, free) = _optimizeService.GetDiskCUsage();
            if (total <= 0) return;

            double totalGB = total / (1024.0 * 1024.0 * 1024.0);
            double usedGB = used / (1024.0 * 1024.0 * 1024.0);
            double freeGB = free / (1024.0 * 1024.0 * 1024.0);
            double usedPct = (used / (double)total) * 100.0;
            double freePct = (free / (double)total) * 100.0;

            DriveUsageText = $"Đã dùng: {usedGB:F1} GB / {totalGB:F1} GB ({usedPct:F1}%) | Còn trống: {freeGB:F1} GB";
            DriveFreeBadgeText = $"{freePct:F1}% TRỐNG";
            DriveUsedPercentage = usedPct;

            if (freePct < 15.0)
            {
                DriveProgressBarColor = "#D32F2F";
                DriveFreeBadgeBackground = "#FFEBEE";
                DriveFreeBadgeForeground = "#C62828";
            }
            else if (freePct < 25.0)
            {
                DriveProgressBarColor = "#FFA000";
                DriveFreeBadgeBackground = "#FFF3E0";
                DriveFreeBadgeForeground = "#E65100";
            }
            else
            {
                DriveProgressBarColor = "#2E7D32";
                DriveFreeBadgeBackground = "#E8F5E9";
                DriveFreeBadgeForeground = "#2E7D32";
            }
        }

        private void UpdateCleanableSummary()
        {
            long totalBytes = JunkItems.Where(i => i.IsChecked).Sum(i => i.SizeBytes);
            double mb = totalBytes / (1024.0 * 1024.0);
            if (mb >= 1024.0)
            {
                CleanableSummaryText = $"Tổng dung lượng có thể giải phóng: {mb / 1024.0:F2} GB";
            }
            else
            {
                CleanableSummaryText = $"Tổng dung lượng có thể giải phóng: {mb:F1} MB";
            }
        }

        private async Task DoScanJunkAsync()
        {
            if (IsScanningJunk || IsCleaningJunk) return;

            IsScanningJunk = true;
            CleanupOutput += $"\n[{DateTime.Now:HH:mm:ss}] Bắt đầu quét kiểm tra file rác an toàn trên ổ C...\n";

            try
            {
                var sizes = await _optimizeService.ScanJunkSizesAsync();
                foreach (var item in JunkItems)
                {
                    if (sizes.TryGetValue(item.Key, out long sz))
                    {
                        item.SizeBytes = sz;
                    }
                }
                UpdateCleanableSummary();
                CleanupOutput += $"[{DateTime.Now:HH:mm:ss}] Quét hoàn tất! Hãy tích chọn các mục muốn dọn và bấm 'Dọn Dẹp Ngay'.\n";
            }
            catch (Exception ex)
            {
                CleanupOutput += $"[-] Lỗi khi quét: {ex.Message}\n";
            }
            finally
            {
                IsScanningJunk = false;
            }
        }

        private async Task DoCleanSelectedJunkAsync()
        {
            if (IsScanningJunk || IsCleaningJunk) return;

            var selected = JunkItems.Where(i => i.IsChecked).ToList();
            if (!selected.Any())
            {
                MessageBox.Show("Vui lòng tích chọn ít nhất 1 mục để dọn dẹp!", "Thông Báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            long estBytes = selected.Sum(i => i.SizeBytes);
            double estMB = estBytes / (1024.0 * 1024.0);
            string estStr = estMB >= 1024.0 ? $"{estMB / 1024.0:F2} GB" : $"{estMB:F1} MB";

            var confirm = MessageBox.Show(
                $"Anh có chắc chắn muốn dọn dẹp các mục đã chọn?\n\nƯớc tính giải phóng: {estStr}",
                "Xác Nhận Dọn Rác", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            IsCleaningJunk = true;
            CleanupOutput += $"\n--- Bắt đầu dọn dẹp lúc {DateTime.Now:HH:mm:ss} ---\n";

            try
            {
                var progress = new Progress<string>(msg =>
                {
                    Application.Current.Dispatcher.Invoke(() => CleanupOutput += msg);
                });

                var selectedKeys = selected.Select(s => s.Key).ToList();
                long freedBytes = await _optimizeService.CleanSelectedJunkAsync(selectedKeys, progress);
                double freedMB = freedBytes / (1024.0 * 1024.0);
                string freedStr = freedMB >= 1024.0 ? $"{freedMB / 1024.0:F2} GB" : $"{freedMB:F1} MB";

                CleanupOutput += $"\n[HOÀN TẤT] Đã giải phóng thành công: {freedStr} dung lượng ổ C!\n";
                RefreshDiskInfo();
                MessageBox.Show($"Đã dọn dẹp thành công!\nGiải phóng: {freedStr}.", "Hoàn Tất", MessageBoxButton.OK, MessageBoxImage.Information);

                // Tự động quét lại dung lượng còn lại
                _ = DoScanJunkAsync();
            }
            catch (Exception ex)
            {
                CleanupOutput += $"[-] Lỗi trong quá trình dọn dẹp: {ex.Message}\n";
            }
            finally
            {
                IsCleaningJunk = false;
            }
        }

        #region Tab 2 Methods
        
        private async Task DoDrillDownAsync()
        {
            var folder = SelectedFolder;
            if (folder == null || string.IsNullOrWhiteSpace(folder.Path)) return;
            if (Directory.Exists(folder.Path))
            {
                CustomFolderPath = folder.Path;
                await DoAnalyzeCustomFolderAsync();
            }
        }

        
        private async Task LoadInitialFoldersAsync()
        {
            IsAnalyzingFolders = true;
            try
            {
                var folders = await _optimizeService.GetLargeFoldersAsync();
                Application.Current?.Dispatcher?.Invoke(() =>
                {
                    LargeFolders.Clear();
                    foreach (var f in folders)
                    {
                        f.PropertyChanged += OnFolderSelectionChanged;
                        LargeFolders.Add(f);
                    }
                    UpdateSelectionMetrics();
                });
                LargeFilesStatusText = $"Đã tải các thư mục mặc định ({folders.Count} thư mục). Bấm 'Quét File Lớn' để tìm các file > 300 MB.";
            }
            catch { }
            finally
            {
                IsAnalyzingFolders = false;
            }
        }

        private async Task DoScanLargeFilesAsync()
        {
            IsAnalyzingFolders = true;
            LargeFilesStatusText = "Đang quét các file lớn (> 300 MB) trong Downloads, Desktop, Tài liệu, Videos...";
            LargeFolders.Clear();

            try
            {
                var files = await _optimizeService.ScanLargeFilesAsync();
                Application.Current?.Dispatcher?.Invoke(() =>
                {
                    LargeFolders.Clear();
                    foreach (var f in files)
                    {
                        f.PropertyChanged += OnFolderSelectionChanged;
                        LargeFolders.Add(f);
                    }
                    UpdateSelectionMetrics();
                });
                LargeFilesStatusText = $"Tìm thấy {files.Count} file lớn (> 300 MB). Bạn có thể tích chọn nhiều file để xóa.";
            }
            catch (Exception ex)
            {
                LargeFilesStatusText = $"Lỗi khi quét: {ex.Message}";
            }
            finally
            {
                IsAnalyzingFolders = false;
            }
        }

        private async Task DoAnalyzeCustomFolderAsync()
        {
            if (string.IsNullOrWhiteSpace(CustomFolderPath) || !Directory.Exists(CustomFolderPath))
                return;

            IsAnalyzingFolders = true;
            LargeFilesStatusText = $"Đang phân tích thư mục: {CustomFolderPath}...";
            LargeFolders.Clear();

            try
            {
                var items = await _optimizeService.AnalyzeCustomFolderAsync(CustomFolderPath);
                foreach (var item in items)
                {
                    item.PropertyChanged += OnFolderSelectionChanged;
                    LargeFolders.Add(item);
                }

                UpdateSelectionMetrics();
                LargeFilesStatusText = $"Tìm thấy {items.Count} mục trong {CustomFolderPath}. Tích chọn để thao tác.";
            }
            catch (Exception ex)
            {
                LargeFilesStatusText = $"Lỗi khi phân tích: {ex.Message}";
            }
            finally
            {
                IsAnalyzingFolders = false;
            }
        }

        private void OnFolderSelectionChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(FolderUsageModel.IsSelected))
            {
                UpdateSelectionMetrics();
            }
        }

        private void UpdateSelectionMetrics()
        {
            var selected = LargeFolders.Where(f => f.IsSelected).ToList();
            SelectedItemsCount = selected.Count;

            double totalMB = selected.Sum(f => f.SizeMB);
            if (totalMB >= 1024.0)
            {
                SelectedItemsTotalSizeText = $"{totalMB / 1024.0:F2} GB";
            }
            else
            {
                SelectedItemsTotalSizeText = $"{totalMB:F1} MB";
            }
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

        private async Task DoGoUpAsync()
        {
            if (string.IsNullOrWhiteSpace(CustomFolderPath)) return;
            try
            {
                var parent = Directory.GetParent(CustomFolderPath);
                if (parent != null)
                {
                    CustomFolderPath = parent.FullName;
                    await DoAnalyzeCustomFolderAsync();
                }
            }
            catch { }
        }

        private void DoSelectAllFolders()
        {
            foreach (var f in LargeFolders)
            {
                f.IsSelected = true;
            }
            UpdateSelectionMetrics();
        }

        private void DoDeselectAllFolders()
        {
            foreach (var f in LargeFolders)
            {
                f.IsSelected = false;
            }
            UpdateSelectionMetrics();
        }

        private void DoOpenFolder()
        {
            var folder = SelectedFolder ?? LargeFolders.FirstOrDefault(f => f.IsSelected);
            if (folder == null || string.IsNullOrWhiteSpace(folder.Path)) return;

            try
            {
                if (File.Exists(folder.Path))
                {
                    System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{folder.Path}\"");
                }
                else if (Directory.Exists(folder.Path))
                {
                    System.Diagnostics.Process.Start("explorer.exe", $"\"{folder.Path}\"");
                }
            }
            catch { }
        }

        private void DoDeleteFolder()
        {
            var selectedItems = LargeFolders.Where(f => f.IsSelected).ToList();
            if (!selectedItems.Any() && SelectedFolder != null)
            {
                selectedItems.Add(SelectedFolder);
            }

            if (!selectedItems.Any())
            {
                MessageBox.Show("Vui lòng tích chọn ít nhất 1 file hoặc thư mục để xóa.", "Thông Báo", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            double totalMB = selectedItems.Sum(f => f.SizeMB);
            string sizeStr = totalMB >= 1024.0 ? $"{totalMB / 1024.0:F2} GB" : $"{totalMB:F1} MB";

            string msg;
            if (selectedItems.Count == 1)
            {
                var item = selectedItems[0];
                string name = Path.GetFileName(item.Path).ToLower();
                if (name == "hiberfil.sys")
                {
                    var hResult = MessageBox.Show(
                        "hiberfil.sys là file hệ thống dùng cho tính năng Ngủ đông (Hibernation). Việc xoá file này thủ công sẽ bị Windows chặn.\n\nBạn có muốn tắt tính năng Hibernation ở Tab 'Tối Ưu Hệ Thống' để giải phóng file này không?",
                        "Xử lý hiberfil.sys", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    return;
                }

                msg = $"CẢNH BÁO: Bạn có chắc chắn muốn XÓA VĨNH VIỄN file/thư mục này không?\n\n- Tên: {item.FolderName}\n- Dung lượng: {sizeStr}\n- Đường dẫn: {item.Path}";
            }
            else
            {
                var sample = string.Join("\n", selectedItems.Take(4).Select(f => $"• {f.FolderName} ({f.SizeDisplay})"));
                if (selectedItems.Count > 4) sample += $"\n... và {selectedItems.Count - 4} mục khác.";
                msg = $"CẢNH BÁO: Bạn có chắc chắn muốn XÓA VĨNH VIỄN {selectedItems.Count} mục đã chọn không?\n\nTổng dung lượng giải phóng: {sizeStr}\n\nDanh sách:\n{sample}";
            }

            if (MessageBox.Show(msg, $"Xác Nhận Xóa {selectedItems.Count} Mục", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;

            int deleted = 0;
            var errors = new List<string>();

            foreach (var item in selectedItems)
            {
                try
                {
                    string p = item.Path;
                    if (Directory.Exists(p))
                    {
                        Directory.Delete(p, true);
                    }
                    else if (File.Exists(p))
                    {
                        File.SetAttributes(p, FileAttributes.Normal);
                        File.Delete(p);
                    }
                    LargeFolders.Remove(item);
                    deleted++;
                }
                catch (Exception ex)
                {
                    errors.Add($"{item.FolderName}: {ex.Message}");
                }
            }

            RefreshDiskInfo();
            UpdateSelectionMetrics();

            if (errors.Any())
            {
                MessageBox.Show($"Đã xóa thành công {deleted}/{selectedItems.Count} mục (Giải phóng: {sizeStr}).\nCó {errors.Count} mục không thể xóa do đang bị khóa.", "Kết Quả", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            else
            {
                MessageBox.Show($"Đã xóa vĩnh viễn {deleted} mục thành công!\nGiải phóng: {sizeStr} dung lượng ổ C.", "Hoàn Tất", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
        #endregion

        #region Tab 3 Methods (Hibernate & Tools)
        private void CheckHibernateStatus()
        {
            var (isOn, sizeBytes) = _optimizeService.GetHibernateStatus();
            IsHibernateOn = isOn;

            if (isOn)
            {
                double gb = sizeBytes / (1024.0 * 1024.0 * 1024.0);
                HibernateStatusText = $"Trạng thái: Đang BẬT (Dung lượng: {gb:F1} GB)";
                HibernateStatusForeground = "#E65100";
                HibernateButtonText = $"Tắt Hibernate (Thu hồi {gb:F1} GB)";
                HibernateButtonBackground = "#D32F2F";
            }
            else
            {
                HibernateStatusText = "Trạng thái: ĐÃ TẮT (Tiết kiệm thành công dung lượng ổ C)";
                HibernateStatusForeground = "#2E7D32";
                HibernateButtonText = "Bật Lại Hibernate";
                HibernateButtonBackground = "#1976D2";
            }
        }

        private async Task DoToggleHibernateAsync()
        {
            bool willEnable = !IsHibernateOn;
            string actStr = willEnable ? "bật lại" : "tắt";

            var confirm = MessageBox.Show(
                $"Bạn có chắc chắn muốn {actStr} tính năng Hibernate (Ngủ đông) không?",
                "Xác Nhận Thay Đổi Hibernate", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (confirm != MessageBoxResult.Yes) return;

            bool ok = await _optimizeService.ToggleHibernateAsync(willEnable);
            if (ok)
            {
                await Task.Delay(1500);
                CheckHibernateStatus();
                RefreshDiskInfo();
                MessageBox.Show($"Đã {actStr} tính năng Hibernate thành công!", "Hoàn Tất", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Không thể thay đổi trạng thái Hibernate (cần quyền Quản trị viên Administrator).", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
        #endregion

        #region Tab 4 Methods (Apps)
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

        private async Task DoUninstallAppAsync()
        {
            var app = SelectedApp;
            if (app == null) return;

            if (string.IsNullOrWhiteSpace(app.UninstallString) && string.IsNullOrWhiteSpace(app.QuietUninstallString))
            {
                MessageBox.Show($"Không tìm thấy lệnh gỡ cài đặt cho phần mềm: {app.AppName}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            var result = MessageBox.Show(
                $"Bạn có chắc chắn muốn gỡ cài đặt {app.AppName}?\n\nSau khi gỡ, hệ thống sẽ tự động tìm và dọn dẹp các thư mục rác còn sót lại.",
                "Xác Nhận Gỡ Cài Đặt", MessageBoxButton.YesNo, MessageBoxImage.Question);

            if (result != MessageBoxResult.Yes) return;

            bool uninstalled = await _optimizeService.UninstallAppAsync(app);
            if (!uninstalled)
            {
                MessageBox.Show("Có lỗi xảy ra hoặc bạn đã hủy quá trình gỡ cài đặt.", "Thông Báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var traces = await _optimizeService.FindAppTracesAsync(app);
            if (traces.Count > 0)
            {
                string tracesList = string.Join("\n", traces);
                var traceResult = MessageBox.Show(
                    $"Phát hiện các thư mục rác còn sót lại của phần mềm này:\n\n{tracesList}\n\nBạn có muốn xóa sạch sẽ các thư mục này không?",
                    "Dọn Dẹp Tệp Tin Rác", MessageBoxButton.YesNo, MessageBoxImage.Warning);

                if (traceResult == MessageBoxResult.Yes)
                {
                    await _optimizeService.DeleteTracesAsync(traces);
                    MessageBox.Show("Đã dọn dẹp sạch sẽ rác phần mềm!", "Hoàn Tất", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            else
            {
                MessageBox.Show("Đã gỡ phần mềm thành công và không phát hiện tệp tin rác sót lại.", "Hoàn Tất", MessageBoxButton.OK, MessageBoxImage.Information);
            }

            RefreshDiskInfo();
            await DoAnalyzeAppsAsync();
        }
        #endregion
    }
}
