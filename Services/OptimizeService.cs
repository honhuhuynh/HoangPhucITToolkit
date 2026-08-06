using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Microsoft.Win32;

namespace HoangPhucITToolkit.Services
{
    public class OptimizeService : IOptimizeService
    {
        enum RecycleFlags : uint
        {
            SHERB_NOCONFIRMATION = 0x00000001,
            SHERB_NOPROGRESSUI = 0x00000002,
            SHERB_NOSOUND = 0x00000004
        }

        [DllImport("Shell32.dll", CharSet = CharSet.Unicode)]
        static extern uint SHEmptyRecycleBin(IntPtr hwnd, string pszRootPath, RecycleFlags dwFlags);

        public async Task<long> CleanSystemJunkAsync(IProgress<string> progress)
        {
            long totalBytesFreed = 0;

            await Task.Run(() =>
            {
                // 1. Clean User Temp
                string userTemp = Path.GetTempPath();
                totalBytesFreed += CleanDirectory(userTemp, progress);

                // 2. Clean Windows Temp
                string winTemp = @"C:\Windows\Temp";
                totalBytesFreed += CleanDirectory(winTemp, progress);

                // 3. Clean SoftwareDistribution (Windows Update Cache)
                string swDist = @"C:\Windows\SoftwareDistribution\Download";
                totalBytesFreed += CleanDirectory(swDist, progress);

                // 4. Empty Recycle Bin
                try
                {
                    progress?.Report("Đang làm sạch Thùng rác (Recycle Bin)...\n");
                    uint result = SHEmptyRecycleBin(IntPtr.Zero, "", RecycleFlags.SHERB_NOCONFIRMATION | RecycleFlags.SHERB_NOPROGRESSUI | RecycleFlags.SHERB_NOSOUND);
                    if (result == 0)
                    {
                        progress?.Report("[+] Đã dọn sạch thùng rác thành công.\n");
                    }
                }
                catch (Exception ex)
                {
                    progress?.Report($"[-] Lỗi khi dọn thùng rác: {ex.Message}\n");
                }
            });

            return totalBytesFreed;
        }

        private long CleanDirectory(string path, IProgress<string> progress)
        {
            long freed = 0;
            if (!Directory.Exists(path)) return 0;
            
            progress?.Report($"Đang quét dọn: {path}...\n");
            var dirInfo = new DirectoryInfo(path);

            // Xóa file
            foreach (var file in dirInfo.GetFiles())
            {
                try
                {
                    long size = file.Length;
                    file.Delete();
                    freed += size;
                }
                catch { /* Bỏ qua file đang được sử dụng */ }
            }

            // Xóa thư mục con
            foreach (var dir in dirInfo.GetDirectories())
            {
                try
                {
                    freed += GetDirectorySize(dir.FullName);
                    dir.Delete(true);
                }
                catch { /* Bỏ qua thư mục đang được sử dụng */ }
            }

            return freed;
        }

        private long GetDirectorySize(string path)
        {
            try
            {
                var dirInfo = new DirectoryInfo(path);
                long size = 0;
                foreach (var fi in dirInfo.GetFiles("*", SearchOption.AllDirectories))
                {
                    size += fi.Length;
                }
                return size;
            }
            catch
            {
                return 0;
            }
        }

