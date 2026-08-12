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

        public async Task CleanTracesAsync()
        {
            await Task.Run(() =>
            {
                // 1. Dọn dẹp PowerShell History
                try
                {
                    var historyFile = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\PowerShell\PSReadLine\ConsoleHost_history.txt");
                    if (File.Exists(historyFile))
                    {
                        File.WriteAllText(historyFile, string.Empty);
                    }
                }
                catch { }

                // 2. Xóa khóa Registry NoGenTicket (cần quyền Admin)
                try
                {
                    using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Microsoft\Windows NT\CurrentVersion\Software Protection Platform", writable: true);
                    if (key != null && key.GetValue("NoGenTicket") != null)
                    {
                        key.DeleteValue("NoGenTicket");
                    }
                }
                catch { }
            });
        }
    }
}
