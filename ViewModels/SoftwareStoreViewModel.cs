using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using HoangPhucITToolkit.Models;

namespace HoangPhucITToolkit.ViewModels
{
    public class SoftwareStoreViewModel : BindableBase
    {
        public ObservableCollection<SoftwareItemModel> SoftwareList { get; set; }

        private bool _isInstalling;
        public bool IsInstalling { get => _isInstalling; set => SetProperty(ref _isInstalling, value); }

        private string _installStatus = string.Empty;
        public string InstallStatus { get => _installStatus; set => SetProperty(ref _installStatus, value); }

        public DelegateCommand<SoftwareItemModel> InstallCommand { get; }

        public SoftwareStoreViewModel()
        {
            SoftwareList = new ObservableCollection<SoftwareItemModel>
            {
                new SoftwareItemModel { Name = "EVKey", Description = "Bộ gõ tiếng Việt", FilePath = @"H:\05-PROGRAM\09-Setup May\Tong Hop\EVKey\EVKey64.exe", IconKind = "Keyboard", DownloadUrl = "https://evkeyvn.com/" },
                new SoftwareItemModel { Name = "Google Chrome", Description = "Trình duyệt web", FilePath = @"H:\05-PROGRAM\09-Setup May\Tong Hop\ChromeSetup.exe", IconKind = "GoogleChrome", DownloadUrl = "https://www.google.com/chrome/" },
                new SoftwareItemModel { Name = "PicPick", Description = "Chụp màn hình", FilePath = @"H:\05-PROGRAM\09-Setup May\Tong Hop\picpick_inst.exe", IconKind = "Crop", DownloadUrl = "https://picpick.app/" },
                new SoftwareItemModel { Name = "Lightshot", Description = "Chụp màn hình nhanh", FilePath = @"H:\05-PROGRAM\09-Setup May\Tong Hop\setup-lightshot.exe", IconKind = "Feather", DownloadUrl = "https://app.prntscr.com/" },
                new SoftwareItemModel { Name = "Textify", Description = "Copy text mọi nơi", FilePath = @"H:\05-PROGRAM\09-Setup May\Tong Hop\textify_setup.exe", IconKind = "Text", DownloadUrl = "https://rammichael.com/textify" },
                new SoftwareItemModel { Name = "UltraViewer", Description = "Điều khiển từ xa", FilePath = @"H:\05-PROGRAM\09-Setup May\Tong Hop\UltraViewer_setup_6.6.113_vi.exe", IconKind = "MonitorShare", DownloadUrl = "https://ultraviewer.net/" },
                new SoftwareItemModel { Name = "Zalo", Description = "Phần mềm nhắn tin", FilePath = @"H:\05-PROGRAM\09-Setup May\Tong Hop\ZaloSetup-25.6.1.exe", IconKind = "Chat", DownloadUrl = "https://zalo.me/pc" },
                new SoftwareItemModel { Name = "WinRAR", Description = "Phần mềm giải nén", FilePath = @"H:\05-PROGRAM\09-Setup May\Tong Hop\WinRar.rar", IconKind = "ZipBox", DownloadUrl = "https://www.rarlab.com/" },
                new SoftwareItemModel { Name = "PDF24 Creator", Description = "Chỉnh sửa PDF", FilePath = @"H:\05-PROGRAM\09-Setup May\PDF\pdf24-creator-11.26.1-x64.exe", IconKind = "FilePdfBox", DownloadUrl = "https://www.pdf24.org/" },
                new SoftwareItemModel { Name = "Font Window", Description = "Bộ Font cho Windows", FilePath = @"H:\05-PROGRAM\09-Setup May\Font\FONT\Font window", IconKind = "FormatFont" },
                new SoftwareItemModel { Name = "Font AutoCAD (.shx)", Description = "Copy font cad.shx vào thư mục AutoCAD", FilePath = @"H:\05-PROGRAM\09-Setup May\Font\FONT\font cad.shx", IconKind = "FormatFont" },
                new SoftwareItemModel { Name = "Font AutoCAD (Full)", Description = "Copy bộ Fonts autocad Full", FilePath = @"H:\05-PROGRAM\09-Setup May\Font\FONT\Fonts autocad Full", IconKind = "FormatFont" }
            };

            InstallCommand = new DelegateCommand<SoftwareItemModel>(InstallApp);
        }