        public async Task<List<AppUsageModel>> GetInstalledAppsSizeAsync()
        {
            var apps = new List<AppUsageModel>();
            await Task.Run(() =>
            {
                string[] keys = new[]
                {
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                    @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
                };

                foreach (var keyPath in keys)
                {
                    using var key = Registry.LocalMachine.OpenSubKey(keyPath);
                    if (key != null)
                    {
                        foreach (var subKeyName in key.GetSubKeyNames())
                        {
                            using var subKey = key.OpenSubKey(subKeyName);
                            if (subKey != null)
                            {
                                var displayName = subKey.GetValue("DisplayName") as string;
                                if (!string.IsNullOrEmpty(displayName))
                                {
                                    var publisher = subKey.GetValue("Publisher") as string ?? "";
                                    var version = subKey.GetValue("DisplayVersion") as string ?? "";
                                    var date = subKey.GetValue("InstallDate") as string ?? "";
                                    
                                    // EstimatedSize is in KB
                                    var sizeKb = subKey.GetValue("EstimatedSize");
                                    double sizeMb = 0;
                                    if (sizeKb != null && sizeKb is int kb)
                                    {
                                        sizeMb = kb / 1024.0;
                                    }

                                    apps.Add(new AppUsageModel
                                    {
                                        AppName = displayName,
                                        Publisher = publisher,
                                        Version = version,
                                        SizeMB = Math.Round(sizeMb, 2),
                                        InstallDate = date,
                                        UninstallString = subKey.GetValue("UninstallString") as string ?? "",
                                        QuietUninstallString = subKey.GetValue("QuietUninstallString") as string ?? ""
                                    });
                                }
                            }
                        }
                    }
                }

                // User specific apps
                using var userKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall");
                if (userKey != null)
                {
                    foreach (var subKeyName in userKey.GetSubKeyNames())
                    {
                        using var subKey = userKey.OpenSubKey(subKeyName);
                        if (subKey != null)
                        {
                            var displayName = subKey.GetValue("DisplayName") as string;
                            if (!string.IsNullOrEmpty(displayName))
                            {
                                var sizeKb = subKey.GetValue("EstimatedSize");
                                double sizeMb = 0;
                                if (sizeKb != null && sizeKb is int kb)
                                {
                                    sizeMb = kb / 1024.0;
                                }
                                
                                apps.Add(new AppUsageModel
                                {
                                    AppName = displayName,
                                    Publisher = subKey.GetValue("Publisher") as string ?? "",
                                    Version = subKey.GetValue("DisplayVersion") as string ?? "",
                                    SizeMB = Math.Round(sizeMb, 2),
                                    InstallDate = subKey.GetValue("InstallDate") as string ?? "",
                                    UninstallString = subKey.GetValue("UninstallString") as string ?? "",
                                    QuietUninstallString = subKey.GetValue("QuietUninstallString") as string ?? ""
                                });
                            }
                        }
                    }
                }
            });

            // Lọc ra các ứng dụng trùng lặp (nếu có) và chỉ lấy app có dung lượng > 0 (hoặc lấy tất cả)
            // Khuyên dùng: Sắp xếp theo dung lượng giảm dần
            var uniqueApps = apps.GroupBy(a => a.AppName)
                                 .Select(g => g.OrderByDescending(a => a.SizeMB).First())
                                 .OrderByDescending(a => a.SizeMB)
                                 .ToList();

            return uniqueApps;
        }

        public async Task<List<FolderUsageModel>> GetLargeFoldersAsync()
        {
            var folders = new List<FolderUsageModel>();
            await Task.Run(() =>
            {
                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                
                var pathsToScan = new Dictionary<string, string>
                {
                    { "Downloads", Path.Combine(userProfile, "Downloads") },
                    { "Documents", Path.Combine(userProfile, "Documents") },
                    { "Desktop", Path.Combine(userProfile, "Desktop") }
                };

                foreach (var kvp in pathsToScan)
                {
                    if (Directory.Exists(kvp.Value))
                    {
                        long bytes = GetDirectorySize(kvp.Value);
                        folders.Add(new FolderUsageModel
                        {
                            FolderName = kvp.Key,
                            Path = kvp.Value,
                            SizeMB = Math.Round(bytes / 1024.0 / 1024.0, 2)
                        });
                    }
                }
            });

            return folders.OrderByDescending(f => f.SizeMB).ToList();
        }

