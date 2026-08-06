using System.Collections.ObjectModel;

namespace HoangPhucITToolkit.Models
{
    public class DiskInfo
    {
        public string Letter { get; set; } = string.Empty;
        public string TotalSize { get; set; } = string.Empty;
        public string FreeSpace { get; set; } = string.Empty;
        public string DriveType { get; set; } = string.Empty;
    }

    public class PhysicalDiskInfo
    {
        public string Index { get; set; } = string.Empty;
        public string MediaType { get; set; } = string.Empty;
        public string BusType { get; set; } = string.Empty;
        public string HealthStatus { get; set; } = string.Empty;
        public string HealthColor => HealthStatus == "Tốt (Healthy)" ? "#4CAF50" : (HealthStatus == "Cảnh báo (Warning)" ? "#FF9800" : "#F44336");
        public string Model { get; set; } = string.Empty;
    }

    public class SystemInfoModel
    {
        // Hardware
        public string HostName { get; set; } = string.Empty;
        public string MachineModel { get; set; } = string.Empty;
        public string Manufacturer { get; set; } = string.Empty;
        public string CpuName { get; set; } = string.Empty;
        public string CpuCores { get; set; } = string.Empty;
        public string RamTotal { get; set; } = string.Empty;
        public string RamUsed { get; set; } = string.Empty;
        public string GpuName { get; set; } = string.Empty;
        public List<DiskInfo> Disks { get; set; } = new();
        public List<PhysicalDiskInfo> PhysicalDisks { get; set; } = new();

        // OS
        public string OsVersion { get; set; } = string.Empty;
        public string BuildNumber { get; set; } = string.Empty;
        public string Edition { get; set; } = string.Empty;
        public string InstallDate { get; set; } = string.Empty;
        public string Uptime { get; set; } = string.Empty;
        public string DomainOrWorkgroup { get; set; } = string.Empty;
    }
}
