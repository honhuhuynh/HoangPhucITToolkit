using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Text;
using System.Threading.Tasks;

namespace HoangPhucITToolkit.Services
{
    public class CrackAnalyzerService : ICrackAnalyzerService
    {
        public async Task<List<CrackCheckResultModel>> AnalyzeSystemAsync()
        {
            var results = new List<CrackCheckResultModel>();

            results.Add(await CheckKmsServerAsync());
            results.Add(await CheckMasHwidAsync());
            results.Add(await CheckKms38Async());
            results.Add(CheckLicenseLogic());
            results.Add(CheckSuspiciousFolders());
            results.Add(CheckSuspiciousTasks());
            results.Add(CheckRegistryNoGenTicket());
            results.Add(CheckHostsFile());

            return results;
        }

        private async Task<CrackCheckResultModel> CheckKmsServerAsync()
        {
            var result = new CrackCheckResultModel { Id = 1, Name = "KMS Crack", IsClean = true, Details = "Không phát hiện dấu vết cấu hình máy chủ KMS lậu." };
            try
            {
                await Task.Run(() =>
                {
                    using var searcher = new ManagementObjectSearcher("SELECT KeyManagementServiceMachine FROM SoftwareLicensingProduct WHERE ApplicationID = '55c92734-d682-4d71-983e-d6ec3f16059f' AND PartialProductKey IS NOT NULL");
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        var kmsMachine = obj["KeyManagementServiceMachine"]?.ToString();
                        if (!string.IsNullOrEmpty(kmsMachine))
                        {
                            var suspiciousDomains = new[] { "msguides", "loli.best", "03k.org", "kms8.ms", "kms.cangshui.net" };
                            if (suspiciousDomains.Any(d => kmsMachine.Contains(d, StringComparison.OrdinalIgnoreCase)))
                            {
                                result.IsClean = false;
                                result.Details = $"Phát hiện trỏ đến máy chủ KMS đáng ngờ: {kmsMachine}";
                                break;
                            }
                        }
                    }
                });
            }
            catch (Exception ex)
            {
                result.Details = $"Lỗi khi kiểm tra WMI: {ex.Message}";
            }
            return result;
        }

        private async Task<CrackCheckResultModel> CheckMasHwidAsync()
        {
            var result = new CrackCheckResultModel { Id = 2, Name = "MAS / HWID", IsClean = true, Details = "Lịch sử dòng lệnh sạch. Không phát hiện hành vi bẻ khóa." };
            try
            {
                var historyFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\PowerShell\PSReadLine\ConsoleHost_history.txt");
                if (File.Exists(historyFile))
                {
                    var content = await File.ReadAllTextAsync(historyFile);
                    if (content.Contains("massgrave.dev", StringComparison.OrdinalIgnoreCase) || content.Contains("MAS", StringComparison.OrdinalIgnoreCase))
                    {
                        result.IsClean = false;
                        result.Details = "Phát hiện dấu vết chạy script MAS trong lịch sử PowerShell.";
                    }
                }
            }
            catch
            {
                // Ignore access issues
            }
            return result;
        }

        private async Task<CrackCheckResultModel> CheckKms38Async()
        {
            var result = new CrackCheckResultModel { Id = 3, Name = "KMS38 Hook", IsClean = true, Details = "Cấu trúc logic thời hạn đồng nhất, hợp lệ." };
            try
            {
                var slmgrPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "slmgr.vbs");
                var psi = new ProcessStartInfo
                {
                    FileName = "cscript.exe",
                    Arguments = $@"//Nologo ""{slmgrPath}"" /xpr",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = new Process { StartInfo = psi };
                var outputBuilder = new StringBuilder();
                process.OutputDataReceived += (_, e) => { if (e.Data != null) outputBuilder.AppendLine(e.Data); };
                process.Start();
                process.BeginOutputReadLine();
                await process.WaitForExitAsync();

                var output = outputBuilder.ToString();
                if (output.Contains("2038", StringComparison.OrdinalIgnoreCase))
                {
                    result.IsClean = false;
                    result.Details = "Phát hiện thời hạn bản quyền bất thường (Năm 2038) - Dấu hiệu KMS38.";
                }
            }
            catch
            {
                
            }
            return result;
        }

