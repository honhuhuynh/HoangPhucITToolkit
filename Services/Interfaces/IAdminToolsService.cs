using HoangPhucITToolkit.Models;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface IAdminToolsService
    {
        // Local PC Tools
        void OpenTool(string toolName);
        Task<string> RunGpUpdateAsync();
        Task<string> GetSleepModeStatusAsync();
        Task<string> DisableSleepModeAsync();
        Task<string> RestoreDefaultSleepModeAsync(int acMinutes = 30, int dcMinutes = 15);
        Task<List<ServiceItemModel>> GetServicesAsync();
        Task<string> RestartServiceAsync(string serviceName);
        Task<List<InstalledProgramModel>> GetInstalledProgramsAsync();
        Task<List<UserProfileModel>> GetUserProfilesAsync();
        Task<string> GetUserProfileSizeAsync(string profilePath, CancellationToken cancellationToken);
        Task<string> DeleteUserProfileAsync(string sid);
        Task<List<LocalUserAccountModel>> GetLocalUserAccountsAsync();
        Task<string> ResetLocalUserPasswordAsync(string sid, string newPassword);
        Task<string> SetLocalUserAccountEnabledAsync(string sid, bool enabled);

        // AD Lookup
        Task<AdUserInfoModel?> LookupAdUserAsync(string username);
        Task<AdComputerInfoModel?> LookupAdComputerAsync(string computerName);

        // Server Management
        List<ServerEntryModel> GetServerList();
        void SaveServerList(List<ServerEntryModel> servers);
        Task<string> PingServerAsync(string ipAddress);
        Task<string> ExecuteTracerouteAsync(string ipOrDomain, IProgress<string> progress);
        Task<string> AddRevitRouteAsync(string targetNetwork, string subnetMask);
        Task<string> RemoveRevitRouteAsync(string targetNetwork);
        Task<List<RouteItemModel>> GetActiveRoutesAsync();
        Task<bool> TestTcpPortAsync(string ipAddress, int port);
        void OpenRdp(string ipAddress);

        // Drive Letter Management
        Task<List<DrivePartitionModel>> GetPartitionsWithLetterAsync();
        Task<List<DrivePartitionModel>> GetUnassignedPartitionsAsync();
        Task<string> RemoveDriveLetterAsync(string driveLetter, bool whatIfMode);
        Task<string> AssignDriveLetterAsync(int diskNumber, int partitionNumber, string letter);

        // HostMonitor & VM Tools
        void OpenHostMonitorWeb();
        Task<string> AddHostMonitorLocalHostsAsync();
        Task<string> CreateDnsRecordAsync();
        Task<string> GrantQuserVmAsync();

        // HP-Navigator Tools
        void OpenNavigatorWeb();
        Task<string> SetupNavigatorClientAsync();
        Task<(bool Success, string Path, string Message)> ExportNavigatorSetupToolAsync();
    }
}

