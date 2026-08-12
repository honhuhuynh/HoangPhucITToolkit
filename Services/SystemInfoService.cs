using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Serilog;
using System.Management;

namespace HoangPhucITToolkit.Services
{
    public class SystemInfoService : ISystemInfoService
    {
        public async Task<SystemInfoModel> GetSystemInfoAsync()
        {
            return await Task.Run(() =>
            {
                var model = new SystemInfoModel();
                try
                {
                    // --- Hardware ---
                    // ComputerSystem
                    using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_ComputerSystem"))
                    {
                        foreach (ManagementObject obj in searcher.Get())
                        {
                            model.HostName = obj["Name"]?.ToString() ?? "N/A";
                            model.MachineModel = obj["Model"]?.ToString() ?? "N/A";
                            model.Manufacturer = obj["Manufacturer"]?.ToString() ?? "N/A";
                            model.RamTotal = FormatBytes(Convert.ToUInt64(obj["TotalPhysicalMemory"] ?? 0UL));
                            var domain = obj["Domain"]?.ToString() ?? "";
                            var partOfDomain = Convert.ToBoolean(obj["PartOfDomain"] ?? false);
                            model.DomainOrWorkgroup = partOfDomain ? $"Domain: {domain}" : $"Workgroup: {domain}";
                        }
                    }

                    // CPU
                    using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_Processor"))
                    {
                        foreach (ManagementObject obj in searcher.Get())
                        {
                            model.CpuName = obj["Name"]?.ToString()?.Trim() ?? "N/A";
                            var cores = obj["NumberOfCores"]?.ToString() ?? "?";
                            var threads = obj["NumberOfLogicalProcessors"]?.ToString() ?? "?";
                            model.CpuCores = $"{cores} nhân / {threads} luồng";
                            break;
                        }
                    }

                    // RAM Used
                    using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_OperatingSystem"))
                    {
                        foreach (ManagementObject obj in searcher.Get())
                        {
                            var totalRam = Convert.ToUInt64(obj["TotalVisibleMemorySize"] ?? 0UL) * 1024;
                            var freeRam = Convert.ToUInt64(obj["FreePhysicalMemory"] ?? 0UL) * 1024;
                            var usedRam = totalRam - freeRam;
                            model.RamUsed = $"{FormatBytes(usedRam)} / {FormatBytes(totalRam)}";

                            model.OsVersion = obj["Caption"]?.ToString() ?? "N/A";
                            model.BuildNumber = obj["BuildNumber"]?.ToString() ?? "N/A";

                            // Parse install date
                            var installDateStr = obj["InstallDate"]?.ToString();
                            if (!string.IsNullOrEmpty(installDateStr) && installDateStr.Length >= 8)
                            {
                                model.InstallDate = $"{installDateStr.Substring(6, 2)}/{installDateStr.Substring(4, 2)}/{installDateStr.Substring(0, 4)}";
                            }

                            // Uptime
                            var lastBoot = obj["LastBootUpTime"]?.ToString();
                            if (!string.IsNullOrEmpty(lastBoot))
                            {
                                var bootTime = ManagementDateTimeConverter.ToDateTime(lastBoot);
                                var uptime = DateTime.Now - bootTime;
                                model.Uptime = $"{(int)uptime.TotalDays} ngày {uptime.Hours} giờ {uptime.Minutes} phút";
                            }
                            break;
                        }
                    }

                    // Edition from Registry
                    using var regKey = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
                    model.Edition = regKey?.GetValue("EditionID")?.ToString() ?? "N/A";

                    // GPU
                    using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_VideoController"))
                    {
                        var gpuNames = new List<string>();
                        foreach (ManagementObject obj in searcher.Get())
                        {
                            var name = obj["Name"]?.ToString();
                            if (!string.IsNullOrWhiteSpace(name)) gpuNames.Add(name);
                        }
                        model.GpuName = string.Join(", ", gpuNames);
                    }

                    // Logical Disks (DriveType=3 is Local Disk, DriveType=2 is Removable/USB)
                    using (var searcher = new ManagementObjectSearcher("SELECT * FROM Win32_LogicalDisk WHERE DriveType=3 OR DriveType=2"))
                    {
                        foreach (ManagementObject obj in searcher.Get())
                        {
                            var total = Convert.ToUInt64(obj["Size"] ?? 0UL);
                            var free = Convert.ToUInt64(obj["FreeSpace"] ?? 0UL);
                            var type = Convert.ToInt32(obj["DriveType"] ?? 3);
                            
                            model.Disks.Add(new DiskInfo
                            {
                                Letter = obj["DeviceID"]?.ToString() ?? "?",
                                TotalSize = FormatBytes(total),
                                FreeSpace = FormatBytes(free),
                                DriveType = type == 2 ? "USB (Removable)" : "Phân vùng (Local)"
                            });
                        }
                    }

                    // Physical Disks (Health, SSD/HDD, SATA/NVMe)
                    try
                    {
                        using (var searcher = new ManagementObjectSearcher(@"Root\Microsoft\Windows\Storage", "SELECT * FROM MSFT_PhysicalDisk"))
                        {
                            foreach (ManagementObject obj in searcher.Get())
                            {
                                var pDisk = new PhysicalDiskInfo
                                {
                                    Index = obj["DeviceId"]?.ToString() ?? "?",
                                    Model = obj["Model"]?.ToString()?.Trim() ?? "Unknown"
                                };

                                // MediaType: 3=HDD, 4=SSD, 5=SCM
                                var mediaType = Convert.ToInt32(obj["MediaType"] ?? 0);
                                pDisk.MediaType = mediaType switch
                                {
                                    3 => "HDD",
                                    4 => "SSD",
                                    5 => "SCM",
                                    _ => "Unknown"
                                };

                                // BusType: 7=USB, 11=SATA, 17=NVMe
                                var busType = Convert.ToInt32(obj["BusType"] ?? 0);
                                pDisk.BusType = busType switch
                                {
                                    7 => "USB",
                                    11 => "SATA",
                                    17 => "NVMe",
                                    _ => $"Other ({busType})"
                                };

                                // HealthStatus: 0=Healthy, 1=Warning, 2=Unhealthy
                                var healthStatus = Convert.ToInt32(obj["HealthStatus"] ?? 0);
                                pDisk.HealthStatus = healthStatus switch
                                {
                                    0 => "Tốt (Healthy)",
                                    1 => "Cảnh báo (Warning)",
                                    2 => "Lỗi (Unhealthy)",
                                    _ => "Unknown"
                                };

                                model.PhysicalDisks.Add(pDisk);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Log.Warning(ex, "Could not fetch physical disks info.");
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error fetching system info");
                    model.HostName = $"Lỗi: {ex.Message}";
                }
                return model;
            });
        }

        private static string FormatBytes(ulong bytes)
        {
            if (bytes >= 1_073_741_824) return $"{bytes / 1_073_741_824.0:F1} GB";
            if (bytes >= 1_048_576) return $"{bytes / 1_048_576.0:F1} MB";
            if (bytes >= 1024) return $"{bytes / 1024.0:F1} KB";
            return $"{bytes} B";
        }
    }
}
