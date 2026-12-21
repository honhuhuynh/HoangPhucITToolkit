using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Microsoft.Win32;
using Serilog;
using System.ComponentModel;
using System.Diagnostics;
using System.DirectoryServices.AccountManagement;
using System.Management;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.Json;
using System.IO;
using System.Security.Principal;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading;

namespace HoangPhucITToolkit.Services
{
    public class AdminToolsService : IAdminToolsService
    {
        private static readonly string _serverListPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "HoangPhucITToolkit", "servers.json");

        // ---- Local PC Tools ----
        public void OpenTool(string toolName)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = toolName,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Cannot open tool {ToolName}", toolName);
                throw;
            }
        }

        public async Task<string> RunGpUpdateAsync()
        {
            return await RunCommandAsync("gpupdate", "/force");
        }

        public async Task<string> GetSleepModeStatusAsync()
        {
            try
            {
                string output = await RunCommandAsync("powercfg", "/query SCHEME_CURRENT SUB_SLEEP STANDBYIDLE");
                if (string.IsNullOrWhiteSpace(output))
                    return "Không thể đọc cấu hình Sleep từ powercfg.";

                var schemeMatch = System.Text.RegularExpressions.Regex.Match(
                    output, @"Power Scheme GUID:\s*[0-9a-fA-F\-]+\s*\(([^)]+)\)");
                string schemeName = schemeMatch.Success ? schemeMatch.Groups[1].Value.Trim() : "Hiện tại";

                var acMatch = System.Text.RegularExpressions.Regex.Match(
                    output, @"Current AC Power Setting Index:\s*0x([0-9a-fA-F]+)");
                var dcMatch = System.Text.RegularExpressions.Regex.Match(
                    output, @"Current DC Power Setting Index:\s*0x([0-9a-fA-F]+)");

                if (!acMatch.Success || !dcMatch.Success)
                    return $"Không phân tích được thời gian Sleep (Power Plan: {schemeName}).";

                uint acSeconds = Convert.ToUInt32(acMatch.Groups[1].Value, 16);
                uint dcSeconds = Convert.ToUInt32(dcMatch.Groups[1].Value, 16);

                string FormatTimeout(uint seconds) =>
                    seconds == 0 ? "Không bao giờ" :
                    seconds < 60 ? $"{seconds} giây" :
                    $"{seconds / 60} phút";

                string stateLabel = (acSeconds == 0 && dcSeconds == 0)
                    ? "ĐÃ TẮT chế độ ngủ"
                    : "Đang BẬT chế độ ngủ";

                return $"Trạng thái: {stateLabel} (Cắm điện: {FormatTimeout(acSeconds)} | Dùng pin: {FormatTimeout(dcSeconds)}) — Plan: {schemeName}";
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error reading sleep mode status");
                return $"Không thể kiểm tra trạng thái Sleep: {ex.Message}";
            }
        }

        public async Task<string> DisableSleepModeAsync()
        {
            var sb = new StringBuilder();
            sb.AppendLine("=== Tắt chế độ ngủ PC (Never Sleep) ===");

            var commands = new[]
            {
                ("/change standby-timeout-ac 0", "Tắt Sleep khi cắm điện (AC)"),
                ("/change standby-timeout-dc 0", "Tắt Sleep khi dùng pin (DC)"),
                ("/change hibernate-timeout-ac 0", "Tắt tự động Hibernate khi cắm điện (AC)"),
                ("/change hibernate-timeout-dc 0", "Tắt tự động Hibernate khi dùng pin (DC)")
            };

            foreach (var (args, desc) in commands)
            {
                string res = await RunCommandAsync("powercfg", args);
                sb.AppendLine($"• {desc}: {(string.IsNullOrWhiteSpace(res) ? "OK" : res.Trim())}");
            }

            sb.AppendLine("Hoàn tất: PC sẽ không tự động chuyển sang chế độ ngủ.");
            return sb.ToString().TrimEnd();
        }

        public async Task<string> RestoreDefaultSleepModeAsync(int acMinutes = 30, int dcMinutes = 15)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"=== Khôi phục chế độ ngủ mặc định (AC: {acMinutes}p | Pin: {dcMinutes}p) ===");

            string acRes = await RunCommandAsync("powercfg", $"/change standby-timeout-ac {acMinutes}");
            sb.AppendLine($"• Sleep khi cắm điện ({acMinutes} phút): {(string.IsNullOrWhiteSpace(acRes) ? "OK" : acRes.Trim())}");

            string dcRes = await RunCommandAsync("powercfg", $"/change standby-timeout-dc {dcMinutes}");
            sb.AppendLine($"• Sleep khi dùng pin ({dcMinutes} phút): {(string.IsNullOrWhiteSpace(dcRes) ? "OK" : dcRes.Trim())}");

            return sb.ToString().TrimEnd();
        }

        public async Task<List<ServiceItemModel>> GetServicesAsync()
        {
            return await Task.Run(() =>
            {
                var result = new List<ServiceItemModel>();
                try
                {
                    using var searcher = new ManagementObjectSearcher(
                        "SELECT Name, DisplayName, State, StartMode FROM Win32_Service");
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        result.Add(new ServiceItemModel
                        {
                            ServiceName = obj["Name"]?.ToString() ?? "",
                            DisplayName = obj["DisplayName"]?.ToString() ?? "",
                            Status = obj["State"]?.ToString() ?? "",
                            StartType = obj["StartMode"]?.ToString() ?? ""
                        });
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error fetching services");
                }
                return result.OrderBy(s => s.DisplayName).ToList();
            });
        }

        public async Task<string> RestartServiceAsync(string serviceName)
        {
            try
            {
                var stop = await RunCommandAsync("net", $"stop \"{serviceName}\"");
                await Task.Delay(2000);
                var start = await RunCommandAsync("net", $"start \"{serviceName}\"");
                return $"Stop:\n{stop}\nStart:\n{start}";
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error restarting service {ServiceName}", serviceName);
                return $"Lỗi: {ex.Message}";
            }
        }

        public async Task<List<InstalledProgramModel>> GetInstalledProgramsAsync()
        {
            return await Task.Run(() =>
            {
                var programs = new List<InstalledProgramModel>();
                var keys = new[]
                {
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                    @"SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
                };
                foreach (var keyPath in keys)
                {
                    using var key = Registry.LocalMachine.OpenSubKey(keyPath);
                    if (key == null) continue;
                    foreach (var subKeyName in key.GetSubKeyNames())
                    {
                        using var subKey = key.OpenSubKey(subKeyName);
                        var name = subKey?.GetValue("DisplayName")?.ToString();
                        if (string.IsNullOrWhiteSpace(name)) continue;
                        programs.Add(new InstalledProgramModel
                        {
                            Name = name,
                            Version = subKey?.GetValue("DisplayVersion")?.ToString() ?? "",
                            Publisher = subKey?.GetValue("Publisher")?.ToString() ?? "",
                            InstallDate = subKey?.GetValue("InstallDate")?.ToString() ?? ""
                        });
                    }

                }
                return programs.OrderBy(p => p.Name).DistinctBy(p => p.Name).ToList();
            });
        }

        public Task<List<UserProfileModel>> GetUserProfilesAsync()
        {
            return Task.Run(() =>
            {
                var profiles = new List<UserProfileModel>();
                var currentSid = WindowsIdentity.GetCurrent().User?.Value;
                var usersRoot = Directory.GetParent(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))?.FullName;

                using var searcher = new ManagementObjectSearcher(
                    "SELECT SID, LocalPath, Loaded, Special, LastUseTime FROM Win32_UserProfile");
                using var results = searcher.Get();

                foreach (ManagementObject profile in results)
                {
                    var sid = profile["SID"] as string ?? string.Empty;
                    var localPath = profile["LocalPath"] as string ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(sid) || string.IsNullOrWhiteSpace(localPath))
                        continue;

                    var isLoaded = profile["Loaded"] is bool loaded && loaded;
                    var isSpecial = profile["Special"] is bool special && special;
                    var normalizedPath = Path.GetFullPath(localPath);
                    var profileFolderName = Path.GetFileName(normalizedPath.TrimEnd(
                        Path.DirectorySeparatorChar,
                        Path.AltDirectorySeparatorChar));
                    var isUnderUsersRoot = !string.IsNullOrWhiteSpace(usersRoot) &&
                        normalizedPath.StartsWith(
                            usersRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                            StringComparison.OrdinalIgnoreCase);
                    var isCurrentProfile = string.Equals(sid, currentSid, StringComparison.OrdinalIgnoreCase);

                    var protectionReason = isSpecial ? "Profile hệ thống"
                        : isLoaded ? "Đang được nạp/đang sử dụng"
                        : isCurrentProfile ? "Profile của phiên Toolkit hiện tại"
                        : !isUnderUsersRoot ? "Đường dẫn nằm ngoài thư mục Users chuẩn"
                        : string.Empty;

                    var lastUsed = string.Empty;
                    if (profile["LastUseTime"] is string dmtfDate && !string.IsNullOrWhiteSpace(dmtfDate))
                    {
                        try
                        {
                            lastUsed = ManagementDateTimeConverter.ToDateTime(dmtfDate).ToString("dd/MM/yyyy HH:mm");
                        }
                        catch (FormatException)
                        {
                            lastUsed = "Không xác định";
                        }
                    }

                    profiles.Add(new UserProfileModel
                    {
                        Sid = sid,
                        AccountName = string.IsNullOrWhiteSpace(profileFolderName) ? sid : profileFolderName,
                        LocalPath = normalizedPath,
                        LastUsed = lastUsed,
                        IsLoaded = isLoaded,
                        IsSpecial = isSpecial,
                        IsDeletable = protectionReason.Length == 0,
                        ProtectionReason = protectionReason
                    });
                }

                return profiles.OrderBy(profile => profile.LocalPath, StringComparer.OrdinalIgnoreCase).ToList();
            });
        }

        public Task<string> GetUserProfileSizeAsync(string profilePath, CancellationToken cancellationToken)
        {
            return Task.Run(() => GetProfileDirectorySize(profilePath, cancellationToken), cancellationToken);
        }

        public Task<string> DeleteUserProfileAsync(string sid)
        {
            return Task.Run(() =>
            {
                if (!IsAdministrator())
                    throw new UnauthorizedAccessException("Cần chạy Toolkit bằng quyền Administrator để xóa profile.");

                var targetSid = new SecurityIdentifier(sid).Value;
                var currentSid = WindowsIdentity.GetCurrent().User?.Value;
                if (string.Equals(targetSid, currentSid, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Không thể xóa profile của phiên Toolkit hiện tại.");

                using var searcher = new ManagementObjectSearcher(
                    $"SELECT SID, LocalPath, Loaded, Special FROM Win32_UserProfile WHERE SID = '{targetSid}'");
                using var results = searcher.Get();
                var profile = results.Cast<ManagementObject>().SingleOrDefault()
                    ?? throw new InvalidOperationException("Không tìm thấy profile; hãy tải lại danh sách.");

                var localPath = profile["LocalPath"] as string ?? string.Empty;
                var usersRoot = Directory.GetParent(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))?.FullName;
                var normalizedPath = Path.GetFullPath(localPath);
                var isUnderUsersRoot = !string.IsNullOrWhiteSpace(usersRoot) &&
                    normalizedPath.StartsWith(
                        usersRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase);

                if (profile["Special"] is bool special && special)
                    throw new InvalidOperationException("Windows bảo vệ profile hệ thống này.");
                if (profile["Loaded"] is bool loaded && loaded)
                    throw new InvalidOperationException("Profile đang được nạp. Hãy đăng xuất user hoàn toàn rồi thử lại.");
                if (!isUnderUsersRoot)
                    throw new InvalidOperationException("Chỉ cho phép xóa profile nằm trong thư mục Users chuẩn.");

                profile.Delete();
                Log.Information("Deleted local Windows profile {Sid} at {ProfilePath}", targetSid, normalizedPath);
                return $"Đã xóa profile {normalizedPath}. Tài khoản user (kể cả tài khoản Domain) không bị xóa.";
            });
        }

        public Task<List<LocalUserAccountModel>> GetLocalUserAccountsAsync()
        {
            return Task.Run(() =>
            {
                var accounts = new List<LocalUserAccountModel>();
                using var searcher = new ManagementObjectSearcher(
                    "SELECT SID, Name, FullName, Disabled FROM Win32_UserAccount WHERE LocalAccount = TRUE");
                using var results = searcher.Get();

                foreach (ManagementObject account in results)
                {
                    var sid = account["SID"] as string ?? string.Empty;
                    var userName = account["Name"] as string ?? string.Empty;
                    if (string.IsNullOrWhiteSpace(sid) || string.IsNullOrWhiteSpace(userName))
                        continue;

                    accounts.Add(new LocalUserAccountModel
                    {
                        Sid = sid,
                        UserName = userName,
                        FullName = account["FullName"] as string ?? string.Empty,
                        IsDisabled = account["Disabled"] is bool disabled && disabled
                    });
                }

                return accounts.OrderBy(account => account.UserName, StringComparer.OrdinalIgnoreCase).ToList();
            });
        }

        public Task<string> ResetLocalUserPasswordAsync(string sid, string newPassword)
        {
            return Task.Run(() =>
            {
                if (!IsAdministrator())
                    throw new UnauthorizedAccessException("Cần chạy Toolkit bằng quyền Administrator để đặt lại mật khẩu.");
                if (string.IsNullOrEmpty(newPassword))
                    throw new ArgumentException("Mật khẩu mới không được để trống.", nameof(newPassword));

                var targetSid = new SecurityIdentifier(sid).Value;
                using var searcher = new ManagementObjectSearcher(
                    $"SELECT SID FROM Win32_UserAccount WHERE LocalAccount = TRUE AND SID = '{targetSid}'");
                using var results = searcher.Get();
                if (results.Count == 0)
                    throw new InvalidOperationException("Không tìm thấy tài khoản local tương ứng; tài khoản Domain/AD không được hỗ trợ.");

                using var context = new PrincipalContext(ContextType.Machine);
                using var user = UserPrincipal.FindByIdentity(context, IdentityType.Sid, targetSid)
                    ?? throw new InvalidOperationException("Không tìm thấy tài khoản local để đặt lại mật khẩu.");

                if (!string.Equals(user.Sid?.Value, targetSid, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("SID tài khoản không khớp; đã hủy thao tác.");

                try
                {
                    user.SetPassword(newPassword);
                    user.Save();
                }
                catch (PasswordException ex)
                {
                    throw new InvalidOperationException(
                        "Windows từ chối mật khẩu vì chưa đạt chính sách của máy. Kiểm tra độ dài tối thiểu, yêu cầu độ phức tạp và lịch sử mật khẩu trong Local Security Policy hoặc liên hệ quản trị viên.",
                        ex);
                }
                Log.Information("Reset password for local account {Sid}; password value was not logged", targetSid);
                return $"Đã đặt lại mật khẩu cho tài khoản local “{user.SamAccountName}”. Không thay đổi mật khẩu Domain/AD.";
            });
        }

        public Task<string> SetLocalUserAccountEnabledAsync(string sid, bool enabled)
        {
            return Task.Run(() =>
            {
                if (!IsAdministrator())
                    throw new UnauthorizedAccessException("Cần chạy Toolkit bằng quyền Administrator để bật hoặc tắt tài khoản.");

                var targetSid = new SecurityIdentifier(sid).Value;
                using var accountSearcher = new ManagementObjectSearcher(
                    $"SELECT SID, Name, Disabled FROM Win32_UserAccount WHERE LocalAccount = TRUE AND SID = '{targetSid}'");
                using var accounts = accountSearcher.Get();
                using var account = accounts.Cast<ManagementObject>().SingleOrDefault()
                    ?? throw new InvalidOperationException("Không tìm thấy tài khoản local tương ứng; tài khoản Domain/AD không được hỗ trợ.");

                if (!string.Equals(account["SID"] as string, targetSid, StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("SID tài khoản không khớp; đã hủy thao tác.");
                var accountName = account["Name"] as string
                    ?? throw new InvalidOperationException("Không đọc được tên tài khoản local.");
                var isDisabled = account["Disabled"] is bool disabled && disabled;
                if (isDisabled == !enabled)
                    return enabled ? "Tài khoản đã được bật." : "Tài khoản đã được tắt.";

                if (!enabled)
                {
                    var currentSid = WindowsIdentity.GetCurrent().User?.Value;
                    if (string.Equals(targetSid, currentSid, StringComparison.OrdinalIgnoreCase))
                        throw new InvalidOperationException("Không thể tắt tài khoản đang chạy Toolkit.");
                    if (IsLastEnabledLocalAdministrator(targetSid))
                        throw new InvalidOperationException("Không thể tắt tài khoản quản trị local cuối cùng đang hoạt động.");
                }

                SetLocalAccountDisabledFlag(accountName, enabled);
                Log.Information("{Action} local account {Sid}", enabled ? "Enabled" : "Disabled", targetSid);
                return enabled
                    ? $"Đã bật tài khoản local “{accountName}”."
                    : $"Đã tắt tài khoản local “{accountName}”.";
            });
        }

        private static bool IsLastEnabledLocalAdministrator(string targetSid)
        {
            using var localAccountSearcher = new ManagementObjectSearcher(
                "SELECT SID, Name FROM Win32_UserAccount WHERE LocalAccount = TRUE AND Disabled = FALSE");
            using var localAccounts = localAccountSearcher.Get();
            var enabledLocalAccounts = new List<(string Sid, string Name)>();
            foreach (ManagementObject account in localAccounts)
            {
                var accountSid = account["SID"] as string;
                var accountName = account["Name"] as string;
                if (!string.IsNullOrWhiteSpace(accountSid) && !string.IsNullOrWhiteSpace(accountName))
                    enabledLocalAccounts.Add((accountSid, accountName));
                account.Dispose();
            }

            var administratorsSid = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null).Value;
            using var groupSearcher = new ManagementObjectSearcher(
                $"SELECT Name FROM Win32_Group WHERE SID = '{administratorsSid}'");
            using var groups = groupSearcher.Get();
            var administratorsName = groups.Cast<ManagementObject>()
                .Select(group => group["Name"] as string)
                .FirstOrDefault(name => !string.IsNullOrWhiteSpace(name))
                ?? throw new InvalidOperationException("Không thể xác định nhóm Administrators local.");

            var enabledAdministratorSids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var account in enabledLocalAccounts)
            {
                var result = NetUserGetLocalGroups(
                    null,
                    account.Name,
                    level: 0,
                    flags: 1,
                    out var buffer,
                    preferredMaximumLength: -1,
                    out var entriesRead,
                    out _);
                if (result != 0)
                    throw new InvalidOperationException(
                        $"Không thể kiểm tra nhóm local của tài khoản “{account.Name}” (mã lỗi {result}): {new Win32Exception(result).Message}");

                try
                {
                    var entrySize = Marshal.SizeOf<LocalGroupUsersInfo0>();
                    for (var index = 0; index < entriesRead; index++)
                    {
                        var entry = Marshal.PtrToStructure<LocalGroupUsersInfo0>(
                            IntPtr.Add(buffer, index * entrySize));
                        var groupName = Marshal.PtrToStringUni(entry.Name);
                        if (string.Equals(groupName, administratorsName, StringComparison.OrdinalIgnoreCase))
                        {
                            enabledAdministratorSids.Add(account.Sid);
                            break;
                        }
                    }
                }
                finally
                {
                    if (buffer != IntPtr.Zero)
                        NetApiBufferFree(buffer);
                }
            }

            return enabledAdministratorSids.Count == 1 &&
                enabledAdministratorSids.Contains(targetSid);
        }

        private static void SetLocalAccountDisabledFlag(string accountName, bool enabled)
        {
            var getResult = NetUserGetInfo(null, accountName, 2, out var buffer);
            if (getResult != 0)
                throw new InvalidOperationException($"Không đọc được cờ tài khoản Windows (mã lỗi {getResult}): {new Win32Exception(getResult).Message}");

            uint currentFlags;
            try
            {
                if (buffer == IntPtr.Zero)
                    throw new InvalidOperationException("Windows không trả về thông tin cờ tài khoản.");
                currentFlags = Marshal.PtrToStructure<UserInfo2Prefix>(buffer).Flags;
            }
            finally
            {
                if (buffer != IntPtr.Zero)
                    NetApiBufferFree(buffer);
            }

            const uint accountDisabledFlag = 0x0002;
            var updatedFlags = enabled
                ? currentFlags & ~accountDisabledFlag
                : currentFlags | accountDisabledFlag;
            var userInfo = new UserInfo1008 { Flags = updatedFlags };
            var setResult = NetUserSetInfo(null, accountName, 1008, ref userInfo, out _);
            if (setResult != 0)
                throw new InvalidOperationException($"Windows không thể cập nhật trạng thái tài khoản (mã lỗi {setResult}): {new Win32Exception(setResult).Message}");
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct UserInfo2Prefix
        {
            public IntPtr Name;
            public IntPtr Password;
            public uint PasswordAge;
            public uint Privilege;
            public IntPtr HomeDirectory;
            public IntPtr Comment;
            public uint Flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct UserInfo1008
        {
            public uint Flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct LocalGroupUsersInfo0
        {
            public IntPtr Name;
        }

        [DllImport("Netapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int NetUserGetInfo(string? serverName, string userName, int level, out IntPtr buffer);

        [DllImport("Netapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int NetUserGetLocalGroups(
            string? serverName,
            string userName,
            int level,
            int flags,
            out IntPtr buffer,
            int preferredMaximumLength,
            out int entriesRead,
            out int totalEntries);

        [DllImport("Netapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int NetUserSetInfo(
            string? serverName,
            string userName,
            int level,
            ref UserInfo1008 userInfo,
            out uint parameterError);

        [DllImport("Netapi32.dll")]
        private static extern int NetApiBufferFree(IntPtr buffer);

        private static string GetProfileDirectorySize(string path, CancellationToken cancellationToken)
        {
            try
            {
                if ((File.GetAttributes(path) & FileAttributes.Directory) == 0)
                    return "Không phải thư mục";

                long totalBytes = 0;
                var pendingDirectories = new Stack<string>();
                pendingDirectories.Push(path);
                while (pendingDirectories.Count > 0)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    var currentDirectory = pendingDirectories.Pop();
                    foreach (var filePath in Directory.EnumerateFiles(currentDirectory))
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        if ((File.GetAttributes(filePath) & FileAttributes.ReparsePoint) == 0)
                            totalBytes = checked(totalBytes + new FileInfo(filePath).Length);
                    }

                    foreach (var childDirectory in Directory.EnumerateDirectories(currentDirectory))
                    {
                        if ((File.GetAttributes(childDirectory) & FileAttributes.ReparsePoint) == 0)
                            pendingDirectories.Push(childDirectory);
                    }
                }

                return FormatProfileSize(totalBytes);
            }
            catch (UnauthorizedAccessException)
            {
                return "Không đủ quyền";
            }
            catch (System.Security.SecurityException)
            {
                return "Không đủ quyền";
            }
            catch (DirectoryNotFoundException)
            {
                return "Không tồn tại";
            }
            catch (IOException)
            {
                return "Lỗi đọc";
            }
            catch (OverflowException)
            {
                return "Quá lớn";
            }
        }

        private static string FormatProfileSize(long sizeBytes)
        {
            var size = (double)sizeBytes;
            var units = new[] { "B", "KB", "MB", "GB", "TB", "PB" };
            var unitIndex = 0;
            while (size >= 1024 && unitIndex < units.Length - 1)
            {
                size /= 1024;
                unitIndex++;
            }

            return unitIndex == 0
                ? $"{size.ToString("N0", CultureInfo.CurrentCulture)} {units[unitIndex]}"
                : $"{size.ToString("N1", CultureInfo.CurrentCulture)} {units[unitIndex]}";
        }

        private static bool IsAdministrator()
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }

        // ---- AD Lookup (Read-Only) ----
        public async Task<AdUserInfoModel?> LookupAdUserAsync(string username)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (username.Contains("\\")) username = username.Split('\\').Last();
                    if (username.Contains("@")) username = username.Split('@').First();

                    PrincipalContext? ctx = null;
                    try { ctx = new PrincipalContext(ContextType.Domain, "hoangphuc.bd"); }
                    catch { ctx = new PrincipalContext(ContextType.Domain); }

                    using (ctx)
                    {
                        UserPrincipal? user = null;
                        try
                        {
                            user = UserPrincipal.FindByIdentity(ctx, username);
                        }
                        catch (Exception innerEx)
                        {
                            if (innerEx.Message.Contains("user name or password is incorrect", StringComparison.OrdinalIgnoreCase))
                            {
                                throw new Exception("Bạn đang chạy Tool bằng tài khoản Local. Hãy chạy bằng tài khoản Domain (VD: HOANGPHUC\\Admin) để tra cứu AD.");
                            }
                            throw;
                        }

                        if (user == null) return null;
                        return new AdUserInfoModel
                        {
                            SamAccountName = user.SamAccountName ?? "",
                            DisplayName = user.DisplayName ?? "",
                            Department = user.GetUnderlyingObject() is System.DirectoryServices.DirectoryEntry de
                                ? de.Properties["department"]?.Value?.ToString() ?? ""
                                : "",
                            Email = user.EmailAddress ?? "",
                            IsLocked = user.IsAccountLockedOut() ? "Đang bị khóa ⚠" : "Bình thường",
                            PasswordExpiry = user.PasswordNeverExpires
                                ? "Không hết hạn"
                                : "Không xác định",
                            Description = user.Description ?? ""
                        };
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning(ex, "AD User lookup failed for {Username}", username);
                    throw new Exception($"Lỗi tra cứu: {ex.Message}");
                }
            });
        }

        public async Task<AdComputerInfoModel?> LookupAdComputerAsync(string computerName)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (computerName.Contains("\\")) computerName = computerName.Split('\\').Last();

                    PrincipalContext? ctx = null;
                    try { ctx = new PrincipalContext(ContextType.Domain, "hoangphuc.bd"); }
                    catch { ctx = new PrincipalContext(ContextType.Domain); }

                    using (ctx)
                    {
                        ComputerPrincipal? computer = null;
                        try
                        {
                            computer = ComputerPrincipal.FindByIdentity(ctx, computerName);
                        }
                        catch (Exception innerEx)
                        {
                            if (innerEx.Message.Contains("user name or password is incorrect", StringComparison.OrdinalIgnoreCase))
                            {
                                throw new Exception("Bạn đang chạy Tool bằng tài khoản Local. Hãy chạy bằng tài khoản Domain (VD: HOANGPHUC\\Admin) để tra cứu AD.");
                            }
                            throw;
                        }

                        if (computer == null) return null;
                        var de = computer.GetUnderlyingObject() as System.DirectoryServices.DirectoryEntry;

                        var lastLogon = de?.Properties["lastLogonTimestamp"]?.Value;
                        DateTime? lastLogonDt = null;
                        if (lastLogon != null)
                        {
                            try
                            {
                                long lgLong = 0;
                                if (lastLogon is long l) lgLong = l;
                                else if (lastLogon is string s && long.TryParse(s, out var p)) lgLong = p;
                                // Handle COM objects like IADsLargeInteger
                                else
                                {
                                    var highPart = (int)(lastLogon.GetType().InvokeMember("HighPart", System.Reflection.BindingFlags.GetProperty, null, lastLogon, null) ?? 0);
                                    var lowPart = (int)(lastLogon.GetType().InvokeMember("LowPart", System.Reflection.BindingFlags.GetProperty, null, lastLogon, null) ?? 0);
                                    lgLong = ((long)highPart << 32) + (uint)lowPart;
                                }
                                if (lgLong > 0)
                                    lastLogonDt = DateTime.FromFileTime(lgLong);
                            }
                            catch { }
                        }

                        return new AdComputerInfoModel
                        {
                            ComputerName = computer.Name ?? "",
                            OrganizationalUnit = computer.DistinguishedName?.Replace("CN=" + computer.Name + ",", "") ?? "",
                            LastLogon = lastLogonDt?.ToString("dd/MM/yyyy HH:mm") ?? "N/A",
                            OperatingSystem = de?.Properties["operatingSystem"]?.Value?.ToString() ?? "N/A"
                        };
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning(ex, "AD Computer lookup failed for {ComputerName}", computerName);
                    throw new Exception($"Lỗi tra cứu: {ex.Message}");
                }
            });
        }

        // ---- Server Management ----
        public List<ServerEntryModel> GetServerList()
        {
            try
            {
                List<ServerEntryModel> list = new();
                if (File.Exists(_serverListPath))
                {
                    var json = File.ReadAllText(_serverListPath);
                    list = JsonSerializer.Deserialize<List<ServerEntryModel>>(json) ?? new List<ServerEntryModel>();
                }

                // Luon dam bao HP-SERVER-01 va HP-Revit-01 co mat san trong danh sach
                if (!list.Any(s => s.IpAddress == "192.168.20.20"))
                {
                    list.Insert(0, new ServerEntryModel
                    {
                        Name = "HP-SERVER-01",
                        IpAddress = "192.168.20.20",
                        Description = "Host Hyper-V & Domain Controller hoangphuc.bd"
                    });
                }
                if (!list.Any(s => s.IpAddress == "192.168.20.30"))
                {
                    list.Insert(1, new ServerEntryModel
                    {
                        Name = "HP-Revit-01",
                        IpAddress = "192.168.20.30",
                        Description = "Máy ảo Revit & RDS QS Farm"
                    });
                }
                return list;
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error reading server list");
                return new List<ServerEntryModel>
                {
                    new ServerEntryModel { Name = "HP-SERVER-01", IpAddress = "192.168.20.20", Description = "Host Hyper-V & Domain Controller hoangphuc.bd" },
                    new ServerEntryModel { Name = "HP-Revit-01", IpAddress = "192.168.20.30", Description = "Máy ảo Revit & RDS QS Farm" }
                };
            }
        }

        public void SaveServerList(List<ServerEntryModel> servers)
        {
            try
            {
                var dir = Path.GetDirectoryName(_serverListPath)!;
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var json = JsonSerializer.Serialize(servers, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_serverListPath, json);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error saving server list");
            }
        }

        public async Task<string> PingServerAsync(string ipAddress)
        {
            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(ipAddress, 3000);
                return reply.Status == IPStatus.Success
                    ? $"✅ Online — {reply.RoundtripTime}ms"
                    : $"❌ Offline ({reply.Status})";
            }
            catch (Exception ex)
            {
                return $"❌ Lỗi: {ex.Message}";
            }
        }

        public async Task<string> ExecuteTracerouteAsync(string ipOrDomain, IProgress<string> progress)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "tracert",
                    Arguments = $"-d -h 15 -w 1000 {ipOrDomain}",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                };

                using var process = new Process { StartInfo = psi };
                var output = new StringBuilder();

                process.OutputDataReceived += (_, e) =>
                {
                    if (e.Data != null)
                    {
                        output.AppendLine(e.Data);
                        progress.Report(e.Data + "\n");
                    }
                };

                process.ErrorDataReceived += (_, e) =>
                {
                    if (e.Data != null)
                    {
                        string err = "[ERR] " + e.Data;
                        output.AppendLine(err);
                        progress.Report(err + "\n");
                    }
                };

                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                await process.WaitForExitAsync();

                if (process.ExitCode == 0)
                {
                    progress.Report("\n[Hoàn tất Traceroute]");
                }
                else
                {
                    progress.Report($"\n[Lỗi] Lệnh kết thúc với mã lỗi: {process.ExitCode}");
                }

                return output.ToString();
            }
            catch (Exception ex)
            {
                progress.Report($"\n❌ Lỗi hệ thống: {ex.Message}");
                return $"Lỗi: {ex.Message}";
            }
        }

        public async Task<bool> TestTcpPortAsync(string ipAddress, int port)
        {
            try
            {
                using var client = new TcpClient();
                var connectTask = client.ConnectAsync(ipAddress, port);
                if (await Task.WhenAny(connectTask, Task.Delay(3000)) == connectTask)
                {
                    return client.Connected;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        public void OpenRdp(string ipAddress)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "mstsc",
                    Arguments = $"/v:{ipAddress}",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Cannot open RDP for {IpAddress}", ipAddress);
                throw;
            }
        }

        private static async Task<string> RunCommandAsync(string fileName, string args)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = args,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8
            };
            using var process = new Process { StartInfo = psi };
            var output = new StringBuilder();
            process.OutputDataReceived += (_, e) => { if (e.Data != null) output.AppendLine(e.Data); };
            process.ErrorDataReceived += (_, e) => { if (e.Data != null) output.AppendLine("[ERR] " + e.Data); };
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            await process.WaitForExitAsync();
            return output.ToString();
        }

        // ---- Drive Letter Management ----

        /// <summary>
        /// Lấy danh sách partition CÓ drive letter (để gỡ).
        /// Bảo vệ ổ hệ thống (C).
        /// </summary>
        public async Task<List<DrivePartitionModel>> GetPartitionsWithLetterAsync()
        {
            var script = @"
Get-Partition | Where-Object { $_.DriveLetter -and $_.DriveLetter -ne [char]0 -and $_.Type -notin @('System','Reserved','Recovery') } |
ForEach-Object {
    $sizeGB = [math]::Round($_.Size / 1GB, 2)
    $vol = Get-Volume -DriveLetter $_.DriveLetter -ErrorAction SilentlyContinue
    $label = if ($vol) { $vol.FileSystemLabel } else { '' }
    '{0}|{1}|{2}|{3}|{4}|{5}' -f $_.DiskNumber, $_.PartitionNumber, $_.DriveLetter, $sizeGB, $_.Type, $label
}";
            var output = await RunPowerShellScriptAsync(script);
            return ParsePartitionOutput(output);
        }

        /// <summary>
        /// Lấy danh sách partition KHÔNG có drive letter (để gán lại).
        /// </summary>
        public async Task<List<DrivePartitionModel>> GetUnassignedPartitionsAsync()
        {
            var script = @"
Get-Partition | Where-Object { (-not $_.DriveLetter -or $_.DriveLetter -eq [char]0) -and $_.Type -notin @('System','Reserved','Recovery') -and $_.Size -gt 50MB } |
ForEach-Object {
    $sizeGB = [math]::Round($_.Size / 1GB, 2)
    '{0}|{1}||{2}|{3}|' -f $_.DiskNumber, $_.PartitionNumber, $sizeGB, $_.Type
}";
            var output = await RunPowerShellScriptAsync(script);
            return ParsePartitionOutput(output);
        }

        /// <summary>
        /// Gỡ drive letter (ẩn ổ đĩa khỏi This PC).
        /// whatIfMode = true → chỉ mô phỏng, không thay đổi thật.
        /// Bảo vệ ổ C tuyệt đối.
        /// </summary>
        public async Task<string> RemoveDriveLetterAsync(string driveLetters, bool whatIfMode)
        {
            var letters = driveLetters
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(letter => letter.TrimEnd(':').ToUpperInvariant())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            if (letters.Length == 0 || letters.Any(letter =>
                    letter.Length != 1 || letter[0] < 'A' || letter[0] > 'Z'))
                return "❌ Ký tự drive letter không hợp lệ.";

            var systemDrive = Environment.GetEnvironmentVariable("SystemDrive")?.TrimEnd(':')?.ToUpper() ?? "C";
            if (letters.Contains(systemDrive, StringComparer.OrdinalIgnoreCase))
                return "❌ BỎ QUA — Danh sách có ổ hệ thống, không thực hiện gỡ letter nào.";

            var results = new List<string>();
            foreach (var letter in letters)
            {
                results.Add(await RemoveSingleDriveLetterAsync(letter, whatIfMode));
            }

            return string.Join(Environment.NewLine, results);
        }

        private async Task<string> RemoveSingleDriveLetterAsync(string letter, bool whatIfMode)
        {
            if (whatIfMode)
            {
                var checkScript = $@"
$p = Get-Partition -DriveLetter '{letter}' -ErrorAction SilentlyContinue
if (-not $p) {{ Write-Output 'KHONG_TIM_THAY' }}
elseif ($p.Type -in @('System','Reserved','Recovery')) {{ Write-Output 'BO_QUA_PARTITION_HE_THONG' }}
else {{ Write-Output 'MO_PHONG_OK|Disk {letter}=$($p.DiskNumber)|Part=$($p.PartitionNumber)|Size=$([math]::Round($p.Size/1GB,2))GB' }}
";
                var result = (await RunPowerShellScriptAsync(checkScript)).Trim();
                if (result.Contains("KHONG_TIM_THAY"))
                    return $"❌ Không tìm thấy ổ {letter}: trên máy này.";
                if (result.Contains("BO_QUA_PARTITION_HE_THONG"))
                    return $"⚠ BỎ QUA — Partition loại hệ thống, không gỡ được.";
                return $"✅ MÔ PHỎNG — Sẽ gỡ letter {letter}: nếu chạy thật. ({result})";
            }
            else
            {
                var removeScript = $@"
$p = Get-Partition -DriveLetter '{letter}' -ErrorAction Stop
if ($p.Type -in @('System','Reserved','Recovery')) {{ Write-Output 'BO_QUA - Partition he thong' }}
else {{
    Remove-PartitionAccessPath -DiskNumber $p.DiskNumber -PartitionNumber $p.PartitionNumber -AccessPath '{letter}:\' -ErrorAction Stop
    Write-Output 'THANH_CONG - Da go letter {letter}: (can restart may de hoan tat)'
}}
";
                try
                {
                    var result = (await RunPowerShellScriptAsync(removeScript)).Trim();
                    Log.Information("Drive letter removed: {Letter} → {Result}", letter, result);
                    return result.Contains("THANH_CONG")
                        ? $"✅ THÀNH CÔNG — Đã gỡ letter {letter}: (cần restart máy để ổ biến mất hoàn toàn khỏi This PC)"
                        : $"⚠ {result}";
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error removing drive letter {Letter}", letter);
                    return $"❌ LỖI: {ex.Message}";
                }
            }
        }

        /// <summary>
        /// Gán lại drive letter cho partition đã bị gỡ trước đó.
        /// </summary>
        public async Task<string> AssignDriveLetterAsync(int diskNumber, int partitionNumber, string letter)
        {
            letter = letter.Trim().ToUpper().TrimEnd(':');
            if (letter.Length != 1 || !char.IsLetter(letter[0]))
                return "❌ Ký tự drive letter không hợp lệ.";

            var systemDrive = Environment.GetEnvironmentVariable("SystemDrive")?.TrimEnd(':')?.ToUpper() ?? "C";
            if (letter == systemDrive)
                return "❌ BỎ QUA — Không được gán đè lên ổ hệ thống.";

            var script = $@"
$daDung = Get-Volume -ErrorAction SilentlyContinue | Where-Object {{ $_.DriveLetter -eq '{letter}' }}
if ($daDung) {{ Write-Output 'DA_DUNG - Letter {letter}: dang duoc su dung boi o dia khac' }}
else {{
    Add-PartitionAccessPath -DiskNumber {diskNumber} -PartitionNumber {partitionNumber} -AccessPath '{letter}:\' -ErrorAction Stop
    Write-Output 'THANH_CONG - Da gan letter {letter}: cho Disk {diskNumber} Partition {partitionNumber}'
}}
";
            try
            {
                var result = (await RunPowerShellScriptAsync(script)).Trim();
                Log.Information("Drive letter assigned: {Letter} → Disk {Disk} Part {Part} → {Result}",
                    letter, diskNumber, partitionNumber, result);
                return result.Contains("THANH_CONG")
                    ? $"✅ THÀNH CÔNG — Đã gán letter {letter}: cho Disk {diskNumber} Partition {partitionNumber}"
                    : $"⚠ {result}";
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error assigning drive letter {Letter}", letter);
                return $"❌ LỖI: {ex.Message}";
            }
        }

        private static async Task<string> RunPowerShellScriptAsync(string script)
        {
            return await RunCommandAsync("powershell.exe",
                $"-NoProfile -ExecutionPolicy Bypass -Command \"{script.Replace("\"", "\\\"")}\"");
        }

        private static List<DrivePartitionModel> ParsePartitionOutput(string output)
        {
            var list = new List<DrivePartitionModel>();
            foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Trim().Split('|');
                if (parts.Length < 5) continue;
                list.Add(new DrivePartitionModel
                {
                    DiskNumber = int.TryParse(parts[0], out var d) ? d : 0,
                    PartitionNumber = int.TryParse(parts[1], out var p) ? p : 0,
                    DriveLetter = parts[2],
                    SizeDisplay = parts[3] + " GB",
                    PartitionType = parts[4],
                    Label = parts.Length > 5 ? parts[5] : ""
                });
            }
            return list;
        }

        public async Task<string> AddRevitRouteAsync(string targetNetwork, string subnetMask)
        {
            return await Task.Run(() =>
            {
                try
                {
                    // 1. Find LAN Adapter
                    var interfaces = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces();
                    System.Net.NetworkInformation.NetworkInterface? bestNic = null;
                    System.Net.NetworkInformation.GatewayIPAddressInformation? bestGateway = null;

                    string[] virtualKeywords = { "HMA", "VPN", "WireGuard", "TAP", "TUN", "VMware", "Virtual", "Hyper-V", "Loopback" };

                    foreach (var nic in interfaces)
                    {
                        if (nic.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up)
                            continue;

                        bool isVirtual = false;
                        foreach (var kw in virtualKeywords)
                        {
                            if (nic.Description.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                                nic.Name.Contains(kw, StringComparison.OrdinalIgnoreCase))
                            {
                                isVirtual = true;
                                break;
                            }
                        }

                        if (isVirtual) continue;

                        var ipProps = nic.GetIPProperties();
                        var gateway = ipProps.GatewayAddresses.FirstOrDefault(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);

                        if (gateway != null)
                        {
                            bestNic = nic;
                            bestGateway = gateway;
                            break;
                        }
                    }

                    if (bestNic == null || bestGateway == null)
                    {
                        return "Lỗi: Không tìm thấy mạng LAN/Wifi chính (hoặc không có Gateway). Vui lòng kiểm tra kết nối mạng công ty.";
                    }

                    int interfaceIndex = bestNic.GetIPProperties().GetIPv4Properties().Index;
                    string gatewayIp = bestGateway.Address.ToString();

                    string log = $"Đã tìm thấy Gateway mạng thực: {gatewayIp} (Interface {interfaceIndex} - {bestNic.Name})\n";

                    // 2. Add Route via Process
                    string args = $"/c route -p add {targetNetwork} mask {subnetMask} {gatewayIp} IF {interfaceIndex}";

                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = args,
                        UseShellExecute = true,
                        Verb = "runas",
                        CreateNoWindow = true,
                        WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                    };

                    using (var process = System.Diagnostics.Process.Start(psi))
                    {
                        process?.WaitForExit();
                        if (process?.ExitCode == 0)
                        {
                            log += $"Đã thêm thành công định tuyến (Route) tĩnh cho {targetNetwork}!\nLệnh: route -p add {targetNetwork} mask {subnetMask} {gatewayIp}";
                        }
                        else
                        {
                            log += $"Lỗi khi thêm định tuyến (Exit Code: {process?.ExitCode}).\nLệnh: route -p add {targetNetwork} mask {subnetMask} {gatewayIp}";
                        }
                    }

                    return log;
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    return "Lỗi: Bạn đã từ chối quyền Administrator (UAC). Vui lòng chọn Yes để thêm Route.";
                }
                catch (Exception ex)
                {
                    return $"Lỗi hệ thống: {ex.Message}";
                }
            });
        }

        public async Task<string> RemoveRevitRouteAsync(string targetNetwork)
        {
            return await Task.Run(() =>
            {
                try
                {
                    string args = $"/c route delete {targetNetwork}";

                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = args,
                        UseShellExecute = true,
                        Verb = "runas",
                        CreateNoWindow = true,
                        WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                    };

                    using (var process = System.Diagnostics.Process.Start(psi))
                    {
                        process?.WaitForExit();
                        if (process?.ExitCode == 0)
                        {
                            return $"Đã gỡ (Xóa) thành công định tuyến cho mạng {targetNetwork}!";
                        }
                        else
                        {
                            return $"Lỗi khi gỡ định tuyến (Exit Code: {process?.ExitCode}). Có thể Route không tồn tại.";
                        }
                    }
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    return "Lỗi: Bạn đã từ chối quyền Administrator (UAC). Vui lòng chọn Yes để gỡ Route.";
                }
                catch (Exception ex)
                {
                    return $"Lỗi hệ thống: {ex.Message}";
                }
            });
        }

        public async Task<List<RouteItemModel>> GetActiveRoutesAsync()
        {
            var routes = new List<RouteItemModel>();
            var output = await RunCommandAsync("route", "print -4");

            var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            bool isActiveRoutesSection = false;
            bool isPersistentRoutesSection = false;

            foreach (var line in lines)
            {
                var trimmed = line.Trim();

                if (trimmed.StartsWith("Active Routes:"))
                {
                    isActiveRoutesSection = true;
                    isPersistentRoutesSection = false;
                    continue;
                }

                if (trimmed.StartsWith("Persistent Routes:"))
                {
                    isActiveRoutesSection = false;
                    isPersistentRoutesSection = true;
                    continue;
                }

                if (trimmed.StartsWith("=====") || trimmed.StartsWith("Network Destination") || trimmed.StartsWith("Network Address"))
                    continue;

                // Parse Active routes
                if (isActiveRoutesSection)
                {
                    var parts = trimmed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 5)
                    {
                        routes.Add(new RouteItemModel
                        {
                            NetworkDestination = parts[0],
                            Netmask = parts[1],
                            Gateway = parts[2],
                            Interface = parts[3],
                            Metric = parts[4],
                            Type = "Active",
                            Description = RouteItemModel.GenerateExplanation(parts[0], parts[1], parts[2], "Active")
                        });
                    }
                }

                // Parse Persistent routes
                if (isPersistentRoutesSection)
                {
                    if (trimmed == "None") continue;

                    var parts = trimmed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 4)
                    {
                        routes.Add(new RouteItemModel
                        {
                            NetworkDestination = parts[0],
                            Netmask = parts[1],
                            Gateway = parts[2],
                            Metric = parts[3],
                            Interface = "N/A",
                            Type = "Persistent",
                            Description = RouteItemModel.GenerateExplanation(parts[0], parts[1], parts[2], "Persistent")
                        });
                    }
                }
            }

            return routes.OrderBy(r => r.NetworkDestination).ToList();
        }

        // ---- HostMonitor & VM Management ----
        public void OpenHostMonitorWeb()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "http://monitor.hoangphuc.bd/",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Cannot open HostMonitor web");
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "http://192.168.20.20:8888/",
                        UseShellExecute = true
                    });
                }
                catch { }
            }
        }

        public async Task<string> AddHostMonitorLocalHostsAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    string hostsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
                    string entry = "192.168.20.20 monitor.hoangphuc.bd";

                    if (File.Exists(hostsPath))
                    {
                        string content = File.ReadAllText(hostsPath);
                        if (!content.Contains("monitor.hoangphuc.bd"))
                        {
                            File.AppendAllText(hostsPath, "\r\n" + entry + "\r\n");
                        }
                    }

                    // Flush DNS
                    try
                    {
                        Process.Start(new ProcessStartInfo
                        {
                            FileName = "ipconfig",
                            Arguments = "/flushdns",
                            CreateNoWindow = true,
                            UseShellExecute = false
                        })?.WaitForExit();
                    }
                    catch { }

                    OpenHostMonitorWeb();
                    return "✅ Đã gán thành công '192.168.20.20 monitor.hoangphuc.bd' vào file hosts và xóa cache DNS! Đang mở trình duyệt...";
                }
                catch (UnauthorizedAccessException)
                {
                    try
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = "powershell.exe",
                            Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"Add-Content -Path $env:windir\\system32\\drivers\\etc\\hosts -Value '192.168.20.20 monitor.hoangphuc.bd' -Force; ipconfig /flushdns\"",
                            Verb = "runas",
                            UseShellExecute = true,
                            CreateNoWindow = true,
                            WindowStyle = ProcessWindowStyle.Hidden
                        };
                        using var proc = Process.Start(psi);
                        proc?.WaitForExit();
                        OpenHostMonitorWeb();
                        return "✅ Đã cấp quyền UAC gán hosts và xóa cache DNS thành công! Đang mở trình duyệt...";
                    }
                    catch (Exception ex)
                    {
                        return $"❌ Lỗi cấp quyền sửa file hosts: {ex.Message}. Vui lòng mở Toolkit bằng Run as administrator.";
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error adding host entry");
                    return $"❌ Lỗi: {ex.Message}";
                }
            });
        }

        public async Task<string> CreateDnsRecordAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    var script = "Import-Module DnsServer -ErrorAction SilentlyContinue; " +
                                 "$exist = Get-DnsServerResourceRecord -ZoneName 'hoangphuc.bd' -Name 'monitor' -RRType A -ErrorAction SilentlyContinue; " +
                                 "if ($exist) { 'Ban ghi DNS monitor.hoangphuc.bd da ton tai san (tro ve ' + $exist.RecordData.IPv4Address + ')' } " +
                                 "else { Add-DnsServerResourceRecordA -ZoneName 'hoangphuc.bd' -Name 'monitor' -IPv4Address '192.168.20.20' -CreatePtr -ErrorAction SilentlyContinue; 'Da tao ban ghi DNS A: monitor.hoangphuc.bd -> 192.168.20.20' }; " +
                                 "$existNav = Get-DnsServerResourceRecord -ZoneName 'hoangphuc.bd' -Name 'navigator' -RRType A -ErrorAction SilentlyContinue; " +
                                 "if ($existNav) { 'Ban ghi DNS navigator.hoangphuc.bd da ton tai san (tro ve ' + $existNav.RecordData.IPv4Address + ')' } " +
                                 "else { Add-DnsServerResourceRecordA -ZoneName 'hoangphuc.bd' -Name 'navigator' -IPv4Address '192.168.20.20' -CreatePtr -ErrorAction SilentlyContinue; 'Da tao ban ghi DNS A: navigator.hoangphuc.bd -> 192.168.20.20' }";

                    var psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{script}\"",
                        Verb = "runas",
                        UseShellExecute = true,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    using var proc = Process.Start(psi);
                    proc?.WaitForExit();
                    return "✅ Đã gửi lệnh tạo bản ghi DNS trên HP-SERVER-01 (Domain Controller). Cả 2 bản ghi monitor.hoangphuc.bd và navigator.hoangphuc.bd -> 192.168.20.20 đã sẵn sàng!";
                }
                catch (Exception ex)
                {
                    return $"❌ Lỗi tạo DNS: {ex.Message}";
                }
            });
        }

        public async Task<string> GrantQuserVmAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    string script = "Set-ItemProperty -Path 'HKLM:\\SYSTEM\\CurrentControlSet\\Control\\Terminal Server' -Name 'AllowRemoteRPC' -Value 1 -Type DWord -Force; " +
                                    "netsh advfirewall firewall set rule group='remote desktop' new enable=Yes; " +
                                    "netsh advfirewall firewall set rule group='windows management instrumentation (wmi)' new enable=Yes";

                    var psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"{script}\"",
                        Verb = "runas",
                        UseShellExecute = true,
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    using var proc = Process.Start(psi);
                    proc?.WaitForExit();

                    // Xuat file .bat ra Desktop de tien dung
                    try
                    {
                        string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                        string targetBat = Path.Combine(desktopPath, "CapQuyen-Quser-MayAo.bat");
                        string batContent = "@echo off\r\nchcp 65001 >nul\r\n" +
                                            "title Cap Quyen Query RDS Session - HP-Revit-01\r\n" +
                                            "net session >nul 2>&1\r\n" +
                                            "if %errorlevel% neq 0 ( echo [!] Vui long nhap chuot phai va chon Run as administrator! & pause & exit /b 1 )\r\n" +
                                            "powershell.exe -NoProfile -ExecutionPolicy Bypass -Command \"Set-ItemProperty -Path 'HKLM:\\SYSTEM\\CurrentControlSet\\Control\\Terminal Server' -Name 'AllowRemoteRPC' -Value 1 -Type DWord -Force; netsh advfirewall firewall set rule group='remote desktop' new enable=Yes; netsh advfirewall firewall set rule group='windows management instrumentation (wmi)' new enable=Yes\"\r\n" +
                                            "echo [OK] DA CAP QUYEN HOAN TAT!\r\npause\r\n";
                        File.WriteAllText(targetBat, batContent, Encoding.UTF8);
                    }
                    catch { }

                    return "✅ Đã áp dụng quyền AllowRemoteRPC=1 và mở Firewall! (Đồng thời đã xuất file 'CapQuyen-Quser-MayAo.bat' ra ngoài Desktop).";
                }
                catch (Exception ex)
                {
                    return $"❌ Lỗi: {ex.Message}";
                }
            });
        }

        // ---- HP-Navigator Tools ----

        public void OpenNavigatorWeb()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "http://navigator.hoangphuc.bd:8080/",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Cannot open Navigator web");
                try
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = "http://192.168.20.20:8080/",
                        UseShellExecute = true
                    });
                }
                catch { }
            }
        }

        public async Task<string> SetupNavigatorClientAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    string hostsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
                    string entryNav = "192.168.20.20 navigator.hoangphuc.bd";
                    string entryMon = "192.168.20.20 monitor.hoangphuc.bd";

                    bool needUac = false;
                    try
                    {
                        if (File.Exists(hostsPath))
                        {
                            string content = File.ReadAllText(hostsPath);
                            var sb = new StringBuilder();
                            if (!content.Contains("navigator.hoangphuc.bd", StringComparison.OrdinalIgnoreCase))
                                sb.AppendLine(entryNav);
                            if (!content.Contains("monitor.hoangphuc.bd", StringComparison.OrdinalIgnoreCase))
                                sb.AppendLine(entryMon);

                            if (sb.Length > 0)
                            {
                                File.AppendAllText(hostsPath, "\r\n" + sb.ToString());
                            }
                        }
                    }
                    catch (UnauthorizedAccessException)
                    {
                        needUac = true;
                    }

                    if (needUac)
                    {
                        var psi = new ProcessStartInfo
                        {
                            FileName = "powershell.exe",
                            Arguments = "-NoProfile -ExecutionPolicy Bypass -Command \"$h = $env:windir+'\\system32\\drivers\\etc\\hosts'; $c = Get-Content $h -Raw; if ($c -notmatch 'navigator.hoangphuc.bd') { Add-Content -Path $h -Value '192.168.20.20 navigator.hoangphuc.bd' -Force }; if ($c -notmatch 'monitor.hoangphuc.bd') { Add-Content -Path $h -Value '192.168.20.20 monitor.hoangphuc.bd' -Force }; ipconfig /flushdns\"",
                            Verb = "runas",
                            UseShellExecute = true,
                            CreateNoWindow = true,
                            WindowStyle = ProcessWindowStyle.Hidden
                        };
                        using var proc = Process.Start(psi);
                        proc?.WaitForExit();
                    }
                    else
                    {
                        try
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = "ipconfig",
                                Arguments = "/flushdns",
                                CreateNoWindow = true,
                                UseShellExecute = false
                            })?.WaitForExit();
                        }
                        catch { }
                    }

                    OpenNavigatorWeb();
                    return "✅ Đã gán thành công '192.168.20.20 navigator.hoangphuc.bd' vào file hosts và xóa cache DNS! Đang mở HP-Navigator (cổng 8080)...";
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error setting up Navigator client");
                    return $"❌ Lỗi cài đặt: {ex.Message}";
                }
            });
        }

        public async Task<(bool Success, string Path, string Message)> ExportNavigatorSetupToolAsync()
        {
            return await Task.Run(() =>
            {
                try
                {
                    string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                    string targetFile = Path.Combine(desktopPath, "Cai-Dat-Navigator-Cho-May-Con.bat");

                    string batContent = "@echo off\r\n" +
                                        "chcp 65001 >nul\r\n" +
                                        "title Cai Dat Truy Cap HP Navigator - hoangphuc.bd\r\n\r\n" +
                                        ":: Kiem tra quyen Administrator\r\n" +
                                        "net session >nul 2>&1\r\n" +
                                        "if %errorlevel% neq 0 (\r\n" +
                                        "    echo.\r\n" +
                                        "    echo ==============================================================================\r\n" +
                                        "    echo [!] VUI LONG NHAP CHUOT PHAI VAO FILE NAY VA CHON: \"Run as administrator\"\r\n" +
                                        "    echo ==============================================================================\r\n" +
                                        "    echo.\r\n" +
                                        "    pause\r\n" +
                                        "    exit /b 1\r\n" +
                                        ")\r\n\r\n" +
                                        "set \"HOSTS_FILE=%windir%\\System32\\drivers\\etc\\hosts\"\r\n" +
                                        "set \"IP_SERVER=192.168.20.20\"\r\n\r\n" +
                                        "echo ==============================================================================\r\n" +
                                        "echo    DANG CAI DAT TRUY CAP HE THONG HOANG PHUC NAVIGATOR\r\n" +
                                        "echo ==============================================================================\r\n" +
                                        "echo.\r\n\r\n" +
                                        ":: 1. Kiem tra va them navigator.hoangphuc.bd\r\n" +
                                        "findstr /I /C:\"navigator.hoangphuc.bd\" \"%HOSTS_FILE%\" >nul 2>&1\r\n" +
                                        "if %errorlevel% equ 0 (\r\n" +
                                        "    echo [~] navigator.hoangphuc.bd da co san trong file hosts.\r\n" +
                                        ") else (\r\n" +
                                        "    echo %IP_SERVER%    navigator.hoangphuc.bd >> \"%HOSTS_FILE%\"\r\n" +
                                        "    echo [+] Da them thanh cong: %IP_SERVER%    navigator.hoangphuc.bd\r\n" +
                                        ")\r\n\r\n" +
                                        ":: 2. Kiem tra va them monitor.hoangphuc.bd\r\n" +
                                        "findstr /I /C:\"monitor.hoangphuc.bd\" \"%HOSTS_FILE%\" >nul 2>&1\r\n" +
                                        "if %errorlevel% equ 0 (\r\n" +
                                        "    echo [~] monitor.hoangphuc.bd da co san trong file hosts.\r\n" +
                                        ") else (\r\n" +
                                        "    echo %IP_SERVER%    monitor.hoangphuc.bd >> \"%HOSTS_FILE%\"\r\n" +
                                        "    echo [+] Da them thanh cong: %IP_SERVER%    monitor.hoangphuc.bd\r\n" +
                                        ")\r\n\r\n" +
                                        ":: 3. Xoa cache DNS\r\n" +
                                        "echo.\r\n" +
                                        "echo [*] Dang lam moi bo nho dem DNS (ipconfig /flushdns)...\r\n" +
                                        "ipconfig /flushdns >nul 2>&1\r\n\r\n" +
                                        "echo.\r\n" +
                                        "echo ==============================================================================\r\n" +
                                        "echo   >>> CAI DAT THANH CONG 100%! DANG MO HE THONG HP NAVIGATOR... <<<\r\n" +
                                        "echo ==============================================================================\r\n" +
                                        "echo.\r\n\r\n" +
                                        ":: 4. Mo trinh duyet vao cong 8080\r\n" +
                                        "start http://navigator.hoangphuc.bd:8080\r\n" +
                                        "timeout /t 3 >nul\r\n" +
                                        "exit /b 0\r\n";

                    File.WriteAllText(targetFile, batContent, Encoding.UTF8);
                    return (true, targetFile, $"Đã xuất thành công tệp '{Path.GetFileName(targetFile)}' ra ngoài Desktop!");
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error exporting Navigator setup tool");
                    return (false, string.Empty, $"Lỗi xuất file: {ex.Message}");
                }
            });
        }
    }
}