        public async Task<List<FolderUsageModel>> AnalyzeCustomFolderAsync(string path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
                return new List<FolderUsageModel>();

            return await Task.Run(() =>
            {
                var result = new List<FolderUsageModel>();
                var dirInfo = new DirectoryInfo(path);

                // Analyze immediate subdirectories
                foreach (var dir in dirInfo.GetDirectories())
                {
                    long size = GetDirectorySize(dir.FullName);
                    if (size > 0)
                    {
                        result.Add(new FolderUsageModel
                        {
                            FolderName = "[Thư mục] " + dir.Name,
                            Path = dir.FullName,
                            SizeMB = Math.Round(size / 1024.0 / 1024.0, 2)
                        });
                    }
                }

                // Analyze immediate files
                foreach (var file in dirInfo.GetFiles())
                {
                    long size = file.Length;
                    if (size > 0)
                    {
                        result.Add(new FolderUsageModel
                        {
                            FolderName = "[File] " + file.Name,
                            Path = file.FullName,
                            SizeMB = Math.Round(size / 1024.0 / 1024.0, 2)
                        });
                    }
                }

                return result.OrderByDescending(f => f.SizeMB).ToList();
            });
        }

        public async Task<bool> UninstallAppAsync(AppUsageModel app)
        {
            return await Task.Run(() =>
            {
                string cmd = !string.IsNullOrWhiteSpace(app.QuietUninstallString) ? app.QuietUninstallString : app.UninstallString;
                if (string.IsNullOrWhiteSpace(cmd)) return false;

                try
                {
                    string fileName = cmd;
                    string arguments = "";
                    if (cmd.StartsWith("\""))
                    {
                        int endQuote = cmd.IndexOf("\"", 1);
                        if (endQuote > 0)
                        {
                            fileName = cmd.Substring(1, endQuote - 1);
                            arguments = cmd.Substring(endQuote + 1).Trim();
                        }
                    }
                    else
                    {
                        int firstSpace = cmd.IndexOf(" ");
                        if (firstSpace > 0)
                        {
                            fileName = cmd.Substring(0, firstSpace);
                            arguments = cmd.Substring(firstSpace + 1).Trim();
                        }
                    }

                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = fileName,
                        Arguments = arguments,
                        UseShellExecute = true,
                        Verb = "runas"
                    };
                    
                    using var process = System.Diagnostics.Process.Start(psi);
                    if (process != null)
                    {
                        process.WaitForExit();
                        return true;
                    }
                }
                catch { }
                return false;
            });
        }

        public async Task<List<string>> FindAppTracesAsync(AppUsageModel app)
        {
            var traces = new List<string>();
            if (string.IsNullOrWhiteSpace(app.AppName)) return traces;
            
            await Task.Run(() =>
            {
                string[] searchDirs = {
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData)
                };

                string appNameClean = app.AppName;
                int idx = appNameClean.IndexOf(" - ");
                if (idx > 0) appNameClean = appNameClean.Substring(0, idx);

                string[] keywords = new List<string> { appNameClean.Trim(), app.Publisher?.Trim() ?? "" }
                                    .Where(k => !string.IsNullOrWhiteSpace(k) && k.Length > 2)
                                    .ToArray();

                foreach (var dir in searchDirs)
                {
                    if (!Directory.Exists(dir)) continue;
                    try
                    {
                        foreach (var subDir in Directory.GetDirectories(dir))
                        {
                            string dirName = Path.GetFileName(subDir);
                            foreach (var keyword in keywords)
                            {
                                if (dirName.Contains(keyword, StringComparison.OrdinalIgnoreCase))
                                {
                                    traces.Add(subDir);
                                    break;
                                }
                            }
                        }
                    }
                    catch { }
                }
            });
            return traces;
        }

        public async Task DeleteTracesAsync(List<string> paths)
        {
            await Task.Run(() =>
            {
                foreach (var path in paths)
                {
                    try
                    {
                        if (Directory.Exists(path))
                        {
                            Directory.Delete(path, true);
                        }
                        else if (File.Exists(path))
                        {
                            File.Delete(path);
                        }
                    }
                    catch { }
                }
            });
        }
    }
}
