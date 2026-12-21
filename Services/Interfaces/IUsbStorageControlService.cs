namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface IUsbStorageControlService
    {
        string GetUsbStorageStatus();
        Task<string> SetUsbStorageBlockedAsync(bool blocked);
    }
}
