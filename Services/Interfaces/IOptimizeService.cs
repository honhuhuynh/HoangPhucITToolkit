using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using HoangPhucITToolkit.Models;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface IOptimizeService
    {
        (long Total, long Used, long Free) GetDiskCUsage();
        Task<Dictionary<string, long>> ScanJunkSizesAsync();
        Task<long> CleanSelectedJunkAsync(IEnumerable<string> selectedKeys, IProgress<string> progress);
        Task<long> CleanSystemJunkAsync(IProgress<string> progress);
        Task<List<FolderUsageModel>> ScanLargeFilesAsync(long minSizeBytes = 300 * 1024 * 1024);
        Task<List<FolderUsageModel>> GetLargeFoldersAsync();
        Task<List<FolderUsageModel>> AnalyzeCustomFolderAsync(string path);
        (bool IsOn, long SizeBytes) GetHibernateStatus();
        Task<bool> ToggleHibernateAsync(bool enable);
        void LaunchCleanmgr();
        void LaunchStorageSense();
        Task<List<AppUsageModel>> GetInstalledAppsSizeAsync();
        Task<bool> UninstallAppAsync(AppUsageModel app);
        Task<List<string>> FindAppTracesAsync(AppUsageModel app);
        Task DeleteTracesAsync(List<string> paths);
    }
}
