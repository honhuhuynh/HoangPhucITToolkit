namespace HoangPhucITToolkit.Models
{
    public class AdUserInfoModel
    {
        public string SamAccountName { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string Department { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string IsLocked { get; set; } = string.Empty;
        public string PasswordExpiry { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
    }

    public class AdComputerInfoModel
    {
        public string ComputerName { get; set; } = string.Empty;
        public string OrganizationalUnit { get; set; } = string.Empty;
        public string LastLogon { get; set; } = string.Empty;
        public string OperatingSystem { get; set; } = string.Empty;
    }
}
