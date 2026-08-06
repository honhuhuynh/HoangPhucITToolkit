using HoangPhucITToolkit.Models;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface ILicenseService
    {
        Task<LicenseInfoModel> GetLicenseInfoAsync();
    }
}