        private CrackCheckResultModel CheckLicenseLogic()
        {
            var result = new CrackCheckResultModel { Id = 4, Name = "Logic Bản Quyền", IsClean = true, Details = "Đối chiếu kênh cấp phép và BIOS hợp lệ." };
            try
            {
                using var regKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
                var productId = regKey?.GetValue("ProductId")?.ToString() ?? "";
                
                // Volume licensing outside domain is suspicious
                var isInDomain = Environment.UserDomainName != Environment.MachineName;
                if (!isInDomain && productId.Contains("VOLUME", StringComparison.OrdinalIgnoreCase))
                {
                    // Not definitive, so just a warning note, but we'll flag it for review
                    result.IsClean = false;
                    result.Details = "Cảnh báo: Dùng bản Volume trên máy cá nhân không thuộc Domain.";
                }
            }
            catch { }
            return result;
        }

        private CrackCheckResultModel CheckSuspiciousFolders()
        {
            var result = new CrackCheckResultModel { Id = 5, Name = "Thư mục Tool lậu", IsClean = true, Details = "Không phát hiện thư mục mãnh khóe KMS Online." };
            
            var pathsToCheck = new[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "KMSpico"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "KMSpico"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "KMSAuto"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "SECOH-QAD.dll"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "SppExtComObjHook.dll")
            };