        private string ResolvePath(string originalPath)
        {
            string relativePath = originalPath;
            if (originalPath.StartsWith(@"H:\", StringComparison.OrdinalIgnoreCase))
            {
                relativePath = originalPath.Substring(3);
            }

            // Ưu tiên tìm trong thư mục chứa file chạy (.exe)
            string localPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, relativePath);
            if (File.Exists(localPath) || Directory.Exists(localPath)) return localPath;

            return originalPath;
        }

        private void InstallApp(SoftwareItemModel app)
        {
            if (app == null) return;
            
            try
            {
                string resolvedPath = ResolvePath(app.FilePath);

                if (app.Name.StartsWith("Font AutoCAD"))
                {
                    InstallAutoCadFont(resolvedPath);
                    return;
                }

                if (app.Name == "Font Window")
                {
                    InstallWindowsFont(resolvedPath);
                    return;
                }

                if (File.Exists(resolvedPath) || Directory.Exists(resolvedPath))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = resolvedPath,
                        UseShellExecute = true
                    });
                }
                else
                {
                    if (!string.IsNullOrEmpty(app.DownloadUrl))
                    {
                        var result = MessageBox.Show($"Không tìm thấy file cài đặt cục bộ.\nBạn có muốn mở trang chủ để tải phần mềm về không?", "Chưa có file cài đặt", MessageBoxButton.YesNo, MessageBoxImage.Question);
                        if (result == MessageBoxResult.Yes)
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = app.DownloadUrl,
                                UseShellExecute = true
                            });
                        }
                    }
                    else
                    {
                        MessageBox.Show($"Không tìm thấy dữ liệu cài đặt tại:\n{resolvedPath}\n\nĐảm bảo bạn chưa xóa thư mục 05-PROGRAM.", "Lỗi Không Tìm Thấy Dữ Liệu", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Có lỗi khi mở phần mềm:\n{ex.Message}", "Lỗi Hệ Thống", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void InstallAutoCadFont(string fontSourceFolder)
        {
            try
            {
                if (!Directory.Exists(fontSourceFolder))
                {
                    MessageBox.Show($"Không tìm thấy thư mục chứa Font:\n{fontSourceFolder}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string autodeskPath = @"C:\Program Files\Autodesk";
                if (!Directory.Exists(autodeskPath))
                {
                    MessageBox.Show("Không tìm thấy thư mục cài đặt Autodesk (C:\\Program Files\\Autodesk) trên máy.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var autocadDirs = Directory.GetDirectories(autodeskPath, "AutoCAD*");
                if (autocadDirs.Length == 0)
                {
                    MessageBox.Show("Không tìm thấy phiên bản AutoCAD nào được cài đặt trong ổ C.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                int successCount = 0;
                var sourceFiles = Directory.GetFiles(fontSourceFolder, "*.*", SearchOption.AllDirectories);
                if (sourceFiles.Length == 0)
                {
                    MessageBox.Show("Thư mục Font nguồn trống, không có file nào để copy.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                foreach (var dir in autocadDirs)
                {
                    string fontsFolder = Path.Combine(dir, "Fonts");
                    if (Directory.Exists(fontsFolder))
                    {
                        foreach (var file in sourceFiles)
                        {
                            string fileName = Path.GetFileName(file);
                            string destFile = Path.Combine(fontsFolder, fileName);
                            File.Copy(file, destFile, true);
                        }
                        successCount++;
                    }
                }

                if (successCount > 0)
                {
                    MessageBox.Show($"Đã copy thành công {sourceFiles.Length} files font vào {successCount} thư mục AutoCAD!", "Hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Không tìm thấy thư mục Fonts trong phiên bản AutoCAD của bạn.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show($"Lỗi quyền truy cập (Permission Denied). Vui lòng chạy phần mềm bằng quyền Administrator (Run as Administrator) để có thể copy file vào ổ C.", "Lỗi Phân Quyền", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi copy font AutoCAD: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void InstallWindowsFont(string fontSourceFolder)
        {
            try
            {
                if (!Directory.Exists(fontSourceFolder))
                {
                    MessageBox.Show($"Không tìm thấy thư mục chứa Font:\n{fontSourceFolder}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string windowsFontsPath = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
                
                int successCount = 0;
                var sourceFiles = Directory.GetFiles(fontSourceFolder, "*.*", SearchOption.AllDirectories);
                if (sourceFiles.Length == 0)
                {
                    MessageBox.Show("Thư mục Font nguồn trống, không có file nào để copy.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                foreach (var file in sourceFiles)
                {
                    try
                    {
                        string fileName = Path.GetFileName(file);
                        string destFile = Path.Combine(windowsFontsPath, fileName);
                        
                        // Bỏ qua nếu file đã tồn tại để tránh lỗi Access Denied do file đang được sử dụng
                        if (!File.Exists(destFile))
                        {
                            File.Copy(file, destFile, true);
                            successCount++;
                        }
                    }
                    catch (IOException) 
                    {
                        // Bỏ qua các file lỗi hoặc đang được sử dụng
                    }
                }

                MessageBox.Show($"Đã copy thành công {successCount}/{sourceFiles.Length} files font vào thư mục Windows Fonts!", "Hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show($"Lỗi quyền truy cập (Permission Denied). Vui lòng chạy phần mềm bằng quyền Administrator (Run as Administrator) để có thể copy file vào ổ C.", "Lỗi Phân Quyền", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi cài đặt font Windows: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
