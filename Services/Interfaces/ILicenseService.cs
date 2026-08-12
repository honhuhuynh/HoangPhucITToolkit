using HoangPhucITToolkit.Models;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface ILicenseService
    {
        Task<LicenseInfoModel> GetLicenseInfoAsync();
        Task<LicenseInfoModel> GetOfficeLicenseInfoAsync();
        Task<LicenseInfoModel> GetAutodeskLicenseInfoAsync();
    }
}
