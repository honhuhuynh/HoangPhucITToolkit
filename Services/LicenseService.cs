using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Microsoft.Win32;
using Serilog;
using System.Diagnostics;
using System.Text;

namespace HoangPhucITToolkit.Services
{
    public class LicenseService : ILicenseService
    {
        public async Task<LicenseInfoModel> GetLicenseInfoAsync()
        {
            var model = new LicenseInfoModel();
            try
            {
                // Read registry for product name and edition
                using var regKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
                model.ProductName = regKey?.GetValue("ProductName")?.ToString() ?? "N/A";
                model.EditionId = regKey?.GetValue("EditionID")?.ToString() ?? "N/A";

                // Run slmgr.vbs /dli
                model.RawDliOutput = await RunSlmgrAsync("/dli");
                // Run slmgr.vbs /xpr
                model.RawXprOutput = await RunSlmgrAsync("/xpr");

                ParseLicenseInfo(model);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error fetching license info");
                model.ActivationStatus = $"Lỗi: {ex.Message}";
                model.Status = LicenseStatus.Unknown;
            }
            return model;
        }

        private static async Task<string> RunSlmgrAsync(string args)
        {
            var slmgrPath = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "slmgr.vbs");
            var psi = new ProcessStartInfo
            {
                FileName = "cscript.exe",
                Arguments = $@"//Nologo ""{slmgrPath}"" {args}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = new Process { StartInfo = psi };
            var outputBuilder = new StringBuilder();
            process.OutputDataReceived += (_, e) => { if (e.Data != null) outputBuilder.AppendLine(e.Data); };
            process.Start();
            process.BeginOutputReadLine();
            await process.WaitForExitAsync();
            return outputBuilder.ToString();
        }

        private static void ParseLicenseInfo(LicenseInfoModel model)
        {
            var dli = model.RawDliOutput;
            var xpr = model.RawXprOutput;

            // Parse license description
            var descriptionLine = dli.Split('\n')
                .FirstOrDefault(l => l.Contains("Description:", StringComparison.OrdinalIgnoreCase) ||
                                     l.Contains("License Description:", StringComparison.OrdinalIgnoreCase));
            if (descriptionLine != null)
            {
                var desc = descriptionLine.Trim();
                if (desc.Contains("RETAIL", StringComparison.OrdinalIgnoreCase)) model.LicenseType = "Retail";
                else if (desc.Contains("OEM", StringComparison.OrdinalIgnoreCase)) model.LicenseType = "OEM";
                else if (desc.Contains("VOLUME_MAK", StringComparison.OrdinalIgnoreCase)) model.LicenseType = "Volume MAK";
                else if (desc.Contains("VOLUME_KMSCLIENT", StringComparison.OrdinalIgnoreCase)) model.LicenseType = "Volume KMS";
                else model.LicenseType = "Không xác định";
            }

            // Parse license status
            var statusLine = dli.Split('\n')
                .FirstOrDefault(l => l.Contains("License Status:", StringComparison.OrdinalIgnoreCase));
            if (statusLine != null)
            {
                var statusValue = statusLine.Split(':').LastOrDefault()?.Trim() ?? "";
                model.ActivationStatus = statusValue;

                if (statusValue.Contains("Licensed", StringComparison.OrdinalIgnoreCase))
                {
                    model.Status = LicenseStatus.Licensed;
                }
                else if (statusValue.Contains("Notification", StringComparison.OrdinalIgnoreCase) ||
                         statusValue.Contains("Out-of-Box Grace", StringComparison.OrdinalIgnoreCase) ||
                         statusValue.Contains("Out-of-Tolerance Grace", StringComparison.OrdinalIgnoreCase))
                {
                    model.Status = LicenseStatus.NeedsReview;
                    model.WarningMessage = "Windows chưa được kích hoạt hoặc đang trong thời gian gia hạn.";
                }
                else if (statusValue.Contains("Unlicensed", StringComparison.OrdinalIgnoreCase) ||
                         statusValue.Contains("Non-Genuine", StringComparison.OrdinalIgnoreCase))
                {
                    model.Status = LicenseStatus.Suspicious;
                    model.WarningMessage = "Windows KHÔNG có bản quyền hợp lệ! Nghi ngờ vi phạm bản quyền.";
                }
                else
                {
                    model.Status = LicenseStatus.Unknown;
                    model.WarningMessage = "Không thể xác định trạng thái bản quyền. Cần kiểm tra thủ công.";
                }
            }
            else
            {
                model.ActivationStatus = "Không đọc được thông tin";
                model.Status = LicenseStatus.Unknown;
            }

            // Parse partial product key
            var keyLine = dli.Split('\n')
                .FirstOrDefault(l => l.Contains("Partial Product Key:", StringComparison.OrdinalIgnoreCase));
            if (keyLine != null)
            {
                model.PartialProductKey = keyLine.Split(':').LastOrDefault()?.Trim() ?? "N/A";
            }

            // Parse expiration from xpr output
            model.ExpirationDate = xpr.Trim();
            if (string.IsNullOrWhiteSpace(model.ExpirationDate))
                model.ExpirationDate = "Không có thông tin";
        }
    }
}
