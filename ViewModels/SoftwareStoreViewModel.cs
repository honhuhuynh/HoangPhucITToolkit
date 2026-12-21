using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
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

        private string GetOriginalBaseDirectory()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                // Nếu đang chạy từ thư mục Temp (do WinRAR SFX giải nén)
                if (baseDir.Contains(@"\Temp\", StringComparison.OrdinalIgnoreCase) ||
                    baseDir.Contains(Path.GetTempPath(), StringComparison.OrdinalIgnoreCase))
                {
                    int currentProcessId = Process.GetCurrentProcess().Id;
                    using (var searcher = new System.Management.ManagementObjectSearcher("SELECT ParentProcessId FROM Win32_Process WHERE ProcessId = " + currentProcessId))
                    {
                        foreach (var item in searcher.Get())
                        {
                            int parentId = Convert.ToInt32(item["ParentProcessId"]);
                            using (var parentSearcher = new System.Management.ManagementObjectSearcher("SELECT ExecutablePath FROM Win32_Process WHERE ProcessId = " + parentId))
                            {
                                foreach (var parentItem in parentSearcher.Get())
                                {
                                    string? parentPath = parentItem["ExecutablePath"]?.ToString();
                                    if (!string.IsNullOrEmpty(parentPath))
                                    {
                                        return Path.GetDirectoryName(parentPath) ?? baseDir;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch
            {
                // Bỏ qua lỗi WMI nếu có
            }
            return baseDir;
        }

        private string ResolvePath(string originalPath)
        {
            string relativePath = originalPath;
            if (originalPath.StartsWith(@"H:\", StringComparison.OrdinalIgnoreCase))
            {
                relativePath = originalPath.Substring(3);
            }

            string realBaseDir = GetOriginalBaseDirectory();

            // 1. Ưu tiên tìm theo cấu trúc thư mục tương đối ban đầu
            string localPath = Path.Combine(realBaseDir, relativePath);
            if (File.Exists(localPath) || Directory.Exists(localPath)) return localPath;

            // 2. Nếu không có, quét toàn bộ thư mục hiện tại (cùng cấp với tool) và thư mục con
            string targetName = Path.GetFileName(originalPath);
            if (string.IsNullOrEmpty(targetName))
            {
                targetName = new DirectoryInfo(originalPath).Name;
            }

            string? foundPath = SearchFileSystem(realBaseDir, targetName);
            if (!string.IsNullOrEmpty(foundPath))
            {
                return foundPath;
            }

            return originalPath;
        }

        private string SearchFileSystem(string root, string targetName)
        {
            try
            {
                // Tìm trong các file
                var files = Directory.GetFiles(root, targetName);
                if (files.Length > 0) return files[0];

                // Tìm trong các thư mục
                var dirs = Directory.GetDirectories(root, targetName);
                if (dirs.Length > 0) return dirs[0];

                // Tìm đệ quy trong thư mục con
                foreach (var dir in Directory.GetDirectories(root))
                {
                    try
                    {
                        string result = SearchFileSystem(dir, targetName);
                        if (!string.IsNullOrEmpty(result)) return result;
                    }
                    catch (UnauthorizedAccessException) { } // Bỏ qua nếu không có quyền
                    catch (Exception) { }
                }
            }
            catch (UnauthorizedAccessException) { }
            catch (Exception) { }

            return null;
        }

        private async void InstallApp(SoftwareItemModel app)
        {
            if (app == null) return;
            
            try
            {
                string resolvedPath = ResolvePath(app.FilePath);

                if (app.Name.StartsWith("Font AutoCAD"))
                {
                    await InstallAutoCadFontAsync(resolvedPath);
                    return;
                }

                if (app.Name == "Font Window")
                {
                    await InstallWindowsFontAsync(resolvedPath);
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

        private async Task InstallAutoCadFontAsync(string fontSourceFolder)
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

                var sourceFiles = Directory.GetFiles(fontSourceFolder, "*.*", SearchOption.AllDirectories);
                if (sourceFiles.Length == 0)
                {
                    MessageBox.Show("Thư mục Font nguồn trống, không có file nào để copy.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                IsInstalling = true;
                InstallStatus = "Đang cài đặt Font AutoCAD...";

                int successCount = await Task.Run(() =>
                {
                    int count = 0;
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
                            count++;
                        }
                    }
                    return count;
                });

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

        [System.Runtime.InteropServices.DllImport("gdi32.dll", EntryPoint = "AddFontResourceW", SetLastError = true)]
        public static extern int AddFontResource([System.Runtime.InteropServices.In][System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.LPWStr)] string lpFileName);

        [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Auto)]
        public static extern int SendMessage(IntPtr hWnd, uint Msg, IntPtr wParam, IntPtr lParam);

        private async Task InstallWindowsFontAsync(string fontSourceFolder)
        {
            try
            {
                if (!Directory.Exists(fontSourceFolder))
                {
                    MessageBox.Show($"Không tìm thấy thư mục chứa Font:\n{fontSourceFolder}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                string windowsFontsPath = Environment.GetFolderPath(Environment.SpecialFolder.Fonts);
                
                var sourceFiles = Directory.GetFiles(fontSourceFolder, "*.*", SearchOption.AllDirectories);
                if (sourceFiles.Length == 0)
                {
                    MessageBox.Show("Thư mục Font nguồn trống, không có file nào để copy.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                IsInstalling = true;
                InstallStatus = "Đang cài đặt Font Window...";

                int successCount = await Task.Run(() =>
                {
                    int count = 0;
                    using (var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts", true))
                    {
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
                                }

                                if (key != null)
                                {
                                    string fontName = Path.GetFileNameWithoutExtension(fileName) + " (TrueType)";
                                    try
                                    {
                                        var glyph = new System.Windows.Media.GlyphTypeface(new Uri(destFile));
                                        var enUS = new System.Globalization.CultureInfo("en-US");
                                        
                                        string family = glyph.Win32FamilyNames.ContainsKey(enUS) ? glyph.Win32FamilyNames[enUS] : null;
                                        if (string.IsNullOrEmpty(family))
                                        {
                                            foreach (var val in glyph.FamilyNames.Values) { family = val; break; }
                                        }
                                        
                                        string face = glyph.Win32FaceNames.ContainsKey(enUS) ? glyph.Win32FaceNames[enUS] : null;
                                        if (string.IsNullOrEmpty(face))
                                        {
                                            foreach (var val in glyph.FaceNames.Values) { face = val; break; }
                                        }
                                        
                                        if (string.IsNullOrEmpty(face) || face.Equals("Regular", StringComparison.OrdinalIgnoreCase) || face.Equals("Normal", StringComparison.OrdinalIgnoreCase))
                                        {
                                            fontName = $"{family} (TrueType)";
                                        }
                                        else
                                        {
                                            fontName = $"{family} {face} (TrueType)";
                                        }
                                    }
                                    catch { }

                                    key.SetValue(fontName, fileName);
                                }

                                AddFontResource(destFile);
                                count++;
                            }
                            catch (IOException) 
                            {
                                // Bỏ qua các file lỗi hoặc đang được sử dụng
                            }
                        }
                    }

                    // Thông báo cho hệ thống biết font đã thay đổi (HWND_BROADCAST = 0xFFFF, WM_FONTCHANGE = 0x001D)
                    SendMessage((IntPtr)0xFFFF, 0x001D, IntPtr.Zero, IntPtr.Zero);

                    return count;
                });

                MessageBox.Show($"Đã cài đặt thành công {successCount}/{sourceFiles.Length} files font cho tất cả người dùng (All Users)!", "Hoàn tất", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (UnauthorizedAccessException)
            {
                MessageBox.Show($"Lỗi quyền truy cập (Permission Denied). Vui lòng chạy phần mềm bằng quyền Administrator (Run as Administrator) để có thể cài đặt font cho toàn hệ thống.", "Lỗi Phân Quyền", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi cài đặt font Windows: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