            var foundPaths = pathsToCheck.Where(p => File.Exists(p) || Directory.Exists(p)).ToList();
            if (foundPaths.Any())
            {
                result.IsClean = false;
                result.Details = $"Phát hiện file/thư mục lậu: {Path.GetFileName(foundPaths.First())}";
            }
            return result;
        }

        private CrackCheckResultModel CheckSuspiciousTasks()
        {
            var result = new CrackCheckResultModel { Id = 6, Name = "Tác vụ ẩn (Task)", IsClean = true, Details = "Không phát hiện tác vụ gia hạn lậu trong Task Scheduler." };
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "schtasks",
                    Arguments = "/query /fo csv",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var process = Process.Start(psi);
                if (process != null)
                {
                    var output = process.StandardOutput.ReadToEnd();
                    var keywords = new[] { "AutoKMS", "KMSAuto", "KMSPico", "SppExtComObj", "OSPP" };
                    var foundKeyword = keywords.FirstOrDefault(k => output.Contains(k, StringComparison.OrdinalIgnoreCase));
                    if (foundKeyword != null)
                    {
                        result.IsClean = false;
                        result.Details = $"Phát hiện tác vụ gia hạn tự động: {foundKeyword}";
                    }
                }
            }
            catch { }
            return result;
        }

        private CrackCheckResultModel CheckRegistryNoGenTicket()
        {
            var result = new CrackCheckResultModel { Id = 7, Name = "Can thiệp Registry", IsClean = true, Details = "Không phát hiện khóa chặn hệ thống (NoGenTicket)." };
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows NT\CurrentVersion\Software Protection Platform");
                if (key != null)
                {
                    var val = key.GetValue("NoGenTicket");
                    if (val != null && val.ToString() == "1")
                    {
                        result.IsClean = false;
                        result.Details = "PHÁT HIỆN khóa 'NoGenTicket' chặn hệ thống gửi dữ liệu bản quyền.";
                    }
                }
            }
            catch { }
            return result;
        }

        private CrackCheckResultModel CheckHostsFile()
        {
            var result = new CrackCheckResultModel { Id = 8, Name = "Hosts File", IsClean = true, Details = "Không phát hiện chặn máy chủ bản quyền Microsoft." };
            try
            {
                var hostsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
                if (File.Exists(hostsPath))
                {
                    var content = File.ReadAllText(hostsPath);
                    if (content.Contains("activation.sls.microsoft.com", StringComparison.OrdinalIgnoreCase) ||
                        content.Contains("kms.core.windows.net", StringComparison.OrdinalIgnoreCase))
                    {
                        result.IsClean = false;
                        result.Details = "Phát hiện file Hosts đã bị sửa để chặn kết nối đến máy chủ Microsoft.";
                    }
                }
            }
            catch { }
            return result;
        }

        public async Task CleanTracesAsync()
        {
            await Task.Run(() =>
            {
                // TƯƠNG ỨNG MỤC 2: Dọn dẹp PowerShell History (MAS/HWID) và Xóa Ticket bản quyền lậu
                try
                {
                    var historyFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\PowerShell\PSReadLine\ConsoleHost_history.txt");
                    if (File.Exists(historyFile)) File.WriteAllText(historyFile, string.Empty);
                    
                    // Xóa các file ticket của ClipSVC (thường dùng trong MAS HWID hoặc KMS38)
                    var ticketPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Microsoft\Windows\ClipSVC\GenuineTicket");
                    if (Directory.Exists(ticketPath))
                    {
                        foreach (var file in Directory.GetFiles(ticketPath)) File.Delete(file);
                    }
                }
                catch { }

                // TƯƠNG ỨNG MỤC 7: Xóa khóa Registry NoGenTicket
                try
                {
                    using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows NT\CurrentVersion\Software Protection Platform", writable: true);
                    if (key != null && key.GetValue("NoGenTicket") != null) key.DeleteValue("NoGenTicket");
                }
                catch { }

                // TƯƠNG ỨNG MỤC 1 & 4: Xóa Key lậu, Xóa KMS Server, Xóa Key trong Registry (slmgr /upk, /cpky, /ckms)
                try
                {
                    var slmgrPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "slmgr.vbs");
                    var commands = new[] { "/upk", "/cpky", "/ckms" }; // upk: gỡ key, cpky: xóa key khỏi registry, ckms: xóa KMS server
                    foreach (var cmd in commands)
                    {
                        using var process = Process.Start(new ProcessStartInfo { FileName = "cscript.exe", Arguments = $@"//Nologo ""{slmgrPath}"" {cmd}", UseShellExecute = false, CreateNoWindow = true });
                        process?.WaitForExit();
                    }
                }
                catch { }

                // TƯƠNG ỨNG MỤC 6: Xóa các Task ảo (Scheduled Tasks)
                try
                {
                    var tasksToDelete = new[] { "AutoKMS", "KMSAuto", "KMSPico", "SppExtComObj", "OSPP" };
                    foreach (var task in tasksToDelete)
                    {
                        using var process = Process.Start(new ProcessStartInfo { FileName = "schtasks", Arguments = $"/delete /tn \"{task}\" /f", UseShellExecute = false, CreateNoWindow = true });
                        process?.WaitForExit();
                    }
                }
                catch { }

                // TƯƠNG ỨNG MỤC 5: Xóa các thư mục và file crack
                try
                {
                    var pathsToDelete = new[]
                    {
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "KMSpico"),
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "KMSpico"),
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "KMSAuto"),
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "SECOH-QAD.dll"),
                        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "SppExtComObjHook.dll")
                    };
                    foreach (var path in pathsToDelete)
                    {
                        if (Directory.Exists(path)) Directory.Delete(path, true);
                        else if (File.Exists(path)) File.Delete(path);
                    }
                }
                catch { }

                // TƯƠNG ỨNG MỤC 8: Khôi phục file Hosts
                try
                {
                    var hostsPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"drivers\etc\hosts");
                    if (File.Exists(hostsPath))
                    {
                        var lines = File.ReadAllLines(hostsPath);
                        var cleanLines = lines.Where(l => !l.Contains("activation.sls.microsoft.com", StringComparison.OrdinalIgnoreCase) && 
                                                          !l.Contains("kms.core.windows.net", StringComparison.OrdinalIgnoreCase)).ToList();
                        if (lines.Length != cleanLines.Count) File.WriteAllLines(hostsPath, cleanLines);
                    }
                }
                catch { }

                // TƯƠNG ỨNG MỤC 3: Rearm lại trạng thái bản quyền (Reset lại Windows Activation state)
                try
                {
                    var slmgrPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "slmgr.vbs");
                    using var process = Process.Start(new ProcessStartInfo { FileName = "cscript.exe", Arguments = $@"//Nologo ""{slmgrPath}"" /rearm", UseShellExecute = false, CreateNoWindow = true });
                    process?.WaitForExit();
                }
                catch { }
            });
        }
    }
}
