using System;
using System.Collections.Generic;
using System.Diagnostics;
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
                            // Sort by Version string
                            group.Sort((a, b) => string.Compare(a.Version, b.Version, StringComparison.Ordinal));
                            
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
    }
}
