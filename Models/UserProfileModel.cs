using Prism.Mvvm;

namespace HoangPhucITToolkit.Models
{
    public class UserProfileModel : BindableBase
    {
        private string _profileSize = "Đang tính...";

        public string Sid { get; set; } = string.Empty;
        public string AccountName { get; set; } = string.Empty;
        public string LocalPath { get; set; } = string.Empty;
        public string ProfileSize
        {
            get => _profileSize;
            set => SetProperty(ref _profileSize, value);
        }
        public string LastUsed { get; set; } = string.Empty;
        public bool IsLoaded { get; set; }
        public bool IsSpecial { get; set; }
        public bool IsDeletable { get; set; }
        public string ProtectionReason { get; set; } = string.Empty;
        public string ProfileStatus => IsDeletable ? "Có thể xóa" : ProtectionReason;
    }
}
