using System.Collections.Generic;
using System.Threading.Tasks;
using HoangPhucITToolkit.Models;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface IOptimizeService
    {
        Task<long> CleanSystemJunkAsync(System.IProgress<string> progress);
        Task<List<AppUsageModel>> GetInstalledAppsSizeAsync();
        Task<List<FolderUsageModel>> GetLargeFoldersAsync();
        Task<List<FolderUsageModel>> AnalyzeCustomFolderAsync(string path);
        Task<bool> UninstallAppAsync(AppUsageModel app);
        Task<List<string>> FindAppTracesAsync(AppUsageModel app);
        Task DeleteTracesAsync(List<string> paths);
    }
}
