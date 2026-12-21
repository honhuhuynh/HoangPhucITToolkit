using HoangPhucITToolkit.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface IBackupRestoreService
    {
        Task<List<BackupItemOption>> DiscoverBackupItemsAsync();
        long GetAvailableFreeSpaceBytes(string destinationPath);
        List<string> FindRunningConflictApps(IEnumerable<BackupItemOption> selectedItems);
        Task<(bool Success, string BackupFolderPath, string SummaryLog)> RunBackupAsync(
            string destinationRoot,
            IEnumerable<BackupItemOption> selectedItems,
            IProgress<string>? progress = null);

        Task<BackupManifest?> LoadManifestAsync(string backupFolder);
        Task<(bool Success, string SummaryLog)> RunRestoreAsync(
            string backupFolder,
            BackupManifest manifest,
            IEnumerable<BackupItemOption> selectedItems,
            bool overwriteExisting,
            IProgress<string>? progress = null);

        string FormatBytes(long bytes);
    }
}
