using HoangPhucITToolkit.Models;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface IAdminToolsService
    {
        // Local PC Tools
        void OpenTool(string toolName);
        Task<string> RunGpUpdateAsync();
        Task<List<ServiceItemModel>> GetServicesAsync();
        Task<string> RestartServiceAsync(string serviceName);
        Task<List<InstalledProgramModel>> GetInstalledProgramsAsync();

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
    }
}

