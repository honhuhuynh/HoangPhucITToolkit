using HoangPhucITToolkit.Models;

namespace HoangPhucITToolkit.Services.Interfaces
{
    public interface INetworkService
    {
        Task<List<NetworkAdapterModel>> GetNetworkAdaptersAsync();
        Task<string> GetPublicIpAsync();
        Task<string> PingHostAsync(string host);
        Task RunPingContinuousAsync(string host, Action<string> onOutput, CancellationToken token);
        Task<SpeedtestResultModel> RunSpeedtestAsync();
        Task<string> MeasureLanBandwidthAsync(string targetUncOrIp, IProgress<string> progress);
        Task<string> ScanSubnetAsync(string baseIp, IProgress<string> progress);
        Task<string> TraceRouteAsync(string host, IProgress<string> progress);
        Task<List<WifiProfileModel>> GetWifiProfilesAsync();
        Task<string> ScanPortsAsync(string host, int[] ports);
        Task<string> NsLookupAsync(string host);
        Task<string> FlushDnsAsync();
        Task<string> RenewIpAsync();
        Task ToggleAdapterAsync(string adapterName, bool enable);
    }
}
