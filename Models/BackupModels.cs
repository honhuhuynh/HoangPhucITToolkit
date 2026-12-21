using Prism.Mvvm;
using System;
using System.Collections.Generic;

namespace HoangPhucITToolkit.Models
{
    public class BackupItemOption : BindableBase
    {
        private bool _isSelected = true;
        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }

        private string _sizeDisplay = "Đang tính...";
        public string SizeDisplay
        {
            get => _sizeDisplay;
            set => SetProperty(ref _sizeDisplay, value);
        }

        private long _estimatedBytes;
        public long EstimatedBytes
        {
            get => _estimatedBytes;
            set => SetProperty(ref _estimatedBytes, value);
        }

        public string Key { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string SourcePath { get; set; } = string.Empty;
        public string RelativeBackupPath { get; set; } = string.Empty;
        public bool IsFolder { get; set; } = true;
        public bool IsVirtualMetadata { get; set; } = false;
        public bool Exists { get; set; }
        public string[] ExcludeDirs { get; set; } = Array.Empty<string>();
        public string ConflictProcessName { get; set; } = string.Empty;
    }

    public class BackupManifestItem
    {
        public string Key { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string RelativePath { get; set; } = string.Empty;
        public bool IsFolder { get; set; } = true;
        public bool IsVirtualMetadata { get; set; } = false;
        public long EstimatedBytes { get; set; }
        public string Status { get; set; } = string.Empty;
        public string Note { get; set; } = string.Empty;
    }

    public class BackupManifest
    {
        public string MachineName { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public string WindowsVersion { get; set; } = string.Empty;
        public List<BackupManifestItem> Items { get; set; } = new();
        public List<string> MappedDrives { get; set; } = new();
        public List<string> InstalledApps { get; set; } = new();
    }
}
