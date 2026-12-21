using Prism.Mvvm;

namespace HoangPhucITToolkit.Models
{
    public class FolderUsageModel : BindableBase
    {
        private bool _isSelected;
        public bool IsSelected 
        { 
            get => _isSelected; 
            set => SetProperty(ref _isSelected, value); 
        }

        public string FolderName { get; set; } = string.Empty;
        public string Path { get; set; } = string.Empty;
        public double SizeMB { get; set; }
        public string FileType { get; set; } = string.Empty;
        public long SizeBytes { get; set; }

        public string SizeDisplay => SizeMB >= 1024.0 ? $"{(SizeMB / 1024.0):F2} GB" : $"{SizeMB:F1} MB";
    }
}
