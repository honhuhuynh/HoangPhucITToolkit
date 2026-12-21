using System.Collections.Generic;
using System.Threading.Tasks;
using HoangPhucITToolkit.Models;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface IDriverService
    {
        Task<List<ErrorDevice>> GetErrorDevicesAsync();
        Task<List<OemDriver>> GetInstalledOemDriversAsync();
        Task<string> GetOemNameAsync();
        void OpenOemSupportTool(string oemName);
        Task InstallDriverBoosterAsync();
        Task InstallDriverEasyAsync();
        void OpenWindowsUpdate();
        void RemoveDriver(string publishedName);
        void RemoveDevice(string deviceId);
        void BackupDrivers(string destinationPath);
        void RestoreDrivers(string sourcePath);
        Task<CrashDiagnosisReport> GetCrashAndResetHistoryAsync(int days = 30);
    }
}
