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

        public (long Total, long Used, long Free) GetDiskCUsage()
        {
            try
            {
                var drive = new DriveInfo("C");
                long total = drive.TotalSize;
                long free = drive.AvailableFreeSpace;
                long used = total - free;
                return (total, used, free);
            }
            catch
            {
                return (0, 0, 0);
            }
        }

        public async Task<Dictionary<string, long>> ScanJunkSizesAsync()
        {
            return await Task.Run(() =>
            {
                var result = new Dictionary<string, long>();
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string commonAppData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

                // 1. user_temp
                result["user_temp"] = GetDirectorySize(Path.GetTempPath());

                // 2. win_temp
                result["win_temp"] = GetDirectorySize(@"C:\Windows\Temp");

                // 3. browser_cache
                long browserSize = 0;
                var browserPaths = new[]
                {
                    Path.Combine(localAppData, @"Google\Chrome\User Data\Default\Cache"),
                    Path.Combine(localAppData, @"Google\Chrome\User Data\Default\Code Cache"),
                    Path.Combine(localAppData, @"Microsoft\Edge\User Data\Default\Cache"),
                    Path.Combine(localAppData, @"Microsoft\Edge\User Data\Default\Code Cache")
                };
                foreach (var bp in browserPaths)
                {
                    browserSize += GetDirectorySize(bp);
                }
                result["browser_cache"] = browserSize;

                // 4. crash_dumps
                long crashSize = 0;
                crashSize += GetDirectorySize(Path.Combine(localAppData, "CrashDumps"));
                crashSize += GetDirectorySize(Path.Combine(commonAppData, @"Microsoft\Windows\WER"));
                crashSize += GetDirectorySize(Path.Combine(localAppData, @"Microsoft\Windows\WER"));
                result["crash_dumps"] = crashSize;

                // 5. thumb_cache
                long thumbSize = 0;
                string explorerPath = Path.Combine(localAppData, @"Microsoft\Windows\Explorer");
                if (Directory.Exists(explorerPath))
                {
                    try
                    {
                        var dir = new DirectoryInfo(explorerPath);
                        foreach (var f in dir.GetFiles("thumbcache_*.db"))
                        {
                            try { thumbSize += f.Length; } catch { }
                        }
                    }
                    catch { }
                }
                result["thumb_cache"] = thumbSize;

                // 6. soft_dist
                result["soft_dist"] = GetDirectorySize(@"C:\Windows\SoftwareDistribution\Download");

                // 7. recycle_bin
                result["recycle_bin"] = GetDirectorySize(@"C:\$Recycle.Bin");

                return result;
            });
        }

        public async Task<long> CleanSelectedJunkAsync(IEnumerable<string> selectedKeys, IProgress<string> progress)
        {
            long totalBytesFreed = 0;
            var keys = new HashSet<string>(selectedKeys);

            await Task.Run(() =>
            {
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string commonAppData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);

                if (keys.Contains("user_temp"))
                {
                    string userTemp = Path.GetTempPath();
                    progress?.Report($"[1] Đang dọn file tạm người dùng (%TEMP%): {userTemp}...\n");
                    long freed = CleanDirectory(userTemp, progress);
                    totalBytesFreed += freed;
                    progress?.Report($"   -> Đã giải phóng: {FormatBytes(freed)}\n");
                }

                if (keys.Contains("win_temp"))
                {
                    string winTemp = @"C:\Windows\Temp";
                    progress?.Report($"[2] Đang dọn file tạm Windows (C:\\Windows\\Temp)...\n");
                    long freed = CleanDirectory(winTemp, progress);
                    totalBytesFreed += freed;
                    progress?.Report($"   -> Đã giải phóng: {FormatBytes(freed)}\n");
                }

                if (keys.Contains("browser_cache"))
                {
                    progress?.Report($"[3] Đang dọn bộ nhớ đệm trình duyệt (Chrome & Edge)...\n");
                    long browserFreed = 0;
                    var bPaths = new[]
                    {
                        Path.Combine(localAppData, @"Google\Chrome\User Data\Default\Cache"),
                        Path.Combine(localAppData, @"Google\Chrome\User Data\Default\Code Cache"),
                        Path.Combine(localAppData, @"Microsoft\Edge\User Data\Default\Cache"),
                        Path.Combine(localAppData, @"Microsoft\Edge\User Data\Default\Code Cache")
                    };
                    foreach (var bp in bPaths)
                    {
                        browserFreed += CleanDirectory(bp, progress);
                    }
                    totalBytesFreed += browserFreed;
                    progress?.Report($"   -> Đã giải phóng: {FormatBytes(browserFreed)}\n");
                }

                if (keys.Contains("crash_dumps"))
                {
                    progress?.Report($"[4] Đang dọn Crash Dumps & Windows Error Reports...\n");
                    long crashFreed = 0;
                    crashFreed += CleanDirectory(Path.Combine(localAppData, "CrashDumps"), progress);
                    crashFreed += CleanDirectory(Path.Combine(commonAppData, @"Microsoft\Windows\WER"), progress);
                    crashFreed += CleanDirectory(Path.Combine(localAppData, @"Microsoft\Windows\WER"), progress);
                    totalBytesFreed += crashFreed;
                    progress?.Report($"   -> Đã giải phóng: {FormatBytes(crashFreed)}\n");
                }

                if (keys.Contains("thumb_cache"))
                {
                    progress?.Report($"[5] Đang dọn Thumbnail Cache...\n");
                    long thumbFreed = 0;
                    string explorerPath = Path.Combine(localAppData, @"Microsoft\Windows\Explorer");
                    if (Directory.Exists(explorerPath))
                    {
                        try
                        {
                            var dir = new DirectoryInfo(explorerPath);
                            foreach (var f in dir.GetFiles("thumbcache_*.db"))
                            {
                                try
                                {
                                    long sz = f.Length;
                                    f.Attributes = FileAttributes.Normal;
                                    f.Delete();
                                    thumbFreed += sz;
                                }
                                catch { }
                            }
                        }
                        catch { }
                    }
                    totalBytesFreed += thumbFreed;
                    progress?.Report($"   -> Đã giải phóng: {FormatBytes(thumbFreed)}\n");
                }

                if (keys.Contains("soft_dist"))
                {
                    string swDist = @"C:\Windows\SoftwareDistribution\Download";
                    progress?.Report($"[6] Đang dọn cache cập nhật Windows (SoftwareDistribution)...\n");
                    long freed = CleanDirectory(swDist, progress);
                    totalBytesFreed += freed;
                    progress?.Report($"   -> Đã giải phóng: {FormatBytes(freed)}\n");
                }

                if (keys.Contains("recycle_bin"))
                {
                    try
                    {
                        progress?.Report("[7] Đang làm sạch Thùng rác (Recycle Bin)...\n");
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
                }
            });

            return totalBytesFreed;
        }

        public async Task<long> CleanSystemJunkAsync(IProgress<string> progress)
        {
            var allKeys = new[] { "user_temp", "win_temp", "browser_cache", "crash_dumps", "thumb_cache", "soft_dist", "recycle_bin" };
            return await CleanSelectedJunkAsync(allKeys, progress);
        }

        public async Task<List<FolderUsageModel>> ScanLargeFilesAsync(long minSizeBytes = 300 * 1024 * 1024)
        {
            return await Task.Run(() =>
            {
                var result = new List<FolderUsageModel>();
                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

                var searchDirs = new List<string>
                {
                    Path.Combine(userProfile, "Downloads"),
                    Path.Combine(userProfile, "Desktop"),
                    Path.Combine(userProfile, "OneDrive", "Tài liệu"),
                    Path.Combine(userProfile, "Documents"),
                    Path.Combine(userProfile, "Videos")
                };

                foreach (var dir in searchDirs)
                {
                    if (!Directory.Exists(dir)) continue;

                    try
                    {
                        var dirInfo = new DirectoryInfo(dir);
                        foreach (var file in dirInfo.EnumerateFiles("*", SearchOption.AllDirectories))
                        {
                            try
                            {
                                if (file.Length >= minSizeBytes)
                                {
                                    string ext = file.Extension.TrimStart('.').ToUpper();
                                    if (string.IsNullOrEmpty(ext)) ext = "FILE";

                                    result.Add(new FolderUsageModel
                                    {
                                        FolderName = file.Name,
                                        Path = file.FullName,
                                        SizeBytes = file.Length,
                                        SizeMB = Math.Round(file.Length / 1024.0 / 1024.0, 2),
                                        FileType = ext
                                    });
                                }
                            }
                            catch { }
                        }
                    }
                    catch { }
                }

                return result.OrderByDescending(f => f.SizeBytes).ToList();
            });
        }

        public (bool IsOn, long SizeBytes) GetHibernateStatus()
        {
            try
            {
                string hiberFile = @"C:\hiberfil.sys";
                if (File.Exists(hiberFile))
                {
                    var fi = new FileInfo(hiberFile);
                    return (true, fi.Length);
                }
                return (false, 0);
            }
            catch
            {
                return (false, 0);
            }
        }

        public async Task<bool> ToggleHibernateAsync(bool enable)
        {
            return await Task.Run(() =>
            {
                try
                {
                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "powercfg.exe",
                        Arguments = enable ? "-h on" : "-h off",
                        Verb = "runas",
                        UseShellExecute = true,
                        WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                    };
                    var proc = System.Diagnostics.Process.Start(psi);
                    proc?.WaitForExit();
                    return true;
                }
                catch
                {
                    return false;
                }
            });
        }

        public void LaunchCleanmgr()
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "cleanmgr.exe",
                    Arguments = "/d C",
                    UseShellExecute = true
                });
            }
            catch { }
        }

        public void LaunchStorageSense()
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "ms-settings:storagesense",
                    UseShellExecute = true
                });
            }
            catch { }
        }

        private long CleanDirectory(string path, IProgress<string> progress)
        {
            long freed = 0;
            if (!Directory.Exists(path)) return 0;
            
            try
            {
                var dirInfo = new DirectoryInfo(path);

                foreach (var file in dirInfo.GetFiles())
                {
                    try
                    {
                        long size = file.Length;
                        file.Attributes = FileAttributes.Normal;
                        file.Delete();
                        freed += size;
                    }
                    catch { }
                }

                foreach (var dir in dirInfo.GetDirectories())
                {
                    try
                    {
                        freed += GetDirectorySize(dir.FullName);
                        dir.Delete(true);
                    }
                    catch { }
                }
            }
            catch { }

            return freed;
        }

        private long GetDirectorySize(string path)
        {
            try
            {
                if (!Directory.Exists(path)) return 0;
                var dirInfo = new DirectoryInfo(path);
                long size = 0;
                foreach (var fi in dirInfo.GetFiles("*", SearchOption.AllDirectories))
                {
                    try
                    {
                        size += fi.Length;
                    }
                    catch { }
                }
                return size;
            }
            catch
            {
                return 0;
            }
        }

        private string FormatBytes(long bytes)
        {
            double mb = bytes / 1024.0 / 1024.0;
            if (mb >= 1024.0) return $"{mb / 1024.0:F2} GB";
            return $"{mb:F1} MB";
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
                            SizeBytes = bytes,
                            SizeMB = Math.Round(bytes / 1024.0 / 1024.0, 2),
                            FileType = "Thư mục"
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

                try
                {
                    foreach (var dir in dirInfo.GetDirectories())
                    {
                        try
                        {
                            long size = GetDirectorySize(dir.FullName);
                            result.Add(new FolderUsageModel
                            {
                                FolderName = "[Thư mục] " + dir.Name,
                                Path = dir.FullName,
                                SizeBytes = size,
                                SizeMB = Math.Round(size / 1024.0 / 1024.0, 2),
                                FileType = "Thư mục"
                            });
                        }
                        catch { }
                    }
                }
                catch { }

                try
                {
                    foreach (var file in dirInfo.GetFiles())
                    {
                        try
                        {
                            long size = file.Length;
                            string ext = file.Extension.TrimStart('.').ToUpper();
                            if (string.IsNullOrEmpty(ext)) ext = "FILE";

                            result.Add(new FolderUsageModel
                            {
                                FolderName = "[File] " + file.Name,
                                Path = file.FullName,
                                SizeBytes = size,
                                SizeMB = Math.Round(size / 1024.0 / 1024.0, 2),
                                FileType = ext
                            });
                        }
                        catch { }
                    }
                }
                catch { }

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
                        int firstSpace = cmd.IndexOf(' ');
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
                        UseShellExecute = true
                    };
                    var proc = System.Diagnostics.Process.Start(psi);
                    proc?.WaitForExit();
                    return true;
                }
                catch
                {
                    return false;
                }
            });
        }

        public async Task<List<string>> FindAppTracesAsync(AppUsageModel app)
        {
            var traces = new List<string>();
            await Task.Run(() =>
            {
                string appNameClean = app.AppName.Split(' ')[0];
                if (appNameClean.Length <= 3) return;

                string[] searchDirs = new[]
                {
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData))
                };

                foreach (var dir in searchDirs)
                {
                    if (Directory.Exists(dir))
                    {
                        try
                        {
                            var matched = Directory.GetDirectories(dir, $"*{appNameClean}*", SearchOption.TopDirectoryOnly);
                            traces.AddRange(matched);
                        }
                        catch { }
                    }
                }
            });

            return traces.Distinct().ToList();
        }

        public async Task DeleteTracesAsync(List<string> traces)
        {
            await Task.Run(() =>
            {
                foreach (var dir in traces)
                {
                    try
                    {
                        if (Directory.Exists(dir))
                        {
                            Directory.Delete(dir, true);
                        }
                    }
                    catch { }
                }
            });
        }
    }
}
