using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Microsoft.Win32;
using Serilog;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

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

        public async Task<LicenseInfoModel> GetOfficeLicenseInfoAsync()
        {
            var model = new LicenseInfoModel();
            try
            {
                var osppPath = FindOsppVbs();
                if (string.IsNullOrEmpty(osppPath))
                {
                    model.ActivationStatus = "Không tìm thấy file ospp.vbs. Office có thể chưa được cài đặt hoặc đang dùng bản quyền dạng Retail/Click-to-Run.";
                    model.Status = LicenseStatus.Unknown;
                    return model;
                }

                model.RawDliOutput = await RunScriptAsync(osppPath, "/dstatus");
                ParseOfficeLicenseInfo(model);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error fetching Office license info");
                model.ActivationStatus = $"Lỗi: {ex.Message}";
                model.Status = LicenseStatus.Unknown;
            }
            return model;
        }

        private string FindOsppVbs()
        {
            var searchPaths = new[]
            {
                @"C:\Program Files\Microsoft Office\Office16\ospp.vbs",
                @"C:\Program Files (x86)\Microsoft Office\Office16\ospp.vbs",
                @"C:\Program Files\Microsoft Office\Office15\ospp.vbs",
                @"C:\Program Files (x86)\Microsoft Office\Office15\ospp.vbs",
            };

            foreach (var path in searchPaths)
            {
                if (System.IO.File.Exists(path))
                    return path;
            }
            return string.Empty;
        }

        private static async Task<string> RunScriptAsync(string scriptPath, string args)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "cscript.exe",
                Arguments = $@"//Nologo ""{scriptPath}"" {args}",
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

        private static void ParseOfficeLicenseInfo(LicenseInfoModel model)
        {
            var output = model.RawDliOutput;
            
            // Lấy khối thông tin đầu tiên (nếu có nhiều license)
            var lines = output.Split('\n').Select(l => l.Trim()).ToList();
            
            var nameLine = lines.FirstOrDefault(l => l.StartsWith("LICENSE NAME:", StringComparison.OrdinalIgnoreCase));
            if (nameLine != null)
                model.ProductName = nameLine.Split(':').LastOrDefault()?.Trim() ?? "Microsoft Office";
            else
                model.ProductName = "Không rõ / Không tìm thấy giấy phép";

            var descLine = lines.FirstOrDefault(l => l.StartsWith("LICENSE DESCRIPTION:", StringComparison.OrdinalIgnoreCase));
            if (descLine != null)
            {
                var desc = descLine.Split(':').LastOrDefault()?.Trim() ?? "";
                if (desc.Contains("RETAIL", StringComparison.OrdinalIgnoreCase)) model.LicenseType = "Retail";
                else if (desc.Contains("VOLUME_KMSCLIENT", StringComparison.OrdinalIgnoreCase)) model.LicenseType = "Volume KMS";
                else if (desc.Contains("VOLUME_MAK", StringComparison.OrdinalIgnoreCase)) model.LicenseType = "Volume MAK";
                else model.LicenseType = desc;
            }

            var statusLine = lines.FirstOrDefault(l => l.StartsWith("LICENSE STATUS:", StringComparison.OrdinalIgnoreCase));
            if (statusLine != null)
            {
                var statusValue = statusLine.Split(':').LastOrDefault()?.Trim() ?? "";
                model.ActivationStatus = statusValue;

                if (statusValue.Contains("LICENSED", StringComparison.OrdinalIgnoreCase) && !statusValue.Contains("UNLICENSED"))
                {
                    model.Status = LicenseStatus.Licensed;
                }
                else if (statusValue.Contains("OOB_GRACE", StringComparison.OrdinalIgnoreCase) || statusValue.Contains("NOTIFICATION", StringComparison.OrdinalIgnoreCase))
                {
                    model.Status = LicenseStatus.NeedsReview;
                    model.WarningMessage = "Office đang trong thời gian gia hạn hoặc cần kiểm tra lại.";
                }
                else if (statusValue.Contains("UNLICENSED", StringComparison.OrdinalIgnoreCase))
                {
                    model.Status = LicenseStatus.Suspicious;
                    model.WarningMessage = "Office không có bản quyền hợp lệ.";
                }
                else
                {
                    model.Status = LicenseStatus.Unknown;
                }
            }
            else
            {
                model.ActivationStatus = "Không xác định";
            }

            var keyLine = lines.FirstOrDefault(l => l.StartsWith("Last 5 characters of installed product key:", StringComparison.OrdinalIgnoreCase));
            if (keyLine != null)
            {
                model.PartialProductKey = keyLine.Split(':').LastOrDefault()?.Trim() ?? "N/A";
            }

            // Expiration (Office KMS /dstatus output typically contains REMAINING GRACE)
            var graceLine = lines.FirstOrDefault(l => l.StartsWith("REMAINING GRACE:", StringComparison.OrdinalIgnoreCase));
            if (graceLine != null)
            {
                model.ExpirationDate = graceLine.Split(':').LastOrDefault()?.Trim() ?? "N/A";
            }
        }

        public async Task<LicenseInfoModel> GetAutodeskLicenseInfoAsync()
        {
            var model = new LicenseInfoModel();
            try
            {
                var adskHelperPath = @"C:\Program Files (x86)\Common Files\Autodesk Shared\AdskLicensing\Current\helper\AdskLicensingInstHelper.exe";
                if (!System.IO.File.Exists(adskHelperPath))
                {
                    model.ActivationStatus = "Không tìm thấy dịch vụ Autodesk Licensing. Có thể máy dùng bản cũ (trước 2020) hoặc chưa cài phần mềm Autodesk nào.";
                    model.Status = LicenseStatus.Unknown;
                    return model;
                }

                // Chạy lệnh list, kết quả trả về dạng JSON
                model.RawDliOutput = await RunExecutableAsync(adskHelperPath, "list");
                ParseAutodeskLicenseInfo(model);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error fetching Autodesk license info");
                model.ActivationStatus = $"Lỗi: {ex.Message}";
                model.Status = LicenseStatus.Unknown;
            }
            return model;
        }

        private static void ParseAutodeskLicenseInfo(LicenseInfoModel model)
        {
            var output = model.RawDliOutput;
            if (string.IsNullOrWhiteSpace(output) || output.Trim() == "[]")
            {
                model.ProductName = "Không có sản phẩm";
                model.ActivationStatus = "Không xác định";
                model.Status = LicenseStatus.Unknown;
                return;
            }

            try
            {
                using var jsonDoc = JsonDocument.Parse(output);
                var rootArray = jsonDoc.RootElement;
                if (rootArray.ValueKind == JsonValueKind.Array && rootArray.GetArrayLength() > 0)
                {
                    // Lấy phần mềm đầu tiên (Ví dụ: AutoCAD)
                    var firstItem = rootArray[0];
                    
                    var defFeature = firstItem.GetProperty("def_prod_key").GetString();
                    var prodName = firstItem.GetProperty("def_prod_ver").GetString() + " (" + defFeature + ")";
                    
                    model.ProductName = prodName;
                    
                    // Lấy thông tin bản quyền
                    var licMethod = firstItem.TryGetProperty("lic_method", out var lm) ? lm.GetInt32() : -1;
                    
                    // Phương thức cấp phép: 1=NETWORK, 2=STANDALONE, 3=USER, 4=N/A
                    switch (licMethod)
                    {
                        case 1: model.LicenseType = "Network License"; break;
                        case 2: model.LicenseType = "Standalone License"; break;
                        case 3: model.LicenseType = "User/Sign-in License"; break;
                        case 4: model.LicenseType = "Không dùng License Manager"; break;
                        default: model.LicenseType = $"Mã loại: {licMethod}"; break;
                    }

                    // Tạm đặt trạng thái là Licensed nếu đã đăng ký (Để kiểm tra chi tiết cần chọc sâu hơn vào server)
                    if (licMethod == 1 || licMethod == 2 || licMethod == 3 || licMethod == 4)
                    {
                        model.Status = LicenseStatus.Licensed;
                        model.ActivationStatus = licMethod == 4 ? "Tài khoản Sinh viên/Cloud" : "Đã cấu hình bản quyền";
                        model.WarningMessage = licMethod == 4 
                            ? "Giấy phép đang được quản lý trực tiếp qua tài khoản đám mây."
                            : "Lưu ý: Nếu dùng crack qua thư viện Adlmint hoặc máy chủ ảo ảo FlexLM, cấu hình vẫn có thể báo là Network/Standalone.";
                    }
                    else
                    {
                        model.Status = LicenseStatus.Suspicious;
                        model.ActivationStatus = "Chưa cấu hình rõ ràng";
                    }

                    model.PartialProductKey = defFeature ?? "N/A";
                    model.ExpirationDate = "Kiểm tra trong ứng dụng";
                }
            }
            catch
            {
                model.ProductName = "Lỗi đọc JSON từ Autodesk";
                model.Status = LicenseStatus.Unknown;
            }
        }

        private static async Task<string> RunExecutableAsync(string exePath, string args)
        {
            var psi = new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = args,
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
    }
}
