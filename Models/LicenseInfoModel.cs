namespace HoangPhucITToolkit.Models
{
    public enum LicenseStatus
    {
        Licensed,
        NeedsReview,
        Suspicious,
        Unknown
    }

    public class LicenseInfoModel
    {
        public string ActivationStatus { get; set; } = string.Empty;
        public string LicenseType { get; set; } = string.Empty;
        public string PartialProductKey { get; set; } = string.Empty;
        public string ExpirationDate { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string EditionId { get; set; } = string.Empty;
        public string RawDliOutput { get; set; } = string.Empty;
        public string RawXprOutput { get; set; } = string.Empty;
        public LicenseStatus Status { get; set; } = LicenseStatus.Unknown;
        public string WarningMessage { get; set; } = string.Empty;
    }
}
