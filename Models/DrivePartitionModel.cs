namespace HoangPhucITToolkit.Models
{
    /// <summary>
    /// Thông tin một partition trên ổ đĩa (dùng cho quản lý Drive Letter).
    /// </summary>
    public class DrivePartitionModel
    {
        public int DiskNumber { get; set; }
        public int PartitionNumber { get; set; }
        public string DriveLetter { get; set; } = string.Empty;
        public string SizeDisplay { get; set; } = string.Empty;
        public string PartitionType { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public bool HasDriveLetter => !string.IsNullOrEmpty(DriveLetter);

        /// <summary>Hiển thị tóm tắt cho DataGrid/UI.</summary>
        public string DisplayInfo => HasDriveLetter
            ? $"{DriveLetter}: — Disk {DiskNumber}, Partition {PartitionNumber} — {SizeDisplay} — {PartitionType}"
            : $"(chưa gán) — Disk {DiskNumber}, Partition {PartitionNumber} — {SizeDisplay} — {PartitionType}";
    }
}
