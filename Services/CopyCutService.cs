using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using HoangPhucITToolkit.Services.Interfaces;
using Microsoft.Win32;
using Serilog;

namespace HoangPhucITToolkit.Services
{
    public class CopyCutService : ICopyCutService
    {
        private const string ClsidRoot = @"Software\Classes\CLSID\";
        private const string FirstClsid = "{7B3E5C21-9A4D-4F6B-8E12-C5D0A7F31B94}";
        private static readonly string[] Handlers =
        {
            @"Software\Classes\*\shellex\ContextMenuHandlers\HPCopyCut",
            @"Software\Classes\Directory\shellex\ContextMenuHandlers\HPCopyCut"
        };
        private const string PinOnBackground = @"Software\Classes\Directory\Background\shell\HPCopyCut3";
        private const string PinOnFolder = @"Software\Classes\Directory\shell\HPCopyCut3";

        private const uint ProcessQueryLimitedInformation = 0x1000;
        private const uint TokenQuery = 0x0008;

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int eventId, uint flags, IntPtr a, IntPtr b);

        [DllImport("kernel32.dll")]
        private static extern uint WTSGetActiveConsoleSessionId();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr processHandle, uint desiredAccess, out IntPtr tokenHandle);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        private sealed class UserContext
        {
            public string UserName { get; init; } = string.Empty;
            public string? Sid { get; init; }
            public bool IsDifferentFromProcessUser { get; init; }
            public string ProcessUserName { get; init; } = string.Empty;
            public string InstallDir { get; init; } = string.Empty;
            public string DataDir { get; init; } = string.Empty;
            public string DesktopDir { get; init; } = string.Empty;

            public RegistryKey OpenHive(bool writable)
            {
                if (IsDifferentFromProcessUser && !string.IsNullOrEmpty(Sid))
                {
                    var key = Registry.Users.OpenSubKey(Sid, writable);
                    if (key != null) return key;
                }
                return RegistryKey.OpenBaseKey(RegistryHive.CurrentUser, RegistryView.Default);
            }
        }

        public static string InstallDir => ResolveUserContext().InstallDir;
        public static string DataDir => ResolveUserContext().DataDir;

        private static UserContext ResolveUserContext()
        {
            var processIdentity = WindowsIdentity.GetCurrent();
            string processUser = processIdentity.Name;
            string? processSid = processIdentity.User?.Value;

            string fallbackInstall = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HP-CopyCut");
            string fallbackData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HP-CopyCut");
            string fallbackDesktop = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

            try
            {
                uint activeSession = WTSGetActiveConsoleSessionId();
                var explorers = Process.GetProcessesByName("explorer");
                Process? explorer = explorers.FirstOrDefault(p => (uint)p.SessionId == activeSession)
                    ?? explorers.FirstOrDefault();

                if (explorer != null)
                {
                    IntPtr hProc = OpenProcess(ProcessQueryLimitedInformation, false, explorer.Id);
                    if (hProc != IntPtr.Zero)
                    {
                        try
                        {
                            if (OpenProcessToken(hProc, TokenQuery, out IntPtr hToken))
                            {
                                try
                                {
                                    using var targetIdentity = new WindowsIdentity(hToken);
                                    string targetUser = targetIdentity.Name;
                                    string? targetSid = targetIdentity.User?.Value;

                                    if (!string.IsNullOrEmpty(targetSid) &&
                                        !string.Equals(targetSid, processSid, StringComparison.OrdinalIgnoreCase))
                                    {
                                        string? profileDir = GetProfileDirectory(targetSid);
                                        if (!string.IsNullOrEmpty(profileDir) && Directory.Exists(profileDir))
                                        {
                                            string localAppData = GetUserShellFolder(targetSid, "Local AppData", profileDir)
                                                ?? Path.Combine(profileDir, "AppData", "Local");
                                            string roamingAppData = GetUserShellFolder(targetSid, "AppData", profileDir)
                                                ?? Path.Combine(profileDir, "AppData", "Roaming");
                                            string desktop = GetUserShellFolder(targetSid, "Desktop", profileDir)
                                                ?? Path.Combine(profileDir, "Desktop");

                                            if (!Directory.Exists(desktop))
                                                desktop = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);

                                            return new UserContext
                                            {
                                                UserName = targetUser,
                                                Sid = targetSid,
                                                IsDifferentFromProcessUser = true,
                                                ProcessUserName = processUser,
                                                InstallDir = Path.Combine(localAppData, "HP-CopyCut"),
                                                DataDir = Path.Combine(roamingAppData, "HP-CopyCut"),
                                                DesktopDir = desktop
                                            };
                                        }
                                    }
                                }
                                finally
                                {
                                    CloseHandle(hToken);
                                }
                            }
                        }
                        finally
                        {
                            CloseHandle(hProc);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Could not resolve interactive user context for HP-CopyCut; falling back to current process user.");
            }

            return new UserContext
            {
                UserName = processUser,
                Sid = processSid,
                IsDifferentFromProcessUser = false,
                ProcessUserName = processUser,
                InstallDir = fallbackInstall,
                DataDir = fallbackData,
                DesktopDir = fallbackDesktop
            };
        }

        private static string? GetProfileDirectory(string sid)
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                $@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\{sid}");
            return key?.GetValue("ProfileImagePath") as string;
        }

        private static string? GetUserShellFolder(string sid, string valueName, string profileDir)
        {
            try
            {
                using var key = Registry.Users.OpenSubKey(
                    $@"{sid}\Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders");
                if (key?.GetValue(valueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames) is string raw &&
                    !string.IsNullOrWhiteSpace(raw))
                {
                    string expanded = raw.Replace("%USERPROFILE%", profileDir, StringComparison.OrdinalIgnoreCase);
                    expanded = Environment.ExpandEnvironmentVariables(expanded);
                    return expanded;
                }
            }
            catch { }
            return null;
        }

        public Task<CopyCutStatusInfo> GetStatusAsync()
        {
            return Task.Run(() =>
            {
                var ctx = ResolveUserContext();
                using var hive = ctx.OpenHive(writable: false);

                string? clsid = null;
                foreach (string h in Handlers)
                {
                    using var key = hive.OpenSubKey(h);
                    if (key?.GetValue("") is string val && Guid.TryParse(val, out Guid parsed))
                    {
                        clsid = parsed.ToString("B").ToUpperInvariant();
                        break;
                    }
                }

                string? dllPath = null;
                if (!string.IsNullOrEmpty(clsid))
                {
                    using var inproc = hive.OpenSubKey(ClsidRoot + clsid + @"\InprocServer32");
                    dllPath = inproc?.GetValue("") as string;
                }

                string exePath = Path.Combine(ctx.InstallDir, "HP-CopyCut.exe");
                bool exeExists = File.Exists(exePath);
                bool dllExists = !string.IsNullOrEmpty(dllPath) && File.Exists(dllPath);
                bool isInstalled = !string.IsNullOrEmpty(clsid) && exeExists && dllExists;

                int logCount = 0;
                string logPath = Path.Combine(ctx.DataDir, "nhatky.csv");
                if (File.Exists(logPath))
                {
                    try
                    {
                        var lines = File.ReadAllLines(logPath, Encoding.UTF8);
                        logCount = Math.Max(0, lines.Count(l => !string.IsNullOrWhiteSpace(l)) - 1);
                    }
                    catch { }
                }

                int recentCount = 0;
                string recentPath = Path.Combine(ctx.DataDir, "gan-day.txt");
                if (File.Exists(recentPath))
                {
                    try
                    {
                        recentCount = File.ReadAllLines(recentPath, Encoding.UTF8)
                            .Count(l => !string.IsNullOrWhiteSpace(l));
                    }
                    catch { }
                }

                string userNote = ctx.IsDifferentFromProcessUser
                    ? $"{ctx.UserName} (đang dùng phiên User thay vì {ctx.ProcessUserName})"
                    : ctx.UserName;

                string summary;
                if (isInstalled)
                {
                    summary = $"Trạng thái: ĐÃ CÀI ĐẶT ({Path.GetFileName(dllPath)}) — Tài khoản: {userNote} | Nhật ký: {logCount} lượt | Gần đây: {recentCount} nơi";
                }
                else if (!string.IsNullOrEmpty(clsid))
                {
                    summary = $"Trạng thái: ĐĂNG KÝ CHƯA ĐẦY ĐỦ (thiếu tệp tại {ctx.InstallDir}) — Tài khoản: {userNote}";
                }
                else
                {
                    summary = $"Trạng thái: CHƯA CÀI ĐẶT menu chuột phải CDE — Tài khoản: {userNote} | Nhật ký: {logCount} lượt";
                }

                return new CopyCutStatusInfo
                {
                    IsInstalled = isInstalled,
                    CurrentUser = ctx.UserName,
                    InstallDir = ctx.InstallDir,
                    DataDir = ctx.DataDir,
                    RegisteredClsid = clsid,
                    RegisteredDllPath = dllPath,
                    ExeExists = exeExists,
                    DllExists = dllExists,
                    LogEntryCount = logCount,
                    RecentCount = recentCount,
                    SummaryText = summary
                };
            });
        }

        public Task<(bool success, string message)> InstallAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    var ctx = ResolveUserContext();
                    byte[] exeBytes = ReadEmbeddedResource("HP-CopyCut.exe");
                    byte[] dllBytes = ReadEmbeddedResource("HPCopyCutMenu.dll");

                    Directory.CreateDirectory(ctx.InstallDir);

                    string exeDest = Path.Combine(ctx.InstallDir, "HP-CopyCut.exe");
                    WriteBytesIfChanged(exeDest, exeBytes);

                    byte[] digest = MD5.HashData(dllBytes);
                    string hash = BitConverter.ToString(digest).Replace("-", "").Substring(0, 8);
                    string clsid = new Guid(digest).ToString("B").ToUpperInvariant();
                    string dllDest = Path.Combine(ctx.InstallDir, $"HPCopyCutMenu_{hash}.dll");
                    WriteBytesIfChanged(dllDest, dllBytes);

                    using var hive = ctx.OpenHive(writable: true);
                    RemoveRegistryKeys(hive);

                    using (var clsidKey = hive.CreateSubKey(ClsidRoot + clsid))
                    {
                        clsidKey.SetValue("", "HP-CopyCut menu");
                        using var inproc = clsidKey.CreateSubKey("InprocServer32");
                        inproc.SetValue("", dllDest);
                        inproc.SetValue("ThreadingModel", "Apartment");
                    }

                    foreach (string h in Handlers)
                    {
                        using var handlerKey = hive.CreateSubKey(h);
                        handlerKey.SetValue("", clsid);
                    }

                    foreach (string oldDll in Directory.GetFiles(ctx.InstallDir, "HPCopyCutMenu_*.dll"))
                    {
                        if (!string.Equals(oldDll, dllDest, StringComparison.OrdinalIgnoreCase))
                        {
                            try { File.Delete(oldDll); } catch { }
                        }
                    }

                    SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);

                    Log.Information("Installed HP-CopyCut shell menu for {User} at {InstallDir} (CLSID {Clsid})",
                        ctx.UserName, ctx.InstallDir, clsid);

                    return (true,
                        $"Đã cài đặt thành công menu chuột phải \"CDE: Chép đến\" và \"CDE: Di chuyển đến\"!\n" +
                        $"• Tài khoản được cài: {ctx.UserName}\n" +
                        $"• Thư mục chạy: {ctx.InstallDir}\n" +
                        $"• DLL: {Path.GetFileName(dllDest)} ({clsid})");
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Failed to install HP-CopyCut");
                    return (false, $"Lỗi khi cài đặt HP-CopyCut: {ex.Message}");
                }
            });
        }

        public Task<(bool success, string message)> UninstallAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    var ctx = ResolveUserContext();
                    using var hive = ctx.OpenHive(writable: true);
                    RemoveRegistryKeys(hive);
                    SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);

                    int lockedDlls = 0;
                    if (Directory.Exists(ctx.InstallDir))
                    {
                        string exe = Path.Combine(ctx.InstallDir, "HP-CopyCut.exe");
                        if (File.Exists(exe))
                        {
                            try { File.Delete(exe); } catch { }
                        }

                        foreach (string dll in Directory.GetFiles(ctx.InstallDir, "HPCopyCutMenu*.dll"))
                        {
                            try { File.Delete(dll); }
                            catch { lockedDlls++; }
                        }

                        try
                        {
                            if (!Directory.EnumerateFileSystemEntries(ctx.InstallDir).Any())
                                Directory.Delete(ctx.InstallDir);
                        }
                        catch { }
                    }

                    string extra = lockedDlls > 0
                        ? $"\n(Có {lockedDlls} tệp DLL đang được Windows Explorer giữ tạm, sẽ tự dọn khi khởi động lại Explorer hoặc đăng xuất.)"
                        : string.Empty;

                    Log.Information("Uninstalled HP-CopyCut shell menu for {User} (lockedDlls={LockedDlls})", ctx.UserName, lockedDlls);
                    return (true, $"Đã gỡ bỏ menu chuột phải \"CDE: Chép đến / Di chuyển đến\" khỏi tài khoản {ctx.UserName}.{extra}");
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Failed to uninstall HP-CopyCut");
                    return (false, $"Lỗi khi gỡ bỏ HP-CopyCut: {ex.Message}");
                }
            });
        }

        public Task<(bool success, string content)> ReadRecentLogsAsync(int maxEntries = 40)
        {
            return Task.Run(() =>
            {
                var ctx = ResolveUserContext();
                string logPath = Path.Combine(ctx.DataDir, "nhatky.csv");
                if (!File.Exists(logPath))
                {
                    return (false, $"Chưa có nhật ký thao tác nào cho tài khoản {ctx.UserName} tại:\n{logPath}");
                }

                try
                {
                    var lines = File.ReadAllLines(logPath, Encoding.UTF8)
                        .Where(l => !string.IsNullOrWhiteSpace(l))
                        .ToList();

                    if (lines.Count <= 1)
                    {
                        return (false, $"Tệp nhật ký hiện chưa có bản ghi nào ({logPath}).");
                    }

                    var dataLines = lines.Skip(1).TakeLast(maxEntries).Reverse().ToList();
                    var sb = new StringBuilder();
                    sb.AppendLine($"=== Nhật ký HP-CopyCut ({dataLines.Count} bản ghi gần nhất / tổng {lines.Count - 1}) ===");
                    sb.AppendLine($"Tài khoản: {ctx.UserName}");
                    sb.AppendLine($"Tệp: {logPath}");
                    sb.AppendLine();

                    foreach (string line in dataLines)
                    {
                        var cols = ParseCsvLine(line);
                        if (cols.Count >= 8)
                        {
                            sb.AppendLine($"[{cols[0]}] [{cols[6]}] {cols[3]} | {cols[1]}@{cols[2]}");
                            sb.AppendLine($"  Nguồn : {cols[4]}");
                            sb.AppendLine($"  Đích  : {cols[5]}");
                            if (!string.IsNullOrWhiteSpace(cols[7]))
                                sb.AppendLine($"  Chi tiết: {cols[7]}");
                        }
                        else
                        {
                            sb.AppendLine(line);
                        }
                    }

                    return (true, sb.ToString());
                }
                catch (Exception ex)
                {
                    return (false, $"Lỗi đọc nhật ký {logPath}: {ex.Message}");
                }
            });
        }

        public Task<(bool success, string message)> ClearRecentDestinationsAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    var ctx = ResolveUserContext();
                    string recentPath = Path.Combine(ctx.DataDir, "gan-day.txt");
                    if (!File.Exists(recentPath))
                        return (true, $"Danh sách thư mục vừa dùng của {ctx.UserName} hiện đang trống.");

                    File.Delete(recentPath);
                    return (true, $"Đã xóa sạch danh sách thư mục vừa dùng (gan-day.txt) cho tài khoản {ctx.UserName}.");
                }
                catch (Exception ex)
                {
                    return (false, $"Không thể xóa danh sách gần đây: {ex.Message}");
                }
            });
        }

        public void OpenDataFolder()
        {
            string dir = ResolveUserContext().DataDir;
            Directory.CreateDirectory(dir);
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"\"{dir}\"",
                UseShellExecute = true
            });
        }

        public Task<(bool success, string filePath, string message)> ExportInstallerBatAsync(string? targetDirectory = null)
        {
            return Task.Run(() =>
            {
                try
                {
                    var ctx = ResolveUserContext();
                    string dir = string.IsNullOrWhiteSpace(targetDirectory)
                        ? ctx.DesktopDir
                        : targetDirectory;

                    if (string.IsNullOrWhiteSpace(dir))
                        dir = Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory);

                    Directory.CreateDirectory(dir);
                    string outPath = Path.Combine(dir, "Cai-Dat-HP-CopyCut-1Click.bat");

                    byte[] exeBytes = ReadEmbeddedResource("HP-CopyCut.exe");
                    byte[] dllBytes = ReadEmbeddedResource("HPCopyCutMenu.dll");

                    string exeB64 = WrapBase64(Convert.ToBase64String(exeBytes), 120);
                    string dllB64 = WrapBase64(Convert.ToBase64String(dllBytes), 120);

                    var sb = new StringBuilder();
                    sb.AppendLine("@echo off");
                    sb.AppendLine("chcp 65001 >nul");
                    sb.AppendLine("title Hoang Phuc IT - Cai Dat Menu Chuot Phai CDE (HP-CopyCut)");
                    sb.AppendLine("setlocal");
                    sb.AppendLine("set \"BAT_FILE=%~f0\"");
                    sb.AppendLine("set \"ACTION=--install\"");
                    sb.AppendLine("if /i \"%~1\"==\"uninstall\" set \"ACTION=--uninstall\"");
                    sb.AppendLine("if /i \"%~1\"==\"--uninstall\" set \"ACTION=--uninstall\"");
                    sb.AppendLine("set \"STAGE_DIR=%TEMP%\\HP-CopyCut-Setup-%RANDOM%\"");
                    sb.AppendLine("mkdir \"%STAGE_DIR%\" >nul 2>&1");
                    sb.AppendLine("echo [+] Dang giai nen goi HP-CopyCut...");
                    sb.AppendLine("powershell.exe -NoProfile -ExecutionPolicy Bypass -Command \"$lines = Get-Content -LiteralPath $env:BAT_FILE -Encoding UTF8; function Extract($tag, $out) { $s = [Array]::IndexOf($lines, '::BEGIN_' + $tag + '::'); $e = [Array]::IndexOf($lines, '::END_' + $tag + '::'); if ($s -lt 0 -or $e -le $s) { throw ('Thieu du lieu ' + $tag) }; $b64 = ($lines[($s+1)..($e-1)] -join '').Trim(); [IO.File]::WriteAllBytes($out, [Convert]::FromBase64String($b64)) }; Extract 'EXE' (Join-Path $env:STAGE_DIR 'HP-CopyCut.exe'); Extract 'DLL' (Join-Path $env:STAGE_DIR 'HPCopyCutMenu.dll')\"");
                    sb.AppendLine("if errorlevel 1 (");
                    sb.AppendLine("    echo [LOI] Khong giai nen duoc goi cai dat HP-CopyCut.");
                    sb.AppendLine("    rmdir /s /q \"%STAGE_DIR%\" >nul 2>&1");
                    sb.AppendLine("    pause");
                    sb.AppendLine("    exit /b 1");
                    sb.AppendLine(")");
                    sb.AppendLine("echo [+] Dang thuc thi %ACTION% cho tai khoan hien tai (%USERNAME%)...");
                    sb.AppendLine("\"%STAGE_DIR%\\HP-CopyCut.exe\" %ACTION%");
                    sb.AppendLine("set \"ERR=%ERRORLEVEL%\"");
                    sb.AppendLine("rmdir /s /q \"%STAGE_DIR%\" >nul 2>&1");
                    sb.AppendLine("exit /b %ERR%");
                    sb.AppendLine("::BEGIN_EXE::");
                    sb.AppendLine(exeB64);
                    sb.AppendLine("::END_EXE::");
                    sb.AppendLine("::BEGIN_DLL::");
                    sb.AppendLine(dllB64);
                    sb.AppendLine("::END_DLL::");

                    File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));

                    return (true, outPath,
                        $"Đã xuất gói cài đặt 1-Click độc lập ra Desktop của {ctx.UserName}:\n{outPath}\n\nNhân viên chỉ cần nhấp đúp để cài menu \"CDE: Chép đến / Di chuyển đến\" cho đúng tài khoản Windows của mình (không cần quyền Admin). Muốn gỡ có thể chạy kèm tham số --uninstall.");
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Failed to export HP-CopyCut 1-click installer");
                    return (false, string.Empty, $"Lỗi xuất gói cài đặt 1-Click: {ex.Message}");
                }
            });
        }

        private static void RemoveRegistryKeys(RegistryKey hive)
        {
            var clsids = new List<string> { FirstClsid };
            foreach (string h in Handlers)
            {
                using (var k = hive.OpenSubKey(h))
                {
                    if (k?.GetValue("") is string val && Guid.TryParse(val, out Guid g))
                    {
                        clsids.Add(g.ToString("B").ToUpperInvariant());
                    }
                }
                hive.DeleteSubKeyTree(h, false);
            }

            foreach (string c in clsids.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                hive.DeleteSubKeyTree(ClsidRoot + c, false);
            }

            hive.DeleteSubKeyTree(PinOnBackground, false);
            hive.DeleteSubKeyTree(PinOnFolder, false);

            foreach (string root in new[] { @"Software\Classes\*\shell\", @"Software\Classes\Directory\shell\" })
            {
                foreach (string k in new[] { "HPCopyCut", "HPCopyCut1", "HPCopyCut2", "HPCopyCut3" })
                {
                    hive.DeleteSubKeyTree(root + k, false);
                }
            }
        }

        private static byte[] ReadEmbeddedResource(string fileName)
        {
            var asm = Assembly.GetExecutingAssembly();
            string? resourceName = asm.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith(fileName, StringComparison.OrdinalIgnoreCase));

            if (resourceName != null)
            {
                using Stream? stream = asm.GetManifestResourceStream(resourceName);
                if (stream != null)
                {
                    using var ms = new MemoryStream();
                    stream.CopyTo(ms);
                    return ms.ToArray();
                }
            }

            string diskPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "CopyCut", fileName);
            if (File.Exists(diskPath))
                return File.ReadAllBytes(diskPath);

            throw new FileNotFoundException($"Không tìm thấy tài nguyên nhúng '{fileName}' trong ứng dụng.");
        }

        private static void WriteBytesIfChanged(string path, byte[] data)
        {
            if (File.Exists(path))
            {
                try
                {
                    byte[] existing = File.ReadAllBytes(path);
                    if (existing.Length == data.Length && existing.AsSpan().SequenceEqual(data))
                        return;
                }
                catch { }
            }

            File.WriteAllBytes(path, data);
        }

        private static string WrapBase64(string base64, int lineWidth)
        {
            var sb = new StringBuilder(base64.Length + base64.Length / lineWidth * 2);
            for (int i = 0; i < base64.Length; i += lineWidth)
            {
                int len = Math.Min(lineWidth, base64.Length - i);
                sb.AppendLine(base64.Substring(i, len));
            }
            return sb.ToString().TrimEnd('\r', '\n');
        }

        private static List<string> ParseCsvLine(string line)
        {
            var result = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            for (int i = 0; i < line.Length; i++)
            {
                char ch = line[i];
                if (inQuotes)
                {
                    if (ch == '"')
                    {
                        if (i + 1 < line.Length && line[i + 1] == '"')
                        {
                            current.Append('"');
                            i++;
                        }
                        else
                        {
                            inQuotes = false;
                        }
                    }
                    else
                    {
                        current.Append(ch);
                    }
                }
                else
                {
                    if (ch == '"')
                    {
                        inQuotes = true;
                    }
                    else if (ch == ',')
                    {
                        result.Add(current.ToString());
                        current.Clear();
                    }
                    else
                    {
                        current.Append(ch);
                    }
                }
            }

            result.Add(current.ToString());
            return result;
        }
    }
}
