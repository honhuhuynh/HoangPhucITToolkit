namespace HoangPhucITToolkit.Models
{
    public class LocalUserAccountModel
    {
        public string Sid { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public bool IsDisabled { get; set; }
        public string DisplayName => string.IsNullOrWhiteSpace(FullName)
            ? $"{UserName}{(IsDisabled ? " (đã tắt)" : string.Empty)}"
            : $"{UserName} - {FullName}{(IsDisabled ? " (đã tắt)" : string.Empty)}";
    }
}
