using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.IO;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows;
using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;

namespace HoangPhucITToolkit.Services
{
    public class DriverService : IDriverService
    {
        public Task<List<ErrorDevice>> GetErrorDevicesAsync()
        {
            return Task.Run(() =>
            {
                var list = new List<ErrorDevice>();
                try
                {
                    using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0"))
                    {
                        foreach (ManagementObject obj in searcher.Get())
                        {
                            var device = new ErrorDevice
                            {
                                Name = obj["Name"]?.ToString() ?? "Unknown Device",
                                Description = obj["Description"]?.ToString() ?? "",
                                ErrorCode = Convert.ToUInt32(obj["ConfigManagerErrorCode"] ?? 0),
                                DeviceId = obj["PNPDeviceID"]?.ToString() ?? ""
                            };

                            var hwidObj = obj["HardwareID"] as string[];
                            if (hwidObj != null && hwidObj.Length > 0)
                            {
                                device.HardwareId = hwidObj[0];
                            }
                            
                            device.ErrorStatus = GetErrorStatusMessage(device.ErrorCode);
                            list.Add(device);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"GetErrorDevicesAsync Error: {ex.Message}");
                }
                return list;
            });
        }

        private string GetErrorStatusMessage(uint errorCode)
        {
            return errorCode switch
            {
                1 => "Device is not configured correctly.",
                10 => "Thiết bị không thể khởi động (Code 10).",
                28 => "Chưa cài đặt Driver (Code 28).",
                43 => "Windows đã dừng thiết bị này vì có lỗi (Code 43).",
                _ => $"Mã lỗi: {errorCode}"
            };
        }

        public Task<List<OemDriver>> GetInstalledOemDriversAsync()
        {
            return Task.Run(() =>
            {
                var list = new List<OemDriver>();
                try
                {
                    Process p = new Process();
                    p.StartInfo.FileName = "pnputil.exe";
                    p.StartInfo.Arguments = "/enum-drivers";
                    p.StartInfo.UseShellExecute = false;
                    p.StartInfo.RedirectStandardOutput = true;
                    p.StartInfo.CreateNoWindow = true;
                    p.Start();

                    string output = p.StandardOutput.ReadToEnd();
                    p.WaitForExit();

                    string[] blocks = output.Split(new string[] { "Published Name:" }, StringSplitOptions.RemoveEmptyEntries);
                    
                    foreach (var block in blocks)
                    {
                        if (!block.Contains("Original Name:")) continue;
                        
                        var driver = new OemDriver();
                        
                        var pubMatch = Regex.Match("Published Name:" + block, @"Published Name:\s+(oem\d+\.inf)");
                        if (pubMatch.Success) driver.PublishedName = pubMatch.Groups[1].Value.Trim();

                        var orgMatch = Regex.Match(block, @"Original Name:\s+(.+)");
                        if (orgMatch.Success) driver.OriginalName = orgMatch.Groups[1].Value.Trim();

                        var provMatch = Regex.Match(block, @"Provider Name:\s+(.+)");
                        if (provMatch.Success) driver.Provider = provMatch.Groups[1].Value.Trim();

                        var classMatch = Regex.Match(block, @"Class Name:\s+(.+)");
                        if (classMatch.Success) driver.Class = classMatch.Groups[1].Value.Trim();

                        var verMatch = Regex.Match(block, @"Driver Version:\s+(.+)");
                        if (verMatch.Success) driver.Version = verMatch.Groups[1].Value.Trim();

                        var signMatch = Regex.Match(block, @"Signer Name:\s+(.+)");
                        if (signMatch.Success) driver.Signer = signMatch.Groups[1].Value.Trim();

                        if (!string.IsNullOrEmpty(driver.PublishedName))
                        {
                            list.Add(driver);
                        }
                    }
                    
                    // Detect Duplicates
                    var groups = new Dictionary<string, List<OemDriver>>();
                    foreach (var d in list)
                    {
                        var key = d.OriginalName + "_" + d.Provider;
                        if (!groups.ContainsKey(key)) groups[key] = new List<OemDriver>();
                        groups[key].Add(d);
                    }
                    
                    foreach (var group in groups.Values)
                    {
                        if (group.Count > 1)
                        {
                            // Sort by parsed Version when possible
                            group.Sort((a, b) =>
                            {
                                if (Version.TryParse(a.Version, out var va) && Version.TryParse(b.Version, out var vb))
                                    return va.CompareTo(vb);
                                return string.Compare(a.Version, b.Version, StringComparison.Ordinal);
                            });
                            
                            // Keep the last one (highest version), mark others for removal
                            for (int i = 0; i < group.Count - 1; i++)
                            {
                                group[i].IsRecommendedToRemove = true;
                                group[i].RecommendationReason = "Phiên bản cũ (Trùng lặp)";
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"GetInstalledOemDriversAsync Error: {ex.Message}");
                }
                return list;
            });
        }

        public Task<string> GetOemNameAsync()
        {
            return Task.Run(() =>
            {
                try
                {
                    using (var searcher = new ManagementObjectSearcher("SELECT Manufacturer FROM Win32_ComputerSystem"))
                    {
                        foreach (ManagementObject obj in searcher.Get())
                        {
                            string manufacturer = obj["Manufacturer"]?.ToString() ?? "";
                            if (manufacturer.Contains("Dell", StringComparison.OrdinalIgnoreCase)) return "Dell";
                            if (manufacturer.Contains("HP", StringComparison.OrdinalIgnoreCase) || manufacturer.Contains("Hewlett-Packard", StringComparison.OrdinalIgnoreCase)) return "HP";
                            if (manufacturer.Contains("Lenovo", StringComparison.OrdinalIgnoreCase)) return "Lenovo";
                            if (manufacturer.Contains("ASUS", StringComparison.OrdinalIgnoreCase) || manufacturer.Contains("ASUSTeK", StringComparison.OrdinalIgnoreCase)) return "Asus";
                            if (manufacturer.Contains("Acer", StringComparison.OrdinalIgnoreCase)) return "Acer";
                            if (manufacturer.Contains("MSI", StringComparison.OrdinalIgnoreCase) || manufacturer.Contains("Micro-Star", StringComparison.OrdinalIgnoreCase)) return "MSI";
                            return manufacturer;
                        }
                    }
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"GetOemNameAsync Error: {ex.Message}");
                }
                return "Unknown";
            });
        }

        public void OpenOemSupportTool(string oemName)
        {
            string url = oemName switch
            {
                "Dell" => "https://www.dell.com/support/home/vi-vn?app=drivers",
                "HP" => "https://support.hp.com/vn-en/drivers",
                "Lenovo" => "https://pcsupport.lenovo.com/vn/en/systemupdate",
                "Asus" => "https://www.asus.com/support/Download-Center/",
                "Acer" => "https://www.acer.com/us-en/support/drivers-and-manuals",
                "MSI" => "https://www.msi.com/support/download",
                _ => "https://www.google.com/search?q=download+driver+" + Uri.EscapeDataString(oemName)
            };

            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }

        public void RemoveDriver(string publishedName)
        {
            if (string.IsNullOrEmpty(publishedName)) return;

            try
            {
                Process p = new Process();
                p.StartInfo.FileName = "cmd.exe";
                p.StartInfo.Arguments = $"/c pnputil.exe /delete-driver {publishedName} /uninstall /force";
                p.StartInfo.UseShellExecute = true;
                p.StartInfo.Verb = "runas";
                p.Start();
                p.WaitForExit();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi gỡ Driver: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void RemoveDevice(string deviceId)
        {
            if (string.IsNullOrEmpty(deviceId)) return;

            try
            {
                Process p = new Process();
                p.StartInfo.FileName = "cmd.exe";
                p.StartInfo.Arguments = $"/c pnputil.exe /remove-device \"{deviceId}\"";
                p.StartInfo.UseShellExecute = true;
                p.StartInfo.Verb = "runas";
                p.Start();
                p.WaitForExit();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi gỡ Thiết bị: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void BackupDrivers(string destinationPath)
        {
            if (string.IsNullOrEmpty(destinationPath)) return;

            try
            {
                Process p = new Process();
                p.StartInfo.FileName = "cmd.exe";
                p.StartInfo.Arguments = $"/c dism /online /export-driver /destination:\"{destinationPath}\"";
                p.StartInfo.UseShellExecute = true;
                p.StartInfo.Verb = "runas";
                p.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi sao lưu Driver: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public void RestoreDrivers(string sourcePath)
        {
            if (string.IsNullOrEmpty(sourcePath)) return;

            try
            {
                Process p = new Process();
                p.StartInfo.FileName = "cmd.exe";
                p.StartInfo.Arguments = $"/c pnputil.exe /add-driver \"{sourcePath}\\*.inf\" /subdirs /install";
                p.StartInfo.UseShellExecute = true;
                p.StartInfo.Verb = "runas";
                p.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi phục hồi Driver: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public async Task InstallDriverBoosterAsync()
        {
            await RunWingetInstallAsync("IObit.DriverBooster");
        }

        public async Task InstallDriverEasyAsync()
        {
            await RunWingetInstallAsync("Easeware.DriverEasy");
        }

        private Task RunWingetInstallAsync(string packageId)
        {
            return Task.Run(() =>
            {
                try
                {
                    Process p = new Process();
                    p.StartInfo.FileName = "powershell.exe";
                    p.StartInfo.Arguments = $"-NoProfile -ExecutionPolicy Bypass -Command \"winget install --id {packageId} -e --accept-package-agreements --accept-source-agreements\"";
                    p.StartInfo.UseShellExecute = true;
                    p.Start();
                    p.WaitForExit();
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi khi tải công cụ cài Driver: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            });
        }

        public void OpenWindowsUpdate()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "ms-settings:windowsupdate-action",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Lỗi khi mở Windows Update: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        public Task<CrashDiagnosisReport> GetCrashAndResetHistoryAsync(int days = 30)
        {
            return Task.Run(() =>
            {
                var report = new CrashDiagnosisReport();
                var raw = new List<(DateTime Time, CrashHistoryEntry Entry)>();
                int kp41 = 0, bsod = 0, gpuReset = 0, whea = 0, diskErr = 0, planned = 0;

                try
                {
                    long ms = (long)days * 24 * 60 * 60 * 1000;
                    string xpath =
                        $"*[System[TimeCreated[timediff(@SystemTime) <= {ms}] and (" +
                        $"(Provider[@Name='Microsoft-Windows-Kernel-Power'] and EventID=41) or " +
                        $"(Provider[@Name='EventLog'] and EventID=6008) or " +
                        $"(Provider[@Name='Microsoft-Windows-WER-SystemErrorReporting'] and EventID=1001) or " +
                        $"(Provider[@Name='BugCheck'] and EventID=1001) or " +
                        $"(Provider[@Name='Display'] and EventID=4101) or " +
                        $"(Provider[@Name='Microsoft-Windows-WHEA-Logger'] and (EventID=17 or EventID=18 or EventID=19 or EventID=20)) or " +
                        $"((Provider[@Name='disk'] or Provider[@Name='ntfs'] or Provider[@Name='storahci'] or Provider[@Name='stornvme']) and (EventID=7 or EventID=11 or EventID=51 or EventID=55 or EventID=153)) or " +
                        $"(Provider[@Name='User32'] and EventID=1074)" +
                        $")]]";

                    var query = new EventLogQuery("System", PathType.LogName, xpath);
                    using var reader = new EventLogReader(query);
                    EventRecord ev;
                    while ((ev = reader.ReadEvent()) != null && raw.Count < 300)
                    {
                        using (ev)
                        {
                            DateTime t = ev.TimeCreated?.ToLocalTime() ?? DateTime.MinValue;
                            string src = ev.ProviderName ?? "";
                            int id = ev.Id;
                            string msg = string.Empty;
                            try { msg = ev.FormatDescription() ?? string.Empty; } catch { }
                            msg = Regex.Replace(msg, @"\s+", " ").Trim();
                            if (msg.Length > 260) msg = msg.Substring(0, 260) + "...";

                            string cat = "Khác";
                            string sev = "Info";
                            if (src == "Microsoft-Windows-Kernel-Power" && id == 41)
                            {
                                cat = "Sập nguồn / Reset đột ngột";
                                sev = "Critical";
                                kp41++;
                            }
                            else if (src == "EventLog" && id == 6008)
                            {
                                cat = "Tắt máy bất thường";
                                sev = "Critical";
                            }
                            else if (id == 1001)
                            {
                                cat = "Màn hình xanh (BSOD)";
                                sev = "Critical";
                                bsod++;
                            }
                            else if (src == "Display" && id == 4101)
                            {
                                cat = "Treo / Reset Driver GPU";
                                sev = "Warning";
                                gpuReset++;
                            }
                            else if (src == "Microsoft-Windows-WHEA-Logger")
                            {
                                cat = "Lỗi Phần cứng (WHEA)";
                                sev = "Critical";
                                whea++;
                            }
                            else if (src is "disk" or "ntfs" or "storahci" or "stornvme")
                            {
                                cat = "Lỗi Ổ đĩa / SSD";
                                sev = "Warning";
                                diskErr++;
                            }
                            else if (src == "User32" && id == 1074)
                            {
                                cat = "Restart chủ động (App/Update)";
                                sev = "Info";
                                planned++;
                            }

                            raw.Add((t, new CrashHistoryEntry
                            {
                                TimeText = t == DateTime.MinValue ? "-" : t.ToString("dd/MM/yyyy HH:mm:ss"),
                                Category = cat,
                                EventId = id,
                                Source = src,
                                Summary = string.IsNullOrEmpty(msg) ? "(Không có mô tả chi tiết)" : msg,
                                Severity = sev
                            }));
                        }
                    }
                }
                catch (Exception ex)
                {
                    raw.Add((DateTime.Now, new CrashHistoryEntry
                    {
                        TimeText = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
                        Category = "Lỗi đọc Event Log",
                        EventId = 0,
                        Source = "System",
                        Summary = ex.Message,
                        Severity = "Warning"
                    }));
                }

                // Kiểm tra Minidump (*.dmp)
                int dumpCount = 0;
                try
                {
                    string dumpDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Minidump");
                    if (Directory.Exists(dumpDir))
                    {
                        var cutoff = DateTime.Now.AddDays(-days);
                        foreach (var f in new DirectoryInfo(dumpDir).GetFiles("*.dmp").Where(x => x.LastWriteTime >= cutoff))
                        {
                            dumpCount++;
                            raw.Add((f.LastWriteTime, new CrashHistoryEntry
                            {
                                TimeText = f.LastWriteTime.ToString("dd/MM/yyyy HH:mm:ss"),
                                Category = "File Minidump BSOD",
                                EventId = 0,
                                Source = f.Name,
                                Summary = $"Dung lượng {(f.Length / 1024.0):N0} KB tại {f.FullName}",
                                Severity = "Critical"
                            }));
                        }
                    }
                }
                catch { }

                // Kiểm tra Driver chưa ký số (Unsigned)
                int unsignedCount = 0;
                try
                {
                    using var searcher = new ManagementObjectSearcher("SELECT DeviceName, DriverProviderName, DriverVersion FROM Win32_PnPSignedDriver WHERE IsSigned = False");
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        string dev = obj["DeviceName"]?.ToString() ?? "";
                        if (string.IsNullOrWhiteSpace(dev)) continue;
                        unsignedCount++;
                        if (unsignedCount <= 15)
                        {
                            raw.Add((DateTime.MinValue, new CrashHistoryEntry
                            {
                                TimeText = "Hiện tại",
                                Category = "Driver chưa ký số",
                                EventId = 0,
                                Source = obj["DriverProviderName"]?.ToString() ?? "Unknown",
                                Summary = $"{dev} (v{obj["DriverVersion"]})",
                                Severity = "Warning"
                            }));
                        }
                    }
                }
                catch { }

                report.Entries = raw.OrderByDescending(x => x.Time).Select(x => x.Entry).ToList();

                // Phân tích tương quan nguyên nhân & đề xuất hướng xử lý cụ thể
                var kpTimes = raw.Where(x => x.Entry.Source == "Microsoft-Windows-Kernel-Power" && x.Entry.EventId == 41).Select(x => x.Time).ToList();
                int hardPowerOffNoContext = 0;
                int resetAfterGpuOrWhea = 0;
                var stopCodes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var suspectDrivers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

                foreach (var kt in kpTimes)
                {
                    bool hasNearbyCause = raw.Any(x =>
                        x.Entry.EventId != 41 && x.Entry.EventId != 6008 && x.Entry.EventId != 1074 &&
                        x.Time != DateTime.MinValue && Math.Abs((kt - x.Time).TotalMinutes) <= 10);
                    if (hasNearbyCause) resetAfterGpuOrWhea++;
                    else hardPowerOffNoContext++;
                }

                foreach (var item in raw.Select(x => x.Entry))
                {
                    if (item.EventId == 1001 || item.EventId == 4101)
                    {
                        var sc = Regex.Match(item.Summary, @"0x[0-9a-fA-F]{4,8}");
                        if (sc.Success) stopCodes.Add(sc.Value.ToUpperInvariant());

                        var drv = Regex.Matches(item.Summary, @"\b([a-zA-Z0-9_]{3,}\.sys|nvlddmkm|amdkmdag|igdkmd\w*|igfx\w*|dxgkrnl|rtwlane\w*|iaStor\w*)\b", RegexOptions.IgnoreCase);
                        foreach (Match m in drv) suspectDrivers.Add(m.Value);
                    }
                }

                // Kiểm tra nhiệt độ CPU (nếu cảm biến ACPI hỗ trợ) & AutoReboot
                string tempNote = string.Empty;
                try
                {
                    using var ts = new ManagementObjectSearcher(@"root\WMI", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature");
                    var temps = new List<double>();
                    foreach (ManagementObject obj in ts.Get())
                    {
                        double c = (Convert.ToDouble(obj["CurrentTemperature"]) / 10.0) - 273.15;
                        if (c > 0 && c < 130) temps.Add(c);
                    }
                    if (temps.Count > 0)
                    {
                        double maxT = temps.Max();
                        tempNote = maxT >= 85 ? $"Nhiệt độ cảm biến hiện tại CAO ({maxT:0.#}°C)!" : $"Nhiệt độ hiện tại: {maxT:0.#}°C.";
                    }
                }
                catch { }

                bool autoRebootOn = false;
                try
                {
                    using var cc = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\CrashControl");
                    if (cc != null && Convert.ToInt32(cc.GetValue("AutoReboot", 1)) == 1) autoRebootOn = true;
                }
                catch { }

                var causes = new List<string>();
                var actions = new List<string>();

                if (hardPowerOffNoContext > 0)
                {
                    causes.Add($"• [Sập nguồn cứng — {hardPowerOffNoContext} lần] Kernel-Power 41 xảy ra KHÔNG có BSOD/lỗi driver đi kèm trong 10 phút trước đó.");
                    actions.Add("1) Kiểm tra quá nhiệt CPU/GPU & vệ sinh keo tản nhiệt, quạt tản nhiệt (đặc biệt khi chạy Revit/Render).");
                    actions.Add("2) Kiểm tra nguồn PSU, dây nguồn, ổ cắm/UPS (dấu hiệu sụt áp khi tải nặng).");
                }
                if (bsod > 0 || dumpCount > 0 || resetAfterGpuOrWhea > 0)
                {
                    string scText = stopCodes.Count > 0 ? $" | Stop Code: {string.Join(", ", stopCodes)}" : "";
                    string drvText = suspectDrivers.Count > 0 ? $" | Nghi vấn file/driver: {string.Join(", ", suspectDrivers)}" : "";
                    causes.Add($"• [Lỗi hệ thống / Xung đột Driver — BSOD={bsod}, Dump={dumpCount}]{scText}{drvText}");
                    actions.Add("3) Cập nhật hoặc gỡ sạch cài lại Driver nghi vấn (ưu tiên VGA/Chipset/Mạng) và dọn driver OEM trùng lặp ở tab bên cạnh.");
                    if (stopCodes.Any(s => s.EndsWith("1A") || s.EndsWith("50") || s.EndsWith("3B") || s.EndsWith("1E")))
                        actions.Add("4) Stop Code nhóm bộ nhớ/kernel: chạy kiểm tra RAM (Windows Memory Diagnostic / MemTest) và `sfc /scannow`.");
                }
                if (gpuReset > 0 || stopCodes.Any(s => s.EndsWith("116") || s.EndsWith("117")))
                {
                    causes.Add($"• [Treo/Reset Card màn hình — {gpuReset} lần Display 4101] Driver GPU bị treo và Windows phải khởi động lại GPU.");
                    actions.Add("5) Gỡ sạch Driver VGA bằng DDU hoặc cài bản Studio/WHQL ổn định từ hãng; kiểm tra nhiệt độ GPU & nguồn phụ VGA.");
                }
                if (whea > 0 || diskErr > 0)
                {
                    causes.Add($"• [Cảnh báo Phần cứng — WHEA={whea}, Disk/NTFS={diskErr}] Có lỗi phần cứng ở CPU/PCIe/RAM hoặc ổ SSD.");
                    actions.Add("6) Kiểm tra sức khỏe SSD (CrystalDiskInfo), cắm lại RAM/VGA, cập nhật BIOS/Firmware.");
                }
                if (unsignedCount > 0)
                    causes.Add($"• [Driver chưa ký số: {unsignedCount}] Có thể gây mất ổn định hoặc xung đột hệ thống.");

                if (causes.Count == 0)
                {
                    causes.Add($"• Không phát hiện sự cố sập nguồn, BSOD hay lỗi phần cứng trong {days} ngày qua (có {planned} lần restart chủ động).");
                    actions.Add("• Hệ thống ổn định. Nếu máy vẫn tự tắt ngang mà không ghi log 41, kiểm tra trực tiếp nút nguồn, nguồn PSU hoặc điện lưới.");
                }
                if (!string.IsNullOrEmpty(tempNote)) causes.Add($"• {tempNote}");
                if (autoRebootOn && kp41 > 0)
                    actions.Add("• Gợi ý: Máy đang bật AutoReboot khi BSOD (nên tắt tạm trong System Properties → Startup and Recovery nếu cần chụp mã lỗi màn hình xanh).");

                report.DiagnosisSummary = string.Join("\n", causes);
                report.RecommendedActions = string.Join("\n", actions);
                return report;
            });
        }
    }
}
