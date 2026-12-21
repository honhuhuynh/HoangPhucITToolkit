using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace HoangPhucITToolkit.Services
{
    public class BackupRestoreService : IBackupRestoreService
    {
        private static readonly string[] CommonCacheExcludes =
        {
            "Cache", "Code Cache", "GPUCache", "ShaderCache", "GrShaderCache", "DawnCache",
            "Service Worker", "Crashpad", "Temp", "tmp", "logs", "Log", "BlobStorage"
        };

        private static readonly string[] CommonFileExcludes =
        {
            "*.tmp", "*.lock", "Thumbs.db", "desktop.ini"
        };

        public Task<List<BackupItemOption>> DiscoverBackupItemsAsync()
        {
            return Task.Run(() =>
            {
                string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

                var candidates = new List<BackupItemOption>
                {
                    new()
                    {
                        Key = "Desktop",
                        DisplayName = "Desktop (Màn hình nền)",
                        Description = "Toàn bộ file và thư mục trên màn hình Desktop",
                        SourcePath = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                        RelativeBackupPath = "UserFolders\\Desktop",
                        IsFolder = true,
                        IsSelected = true
                    },
                    new()
                    {
                        Key = "Documents",
                        DisplayName = "Documents (Tài liệu)",
                        Description = "Thư mục Documents cá nhân",
                        SourcePath = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                        RelativeBackupPath = "UserFolders\\Documents",
                        IsFolder = true,
                        IsSelected = true
                    },
                    new()
                    {
                        Key = "Downloads",
                        DisplayName = "Downloads (Tải xuống)",
                        Description = "Các file đã tải về trong thư mục Downloads",
                        SourcePath = Path.Combine(userProfile, "Downloads"),
                        RelativeBackupPath = "UserFolders\\Downloads",
                        IsFolder = true,
                        IsSelected = true
                    },
                    new()
                    {
                        Key = "Pictures",
                        DisplayName = "Pictures (Hình ảnh)",
                        Description = "Ảnh chụp màn hình và hình ảnh cá nhân",
                        SourcePath = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                        RelativeBackupPath = "UserFolders\\Pictures",
                        IsFolder = true,
                        IsSelected = true
                    },
                    new()
                    {
                        Key = "Videos",
                        DisplayName = "Videos (Video cá nhân)",
                        Description = "Thư mục Videos (thường nặng, mặc định không chọn)",
                        SourcePath = Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
                        RelativeBackupPath = "UserFolders\\Videos",
                        IsFolder = true,
                        IsSelected = false
                    },
                    new()
                    {
                        Key = "ZaloPC",
                        DisplayName = "Dữ liệu Zalo PC",
                        Description = "Tin nhắn & file Zalo lưu cục bộ (nên đóng Zalo trước khi sao lưu)",
                        SourcePath = Path.Combine(localAppData, "ZaloPC"),
                        RelativeBackupPath = "Apps\\ZaloPC",
                        IsFolder = true,
                        IsSelected = true,
                        ExcludeDirs = CommonCacheExcludes,
                        ConflictProcessName = "Zalo"
                    },
                    new()
                    {
                        Key = "ChromeBookmarks",
                        DisplayName = "Chrome Bookmarks",
                        Description = "Dấu trang (Bookmarks) của Google Chrome",
                        SourcePath = Path.Combine(localAppData, @"Google\Chrome\User Data\Default\Bookmarks"),
                        RelativeBackupPath = "Browsers\\Chrome\\Bookmarks",
                        IsFolder = false,
                        IsSelected = true,
                        ConflictProcessName = "chrome"
                    },
                    new()
                    {
                        Key = "EdgeBookmarks",
                        DisplayName = "Microsoft Edge Bookmarks",
                        Description = "Dấu trang (Bookmarks) của Microsoft Edge",
                        SourcePath = Path.Combine(localAppData, @"Microsoft\Edge\User Data\Default\Bookmarks"),
                        RelativeBackupPath = "Browsers\\Edge\\Bookmarks",
                        IsFolder = false,
                        IsSelected = true,
                        ConflictProcessName = "msedge"
                    },
                    new()
                    {
                        Key = "StickyNotes",
                        DisplayName = "Windows Sticky Notes",
                        Description = "Ghi chú dán màn hình (plum.sqlite)",
                        SourcePath = Path.Combine(localAppData, @"Packages\Microsoft.MicrosoftStickyNotes_8wekyb3d8bbwe\LocalState\plum.sqlite"),
                        RelativeBackupPath = "Apps\\StickyNotes\\plum.sqlite",
                        IsFolder = false,
                        IsSelected = true
                    },
                    new()
                    {
                        Key = "RevitConfig",
                        DisplayName = "Cấu hình Autodesk Revit",
                        Description = "Revit.ini, phím tắt và template cá nhân trong AppData",
                        SourcePath = Path.Combine(appData, @"Autodesk\Revit"),
                        RelativeBackupPath = "Apps\\Autodesk_Revit",
                        IsFolder = true,
                        IsSelected = false,
                        ExcludeDirs = CommonCacheExcludes
                    },
                    new()
                    {
                        Key = "Metadata",
                        DisplayName = "Danh sách Phần mềm & Ổ mạng (H:, I:, K:...)",
                        Description = "Xuất danh sách phần mềm đã cài và ổ đĩa mạng để cài lại sau khi lên Win mới",
                        SourcePath = "VIRTUAL_METADATA",
                        RelativeBackupPath = "backup_manifest.json",
                        IsFolder = false,
                        IsVirtualMetadata = true,
                        Exists = true,
                        IsSelected = true,
                        SizeDisplay = "< 1 MB"
                    }
                };

                // Quét song song kích thước các hạng mục để rút ngắn thời gian chờ khi mở tab
                Parallel.ForEach(candidates.Where(c => !c.IsVirtualMetadata), item =>
                {
                    if (item.IsFolder)
                    {
                        item.Exists = Directory.Exists(item.SourcePath);
                        if (item.Exists)
                        {
                            item.EstimatedBytes = CalculateDirectorySizeSafe(item.SourcePath, item.ExcludeDirs);
                            item.SizeDisplay = FormatBytes(item.EstimatedBytes);
                        }
                        else
                        {
                            item.IsSelected = false;
                            item.SizeDisplay = "Không có";
                        }
                    }
                    else
                    {
                        item.Exists = File.Exists(item.SourcePath);
                        if (item.Exists)
                        {
                            item.EstimatedBytes = new FileInfo(item.SourcePath).Length;
                            item.SizeDisplay = FormatBytes(item.EstimatedBytes);
                        }
                        else
                        {
                            item.IsSelected = false;
                            item.SizeDisplay = "Không có";
                        }
                    }
                });

                return candidates;
            });
        }

        public long GetAvailableFreeSpaceBytes(string destinationPath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(destinationPath)) return -1;
                string? root = Path.GetPathRoot(destinationPath.Trim());
                if (string.IsNullOrWhiteSpace(root) || root.StartsWith(@"\\"))
                {
                    // Share mạng UNC không đọc được DriveInfo.AvailableFreeSpace trực tiếp
                    return -1;
                }
                var drive = new DriveInfo(root);
                return drive.IsReady ? drive.AvailableFreeSpace : -1;
            }
            catch
            {
                return -1;
            }
        }

        public List<string> FindRunningConflictApps(IEnumerable<BackupItemOption> selectedItems)
        {
            var running = new List<string>();
            foreach (var item in selectedItems.Where(i => i.IsSelected && !string.IsNullOrWhiteSpace(i.ConflictProcessName)))
            {
                if (Process.GetProcessesByName(item.ConflictProcessName).Length > 0 &&
                    !running.Contains(item.ConflictProcessName, StringComparer.OrdinalIgnoreCase))
                {
                    running.Add(item.ConflictProcessName);
                }
            }
            return running;
        }

        public async Task<(bool Success, string BackupFolderPath, string SummaryLog)> RunBackupAsync(
            string destinationRoot,
            IEnumerable<BackupItemOption> selectedItems,
            IProgress<string>? progress = null)
        {
            var items = selectedItems.Where(i => i.IsSelected && (i.Exists || i.IsVirtualMetadata)).ToList();
            if (items.Count == 0)
                return (false, string.Empty, "Chưa chọn hạng mục hợp lệ nào để sao lưu.");

            string folderName = $"HP_Backup_{SanitizeFileName(Environment.MachineName)}_{SanitizeFileName(Environment.UserName)}_{DateTime.Now:yyyyMMdd_HHmm}";
            string backupFolder = Path.Combine(destinationRoot.Trim(), folderName);
            var logBuilder = new StringBuilder();

            void Log(string msg)
            {
                string line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
                logBuilder.AppendLine(line);
                progress?.Report(line);
            }

            try
            {
                Directory.CreateDirectory(backupFolder);
                Log($"Tạo gói sao lưu: {backupFolder}");

                var manifest = new BackupManifest
                {
                    MachineName = Environment.MachineName,
                    UserName = Environment.UserName,
                    CreatedAt = DateTime.Now,
                    WindowsVersion = Environment.OSVersion.VersionString,
                    MappedDrives = GetMappedNetworkDrives(),
                    InstalledApps = GetInstalledPrograms()
                };

                bool hasAnyFailure = false;

                foreach (var item in items)
                {
                    if (item.IsVirtualMetadata)
                    {
                        await File.WriteAllLinesAsync(Path.Combine(backupFolder, "Installed_Apps.txt"), manifest.InstalledApps, Encoding.UTF8);
                        await File.WriteAllLinesAsync(Path.Combine(backupFolder, "Mapped_Drives.txt"), manifest.MappedDrives, Encoding.UTF8);
                        manifest.Items.Add(new BackupManifestItem
                        {
                            Key = item.Key,
                            DisplayName = item.DisplayName,
                            RelativePath = "Installed_Apps.txt",
                            IsFolder = false,
                            IsVirtualMetadata = true,
                            Status = "Thành công",
                            Note = $"{manifest.InstalledApps.Count} phần mềm, {manifest.MappedDrives.Count} ổ mạng"
                        });
                        Log($"[OK] Xuất danh sách {manifest.InstalledApps.Count} phần mềm & {manifest.MappedDrives.Count} ổ mạng.");
                        continue;
                    }

                    string targetPath = Path.Combine(backupFolder, item.RelativeBackupPath);
                    Log($"Đang sao lưu: {item.DisplayName} ({item.SizeDisplay})...");

                    if (item.IsFolder)
                    {
                        var (ok, detail) = await RunRobocopyAsync(item.SourcePath, targetPath, item.ExcludeDirs, overwriteExisting: true);
                        manifest.Items.Add(new BackupManifestItem
                        {
                            Key = item.Key,
                            DisplayName = item.DisplayName,
                            RelativePath = item.RelativeBackupPath,
                            IsFolder = true,
                            EstimatedBytes = item.EstimatedBytes,
                            Status = ok ? "Thành công" : "Có lỗi/bỏ qua file",
                            Note = detail
                        });
                        if (!ok) hasAnyFailure = true;
                        Log(ok ? $"[OK] {item.DisplayName}" : $"[CẢNH BÁO] {item.DisplayName}: {detail}");
                    }
                    else
                    {
                        try
                        {
                            string? parent = Path.GetDirectoryName(targetPath);
                            if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);
                            File.Copy(item.SourcePath, targetPath, overwrite: true);
                            manifest.Items.Add(new BackupManifestItem
                            {
                                Key = item.Key,
                                DisplayName = item.DisplayName,
                                RelativePath = item.RelativeBackupPath,
                                IsFolder = false,
                                EstimatedBytes = item.EstimatedBytes,
                                Status = "Thành công",
                                Note = "Đã sao chép file"
                            });
                            Log($"[OK] {item.DisplayName}");
                        }
                        catch (Exception ex)
                        {
                            hasAnyFailure = true;
                            manifest.Items.Add(new BackupManifestItem
                            {
                                Key = item.Key,
                                DisplayName = item.DisplayName,
                                RelativePath = item.RelativeBackupPath,
                                IsFolder = false,
                                EstimatedBytes = item.EstimatedBytes,
                                Status = "Lỗi",
                                Note = ex.Message
                            });
                            Log($"[LỖI] {item.DisplayName}: {ex.Message}");
                        }
                    }
                }

                string manifestPath = Path.Combine(backupFolder, "backup_manifest.json");
                string json = JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(manifestPath, json, Encoding.UTF8);

                string fullLog = logBuilder.ToString();
                await File.WriteAllTextAsync(Path.Combine(backupFolder, "backup_log.txt"), fullLog, Encoding.UTF8);
                Log(hasAnyFailure ? "Hoàn tất sao lưu (có một số file đang mở bị bỏ qua)." : "Hoàn tất sao lưu 100%!");
                return (!hasAnyFailure, backupFolder, logBuilder.ToString());
            }
            catch (Exception ex)
            {
                Log($"[LỖI NGHIÊM TRỌNG]: {ex.Message}");
                return (false, backupFolder, logBuilder.ToString());
            }
        }

        public async Task<BackupManifest?> LoadManifestAsync(string backupFolder)
        {
            string manifestPath = Path.Combine(backupFolder.Trim(), "backup_manifest.json");
            if (!File.Exists(manifestPath)) return null;

            string json = await File.ReadAllTextAsync(manifestPath, Encoding.UTF8);
            return JsonSerializer.Deserialize<BackupManifest>(json);
        }

        public async Task<(bool Success, string SummaryLog)> RunRestoreAsync(
            string backupFolder,
            BackupManifest manifest,
            IEnumerable<BackupItemOption> selectedItems,
            bool overwriteExisting,
            IProgress<string>? progress = null)
        {
            var items = selectedItems.Where(i => i.IsSelected && !i.IsVirtualMetadata).ToList();
            if (items.Count == 0)
                return (false, "Chưa chọn hạng mục nào để phục hồi.");

            var logBuilder = new StringBuilder();
            void Log(string msg)
            {
                string line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
                logBuilder.AppendLine(line);
                progress?.Report(line);
            }

            bool hasAnyFailure = false;
            Log($"Bắt đầu phục hồi từ: {backupFolder} (Chế độ: {(overwriteExisting ? "Ghi đè nếu bản backup mới hơn" : "Chỉ bổ sung file chưa có - An toàn")})");

            foreach (var item in items)
            {
                string sourceInBackup = Path.Combine(backupFolder, item.RelativeBackupPath);
                string targetOnMachine = ResolveRestoreTargetPath(item.Key);
                if (string.IsNullOrEmpty(targetOnMachine))
                {
                    Log($"[BỎ QUA] Không xác định được đường dẫn đích cho {item.DisplayName}");
                    continue;
                }

                Log($"Đang phục hồi: {item.DisplayName} -> {targetOnMachine}...");
                if (item.IsFolder)
                {
                    if (!Directory.Exists(sourceInBackup))
                    {
                        hasAnyFailure = true;
                        Log($"[LỖI] Không thấy thư mục nguồn trong gói backup: {sourceInBackup}");
                        continue;
                    }

                    var (ok, detail) = await RunRobocopyAsync(sourceInBackup, targetOnMachine, Array.Empty<string>(), overwriteExisting);
                    if (!ok) hasAnyFailure = true;
                    Log(ok ? $"[OK] Phục hồi xong {item.DisplayName}" : $"[CẢNH BÁO] {item.DisplayName}: {detail}");
                }
                else
                {
                    try
                    {
                        if (!File.Exists(sourceInBackup))
                        {
                            hasAnyFailure = true;
                            Log($"[LỖI] Không thấy file trong gói backup: {sourceInBackup}");
                            continue;
                        }
                        string? parent = Path.GetDirectoryName(targetOnMachine);
                        if (!string.IsNullOrEmpty(parent)) Directory.CreateDirectory(parent);

                        if (!File.Exists(targetOnMachine) || overwriteExisting)
                        {
                            File.Copy(sourceInBackup, targetOnMachine, overwrite: overwriteExisting);
                            Log($"[OK] Đã phục hồi file {item.DisplayName}");
                        }
                        else
                        {
                            Log($"[BỎ QUA] File đích đã tồn tại (giữ nguyên do đang ở chế độ chỉ bổ sung): {targetOnMachine}");
                        }
                    }
                    catch (Exception ex)
                    {
                        hasAnyFailure = true;
                        Log($"[LỖI] {item.DisplayName}: {ex.Message}");
                    }
                }
            }

            Log(hasAnyFailure ? "Hoàn tất phục hồi (có cảnh báo một số file)." : "Phục hồi dữ liệu hoàn tất 100%!");
            return (!hasAnyFailure, logBuilder.ToString());
        }

        private static string ResolveRestoreTargetPath(string key)
        {
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            return key switch
            {
                "Desktop" => Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                "Documents" => Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "Downloads" => Path.Combine(userProfile, "Downloads"),
                "Pictures" => Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
                "Videos" => Environment.GetFolderPath(Environment.SpecialFolder.MyVideos),
                "ZaloPC" => Path.Combine(localAppData, "ZaloPC"),
                "ChromeBookmarks" => Path.Combine(localAppData, @"Google\Chrome\User Data\Default\Bookmarks"),
                "EdgeBookmarks" => Path.Combine(localAppData, @"Microsoft\Edge\User Data\Default\Bookmarks"),
                "StickyNotes" => Path.Combine(localAppData, @"Packages\Microsoft.MicrosoftStickyNotes_8wekyb3d8bbwe\LocalState\plum.sqlite"),
                "RevitConfig" => Path.Combine(appData, @"Autodesk\Revit"),
                _ => string.Empty
            };
        }

        private static Task<(bool Success, string Detail)> RunRobocopyAsync(
            string sourceDir,
            string destDir,
            string[] excludeDirs,
            bool overwriteExisting)
        {
            return Task.Run(() =>
            {
                Directory.CreateDirectory(destDir);
                int threads = Math.Clamp(Environment.ProcessorCount * 2, 16, 32);
                // /R:0 /W:0 tránh chờ 1s trên mỗi file đang bị khóa; /MT:16..32 tăng tốc copy nhiều file nhỏ
                var args = new StringBuilder($"\"{sourceDir}\" \"{destDir}\" /E /XJ /R:0 /W:0 /MT:{threads} /NP /NFL /NDL");
                if (!overwriteExisting)
                {
                    // Chế độ an toàn: chỉ chép file chưa tồn tại ở đích
                    args.Append(" /XC /XN /XO");
                }
                else
                {
                    // Bỏ qua nếu file đích mới hơn bản backup
                    args.Append(" /XO");
                }

                if (CommonFileExcludes.Length > 0)
                {
                    args.Append(" /XF");
                    foreach (var f in CommonFileExcludes)
                    {
                        args.Append($" \"{f}\"");
                    }
                }

                if (excludeDirs.Length > 0)
                {
                    args.Append(" /XD");
                    foreach (var d in excludeDirs)
                    {
                        args.Append($" \"{d}\"");
                    }
                }

                var psi = new ProcessStartInfo
                {
                    FileName = "robocopy.exe",
                    Arguments = args.ToString(),
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using var proc = Process.Start(psi);
                if (proc == null) return (false, "Không khởi chạy được robocopy.exe");
                string stdout = proc.StandardOutput.ReadToEnd();
                proc.WaitForExit();

                // Mã thoát robocopy 0..7 là thành công (có thể có file mới/khác); >= 8 là có lỗi
                bool ok = proc.ExitCode < 8;
                return (ok, ok ? $"ExitCode={proc.ExitCode}" : $"Robocopy ExitCode={proc.ExitCode}");
            });
        }

        private static long CalculateDirectorySizeSafe(string dirPath, string[] excludeDirs)
        {
            long total = 0;
            try
            {
                var dirInfo = new DirectoryInfo(dirPath);
                if ((dirInfo.Attributes & FileAttributes.ReparsePoint) != 0) return 0;

                foreach (var file in dirInfo.EnumerateFiles())
                {
                    try { total += file.Length; } catch { }
                }

                foreach (var subDir in dirInfo.EnumerateDirectories())
                {
                    if ((subDir.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                    if (excludeDirs.Any(ex => subDir.Name.Equals(ex, StringComparison.OrdinalIgnoreCase))) continue;
                    total += CalculateDirectorySizeSafe(subDir.FullName, excludeDirs);
                }
            }
            catch
            {
                // Bỏ qua thư mục không có quyền đọc
            }
            return total;
        }

        private static List<string> GetMappedNetworkDrives()
        {
            var list = new List<string>();
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c net use",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true
                };
                using var p = Process.Start(psi);
                if (p != null)
                {
                    string outText = p.StandardOutput.ReadToEnd();
                    p.WaitForExit();
                    foreach (var line in outText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        if (line.Contains(@"\\"))
                            list.Add(line.Trim());
                    }
                }
            }
            catch { }
            return list;
        }

        private static List<string> GetInstalledPrograms()
        {
            var apps = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
            string[] regKeys =
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };

            foreach (var root in new[] { Registry.LocalMachine, Registry.CurrentUser })
            {
                foreach (var keyPath in regKeys)
                {
                    try
                    {
                        using var key = root.OpenSubKey(keyPath);
                        if (key == null) continue;
                        foreach (var subName in key.GetSubKeyNames())
                        {
                            using var sub = key.OpenSubKey(subName);
                            string? name = sub?.GetValue("DisplayName") as string;
                            string? ver = sub?.GetValue("DisplayVersion") as string;
                            if (!string.IsNullOrWhiteSpace(name))
                            {
                                apps.Add(string.IsNullOrWhiteSpace(ver) ? name.Trim() : $"{name.Trim()} ({ver.Trim()})");
                            }
                        }
                    }
                    catch { }
                }
            }

            return apps.ToList();
        }

        private static string SanitizeFileName(string name)
        {
            foreach (char c in Path.GetInvalidFileNameChars())
                name = name.Replace(c, '_');
            return name;
        }

        public string FormatBytes(long bytes)
        {
            if (bytes < 0) return "Không rõ";
            string[] units = { "B", "KB", "MB", "GB", "TB" };
            double val = bytes;
            int idx = 0;
            while (val >= 1024 && idx < units.Length - 1)
            {
                val /= 1024;
                idx++;
            }
            return $"{val:0.##} {units[idx]}";
        }
    }
}
