using Prism.Mvvm;

namespace HoangPhucITToolkit.Models
{
    public class JunkItemModel : BindableBase
    {
        public string Key { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;

        private bool _isChecked = true;
        public bool IsChecked
        {
            get => _isChecked;
            set => SetProperty(ref _isChecked, value);
        }

        private long _sizeBytes;
        public long SizeBytes
        {
            get => _sizeBytes;
            set
            {
                if (SetProperty(ref _sizeBytes, value))
                {
                    RaisePropertyChanged(nameof(SizeFormatted));
                }
            }
        }

        public string SizeFormatted
        {
            get
            {
                if (SizeBytes <= 0) return "0 MB";
                double mb = SizeBytes / (1024.0 * 1024.0);
                if (mb >= 1024.0) return $"{mb / 1024.0:F2} GB";
                return $"{mb:F1} MB";
            }
        }
    }
}
