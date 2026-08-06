using HoangPhucITToolkit.Models;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface ISystemInfoService
    {
        Task<SystemInfoModel> GetSystemInfoAsync();
    }
}
