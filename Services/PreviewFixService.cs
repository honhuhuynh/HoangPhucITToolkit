using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using HoangPhucITToolkit.Services.Interfaces;
using Microsoft.Win32;

namespace HoangPhucITToolkit.Services
{
    public class PreviewFixService : IPreviewFixService
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DeleteFile(string lpFileName);

        public Task<(int unblockedCount, int totalFiles, string message)> UnblockDirectoryAsync(string directoryPath, bool recursive = true)
        {
            return Task.Run(() =>
            {
                if (!Directory.Exists(directoryPath))
                {
                    return (0, 0, $"Thư mục không tồn tại: {directoryPath}");
                }

                int unblockedCount = 0;
                int totalFiles = 0;

                try
                {
                    var searchOption = recursive ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly;
                    var files = SafeEnumerateFiles(directoryPath, "*.*", searchOption);

                    foreach (var file in files)
                    {
                        totalFiles++;
                        try
                        {
                            string normPath = file.StartsWith(@"\\?\") ? file : $@"\\?\{file}";
                            string adsPath = $"{normPath}:Zone.Identifier";
                            if (DeleteFile(adsPath))
                            {
                                unblockedCount++;
                            }
                        }
                        catch
                        {
                            // Bỏ qua file bị lock hoặc lỗi phân quyền
                        }
                    }

                    string msg = unblockedCount > 0
                        ? $"Đã mở khóa thành công {unblockedCount}/{totalFiles} tệp tin trong thư mục!"
                        : $"Đã kiểm tra {totalFiles} tệp tin: Không có tệp nào bị khóa.";

                    return (unblockedCount, totalFiles, msg);
                }
                catch (Exception ex)
                {
                    return (unblockedCount, totalFiles, $"Lỗi khi quét thư mục: {ex.Message}");
                }
            });
        }

        public async Task<(int unblockedCount, int totalFiles, string message)> QuickUnblockDownloadsAndDesktopAsync()
        {
            int totalUnblocked = 0;
            int totalScanned = 0;

            string downloadsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

            var paths = new List<string> { downloadsPath, desktopPath };

            foreach (var p in paths)
            {
                if (Directory.Exists(p))
                {
                    var res = await UnblockDirectoryAsync(p, recursive: true);
                    totalUnblocked += res.unblockedCount;
                    totalScanned += res.totalFiles;
                }
            }

            string finalMsg = totalUnblocked > 0
                ? $"Hoàn tất mở khóa nhanh! Đã gỡ cờ chặn của {totalUnblocked} tệp trong Downloads & Desktop (Tổng quét: {totalScanned} tệp)."
                : $"Kiểm tra hoàn tất ({totalScanned} tệp): Thư mục Downloads & Desktop không có tệp nào bị khóa.";

            return (totalUnblocked, totalScanned, finalMsg);
        }

        public Task<(bool success, string message)> InstallContextMenuAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    string title = "Mở khóa xem trước (Unblock Preview)";
                    string icon = "imageres.dll,-5308";

                    string cmdFolder = "powershell.exe -NoProfile -ExecutionPolicy Bypass -Command \"Get-ChildItem -LiteralPath '%V' -Recurse -File -ErrorAction SilentlyContinue | Unblock-File; Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.MessageBox]::Show('Đã mở khóa toàn bộ tệp trong thư mục!', 'Hoàng Phúc IT', 'OK', 'Information')\"";
                    string cmdFile = "powershell.exe -NoProfile -ExecutionPolicy Bypass -Command \"Unblock-File -LiteralPath '%1'; Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.MessageBox]::Show('Đã mở khóa tệp tin này!', 'Hoàng Phúc IT', 'OK', 'Information')\"";

                    // 1. Directory
                    RegisterShellKey(@"Software\Classes\Directory\shell\UnblockPreview", title, icon, cmdFolder);

                    // 2. Directory Background (chuột phải vùng trống thư mục)
                    RegisterShellKey(@"Software\Classes\Directory\Background\shell\UnblockPreview", title, icon, cmdFolder);

                    // 3. Drive (chuột phải ổ đĩa D, C...)
                    RegisterShellKey(@"Software\Classes\Drive\shell\UnblockPreview", title, icon, cmdFolder);

                    // 4. File (* - chuột phải trực tiếp vào tệp tin)
                    RegisterShellKey(@"Software\Classes\*\shell\UnblockPreview", title, icon, cmdFile);

                    // 5. Cấu hình Attachment Policy tắt gắn cờ trong tương lai
                    using (var policyKey = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Policies\Attachments"))
                    {
                        if (policyKey != null)
                        {
                            policyKey.SetValue("SaveZoneInformation", 1, RegistryValueKind.DWord);
                        }
                    }

                    return (true, "Đã cài đặt thành công Menu chuột phải 'Mở khóa xem trước (Unblock Preview)' cho toàn hệ thống!");
                }
                catch (Exception ex)
                {
                    return (false, $"Lỗi cài đặt Menu chuột phải: {ex.Message}");
                }
            });
        }

        public Task<(bool success, string message)> UninstallContextMenuAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    UnregisterShellKey(@"Software\Classes\Directory\shell", "UnblockPreview");
                    UnregisterShellKey(@"Software\Classes\Directory\Background\shell", "UnblockPreview");
                    UnregisterShellKey(@"Software\Classes\Drive\shell", "UnblockPreview");
                    UnregisterShellKey(@"Software\Classes\*\shell", "UnblockPreview");

                    // Xóa policy nếu có
                    using (var policyKey = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Policies\Attachments", true))
                    {
                        if (policyKey != null)
                        {
                            policyKey.DeleteValue("SaveZoneInformation", false);
                        }
                    }

                    return (true, "Đã gỡ bỏ sạch sẽ Menu chuột phải 'Mở khóa xem trước' khỏi hệ thống.");
                }
                catch (Exception ex)
                {
                    return (false, $"Lỗi gỡ bỏ Menu chuột phải: {ex.Message}");
                }
            });
        }

        public Task<(bool success, string filePath, string message)> ExportUserFixToolAsync(string? targetDirectory = null)
        {
            return Task.Run(() =>
            {
                try
                {
                    string dir = string.IsNullOrWhiteSpace(targetDirectory)
                        ? Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
                        : targetDirectory;

                    if (!Directory.Exists(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }

                    string outBatPath = Path.Combine(dir, "HoangPhuc_Fix_Preview_1Click.bat");

                    string psCode = @"
Add-Type -TypeDefinition @""
using System;
using System.Runtime.InteropServices;
public class NativeFixer {
    [DllImport(""kernel32.dll"", CharSet = CharSet.Unicode, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static extern bool DeleteFile(string lpFileName);
    public static bool Unblock(string path) {
        string lp = path.StartsWith(@""\\?\"") ? path : @""\\?\"" + path;
        return DeleteFile(lp + "":Zone.Identifier"");
    }
}
""@

$dirs = @(""$env:USERPROFILE\Downloads"", ""$env:USERPROFILE\Desktop"")
$unblocked = 0
foreach ($d in $dirs) {
    if (Test-Path -LiteralPath $d) {
        Get-ChildItem -LiteralPath $d -Recurse -File -ErrorAction SilentlyContinue | ForEach-Object {
            if ([NativeFixer]::Unblock($_.FullName)) {
                $unblocked++
            }
        }
    }
}

Add-Type -AssemblyName System.Windows.Forms
if ($unblocked -gt 0) {
    [System.Windows.Forms.MessageBox]::Show(""Đã mở khóa thành công "" + $unblocked + "" tệp tin bị chặn xem trước trong Downloads và Desktop! Bạn đã có thể xem trước tài liệu bình thường."", ""Hoàng Phúc IT"", ""OK"", ""Information"");
} else {
    [System.Windows.Forms.MessageBox]::Show(""Tất cả tệp tin trong Downloads và Desktop đã ở trạng thái an toàn, không có tệp nào bị khóa xem trước!"", ""Hoàng Phúc IT"", ""OK"", ""Information"");
}
";
                    string base64Payload = Convert.ToBase64String(Encoding.Unicode.GetBytes(psCode));

                    var sb = new StringBuilder();
                    sb.AppendLine("@echo off");
                    sb.AppendLine("chcp 65001 >nul");
                    sb.AppendLine("title Hoang Phuc IT - Tu Dong Sua Loi Xem Truoc File (Preview Pane)");
                    sb.AppendLine("color 0A");
                    sb.AppendLine("echo ====================================================================");
                    sb.AppendLine("echo    HOANG PHUC IT - CONG CU TU DONG SUA LOI XEM TRUOC (PREVIEW PANE)");
                    sb.AppendLine("echo ====================================================================");
                    sb.AppendLine("echo.");
                    sb.AppendLine("echo [+] Dang quet va mo khoa toan bo tai lieu trong Downloads va Desktop...");
                    sb.AppendLine($"powershell.exe -NoProfile -ExecutionPolicy Bypass -EncodedCommand {base64Payload}");
                    sb.AppendLine();
                    sb.AppendLine("echo [+] Dang cai dat Menu chuot phai Mo khoa xem truoc...");
                    sb.AppendLine("reg add \"HKCU\\Software\\Classes\\Directory\\shell\\UnblockPreview\" /ve /d \"Mo khoa xem truoc (Unblock Preview)\" /f >nul 2>&1");
                    sb.AppendLine("reg add \"HKCU\\Software\\Classes\\Directory\\shell\\UnblockPreview\" /v \"Icon\" /d \"imageres.dll,-5308\" /f >nul 2>&1");
                    sb.AppendLine("reg add \"HKCU\\Software\\Classes\\Directory\\shell\\UnblockPreview\\command\" /ve /d \"powershell.exe -NoProfile -ExecutionPolicy Bypass -Command \\\"Get-ChildItem -LiteralPath '%%V' -Recurse -File -ErrorAction SilentlyContinue | ForEach-Object { try { Unblock-File -LiteralPath $_.FullName -ErrorAction SilentlyContinue } catch {} }; Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.MessageBox]::Show('Da mo khoa toan bo tep trong thu muc!', 'Hoang Phuc IT', 'OK', 'Information')\\\"\" /f >nul 2>&1");
                    sb.AppendLine();
                    sb.AppendLine("reg add \"HKCU\\Software\\Classes\\*\\shell\\UnblockPreview\" /ve /d \"Mo khoa xem truoc (Unblock Preview)\" /f >nul 2>&1");
                    sb.AppendLine("reg add \"HKCU\\Software\\Classes\\*\\shell\\UnblockPreview\" /v \"Icon\" /d \"imageres.dll,-5308\" /f >nul 2>&1");
                    sb.AppendLine("reg add \"HKCU\\Software\\Classes\\*\\shell\\UnblockPreview\\command\" /ve /d \"powershell.exe -NoProfile -ExecutionPolicy Bypass -Command \\\"Unblock-File -LiteralPath '%%1' -ErrorAction SilentlyContinue; Add-Type -AssemblyName System.Windows.Forms; [System.Windows.Forms.MessageBox]::Show('Da mo khoa tep tin!', 'Hoang Phuc IT', 'OK', 'Information')\\\"\" /f >nul 2>&1");
                    sb.AppendLine();
                    sb.AppendLine("reg add \"HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Policies\\Attachments\" /v \"SaveZoneInformation\" /t REG_DWORD /d 1 /f >nul 2>&1");
                    sb.AppendLine();
                    sb.AppendLine("echo.");
                    sb.AppendLine("echo ====================================================================");
                    sb.AppendLine("echo    DA HOAN TAT 100%! BAN DA CO THE XEM TRUOC TEP TIN.");
                    sb.AppendLine("echo ====================================================================");

                    // Lưu file với định dạng UTF8 không BOM để cmd chạy trơn tru
                    File.WriteAllText(outBatPath, sb.ToString(), new UTF8Encoding(false));

                    return (true, outBatPath, $"Đã xuất thành công file Fix 1-Click ra Desktop:\n{outBatPath}\n\nAnh có thể gửi trực tiếp file này cho nhân viên qua Zalo/Teams!");
                }
                catch (Exception ex)
                {
                    return (false, string.Empty, $"Lỗi xuất file: {ex.Message}");
                }
            });
        }

        private static void RegisterShellKey(string keyPath, string title, string icon, string command)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(keyPath))
            {
                if (key != null)
                {
                    key.SetValue("", title);
                    key.SetValue("Icon", icon);

                    using (var cmdKey = key.CreateSubKey("command"))
                    {
                        cmdKey?.SetValue("", command);
                    }
                }
            }
        }

        private static void UnregisterShellKey(string parentPath, string subKeyName)
        {
            using (var parentKey = Registry.CurrentUser.OpenSubKey(parentPath, true))
            {
                parentKey?.DeleteSubKeyTree(subKeyName, false);
            }
        }

        private static IEnumerable<string> SafeEnumerateFiles(string rootPath, string pattern, SearchOption option)
        {
            var stack = new Stack<string>();
            stack.Push(rootPath);

            while (stack.Count > 0)
            {
                string currentDir = stack.Pop();

                string[]? files = null;
                try
                {
                    files = Directory.GetFiles(currentDir, pattern);
                }
                catch
                {
                    // Lỗi quyền truy cập thư mục cụ thể, bỏ qua
                }

                if (files != null)
                {
                    foreach (var f in files)
                    {
                        yield return f;
                    }
                }

                if (option == SearchOption.AllDirectories)
                {
                    string[]? subDirs = null;
                    try
                    {
                        subDirs = Directory.GetDirectories(currentDir);
                    }
                    catch
                    {
                        // Bỏ qua thư mục cấm truy cập
                    }

                    if (subDirs != null)
                    {
                        foreach (var d in subDirs)
                        {
                            stack.Push(d);
                        }
                    }
                }
            }
        }
    }
}
