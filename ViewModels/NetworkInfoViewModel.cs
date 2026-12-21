using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using HoangPhucITToolkit.Views;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace HoangPhucITToolkit.ViewModels
{
    public class NetworkInfoViewModel : BindableBase
    {
        private readonly INetworkService _networkService;
        private readonly ISmbShareUnlockService _smbShareUnlockService;

        private bool _isLoading;
        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }

        private string _lastScanTime = "Chưa quét";
        public string LastScanTime { get => _lastScanTime; set => SetProperty(ref _lastScanTime, value); }

        private string _publicIp = "Đang tải...";
        public string PublicIp { get => _publicIp; set => SetProperty(ref _publicIp, value); }

        private string _pingOutput = string.Empty;
        public string PingOutput { get => _pingOutput; set => SetProperty(ref _pingOutput, value); }

        private string _speedtestOutput = string.Empty;
        public string SpeedtestOutput { get => _speedtestOutput; set => SetProperty(ref _speedtestOutput, value); }

        private SpeedtestResultModel? _speedtestResult;
        public SpeedtestResultModel? SpeedtestResult { get => _speedtestResult; set => SetProperty(ref _speedtestResult, value); }

        private bool _isSpeedtestRunning;
        public bool IsSpeedtestRunning { get => _isSpeedtestRunning; set => SetProperty(ref _isSpeedtestRunning, value); }

        private string _lanBandwidthTarget = "192.168.20.20";
        public string LanBandwidthTarget { get => _lanBandwidthTarget; set => SetProperty(ref _lanBandwidthTarget, value); }
        private string _lanBandwidthOutput = string.Empty;
        public string LanBandwidthOutput { get => _lanBandwidthOutput; set => SetProperty(ref _lanBandwidthOutput, value); }
        private bool _isLanBandwidthRunning;
        public bool IsLanBandwidthRunning { get => _isLanBandwidthRunning; set => SetProperty(ref _isLanBandwidthRunning, value); }

        private bool _isContinuousPing;
        public bool IsContinuousPing { get => _isContinuousPing; set => SetProperty(ref _isContinuousPing, value); }

        // Advanced Tools Properties
        private string _scanLanTarget = "192.168.1.1";
        public string ScanLanTarget { get => _scanLanTarget; set => SetProperty(ref _scanLanTarget, value); }
        private string _scanLanOutput = string.Empty;
        public string ScanLanOutput { get => _scanLanOutput; set => SetProperty(ref _scanLanOutput, value); }
        private bool _isScanLanRunning;
        public bool IsScanLanRunning { get => _isScanLanRunning; set => SetProperty(ref _isScanLanRunning, value); }

        private string _traceRouteTarget = "8.8.8.8";
        public string TraceRouteTarget { get => _traceRouteTarget; set => SetProperty(ref _traceRouteTarget, value); }
        private string _traceRouteOutput = string.Empty;
        public string TraceRouteOutput { get => _traceRouteOutput; set => SetProperty(ref _traceRouteOutput, value); }
        private bool _isTraceRouteRunning;
        public bool IsTraceRouteRunning { get => _isTraceRouteRunning; set => SetProperty(ref _isTraceRouteRunning, value); }

        private ObservableCollection<WifiProfileModel> _wifiProfiles = new();
        public ObservableCollection<WifiProfileModel> WifiProfiles { get => _wifiProfiles; set => SetProperty(ref _wifiProfiles, value); }
        private bool _isWifiLoading;
        public bool IsWifiLoading { get => _isWifiLoading; set => SetProperty(ref _isWifiLoading, value); }

        private string _scanPortTarget = "127.0.0.1";
        public string ScanPortTarget { get => _scanPortTarget; set => SetProperty(ref _scanPortTarget, value); }
        private string _scanPortList = "80, 443, 3389, 445";
        public string ScanPortList { get => _scanPortList; set => SetProperty(ref _scanPortList, value); }
        private string _scanPortOutput = string.Empty;
        public string ScanPortOutput { get => _scanPortOutput; set => SetProperty(ref _scanPortOutput, value); }
        private bool _isScanPortRunning;
        public bool IsScanPortRunning { get => _isScanPortRunning; set => SetProperty(ref _isScanPortRunning, value); }

        private string _nsLookupTarget = "google.com";
        public string NsLookupTarget { get => _nsLookupTarget; set => SetProperty(ref _nsLookupTarget, value); }
        private string _nsLookupOutput = string.Empty;
        public string NsLookupOutput { get => _nsLookupOutput; set => SetProperty(ref _nsLookupOutput, value); }
        private bool _isNsLookupRunning;
        public bool IsNsLookupRunning { get => _isNsLookupRunning; set => SetProperty(ref _isNsLookupRunning, value); }

        private string _commandOutput = string.Empty;
        public string CommandOutput { get => _commandOutput; set => SetProperty(ref _commandOutput, value); }

        private string _pingTarget = "8.8.8.8";
        public string PingTarget { get => _pingTarget; set => SetProperty(ref _pingTarget, value); }

        public ObservableCollection<NetworkAdapterModel> Adapters { get; } = new();

        private NetworkAdapterModel? _selectedAdapter;
        public NetworkAdapterModel? SelectedAdapter
        {
            get => _selectedAdapter;
            set => SetProperty(ref _selectedAdapter, value);
        }

        public DelegateCommand RefreshCommand { get; }
        public DelegateCommand CopyCommand { get; }
        public DelegateCommand PingCommand { get; }
        public DelegateCommand StopPingCommand { get; }
        public DelegateCommand SpeedtestCommand { get; }
        public DelegateCommand MeasureLanBandwidthCommand { get; }
        public DelegateCommand FlushDnsCommand { get; }
        public DelegateCommand RenewIpCommand { get; }

        public DelegateCommand ScanLanCommand { get; }
        public DelegateCommand TraceRouteCommand { get; }
        public DelegateCommand LoadWifiCommand { get; }
        public DelegateCommand ScanPortCommand { get; }
        public DelegateCommand NsLookupCommand { get; }
        public DelegateCommand OpenSmbUnlockWindowCommand { get; }
        public DelegateCommand<NetworkAdapterModel> ToggleAdapterCommand { get; }

        private CancellationTokenSource? _pingCts;

        public NetworkInfoViewModel(INetworkService networkService, ISmbShareUnlockService smbShareUnlockService)
        {
            _networkService = networkService;
            _smbShareUnlockService = smbShareUnlockService;
            RefreshCommand = new DelegateCommand(async () => await LoadDataAsync());
            CopyCommand = new DelegateCommand(CopyToClipboard);
            PingCommand = new DelegateCommand(async () => await DoPingAsync());
            StopPingCommand = new DelegateCommand(StopPing);
            SpeedtestCommand = new DelegateCommand(async () => await DoSpeedtestAsync());
            MeasureLanBandwidthCommand = new DelegateCommand(async () => await DoMeasureLanBandwidthAsync());
            FlushDnsCommand = new DelegateCommand(async () => await DoFlushDnsAsync());
            RenewIpCommand = new DelegateCommand(async () => await DoRenewIpAsync());

            ScanLanCommand = new DelegateCommand(async () => await DoScanLanAsync());
            TraceRouteCommand = new DelegateCommand(async () => await DoTraceRouteAsync());
            LoadWifiCommand = new DelegateCommand(async () => await DoLoadWifiAsync());
            ScanPortCommand = new DelegateCommand(async () => await DoScanPortAsync());
            NsLookupCommand = new DelegateCommand(async () => await DoNsLookupAsync());
            ToggleAdapterCommand = new DelegateCommand<NetworkAdapterModel>(async (adapter) => await OnToggleAdapter(adapter));

            OpenSmbUnlockWindowCommand = new DelegateCommand(() =>
            {
                var vm = new SmbShareUnlockViewModel(_smbShareUnlockService);
                if (!string.IsNullOrWhiteSpace(ScanPortTarget) && ScanPortTarget != "127.0.0.1")
                {
                    vm.RemoteTargetHost = ScanPortTarget.Trim();
                }
                var dialog = new SmbShareUnlockWindow(vm)
                {
                    Owner = Application.Current.MainWindow
                };
                dialog.ShowDialog();
            });
        }

        private async Task OnToggleAdapter(NetworkAdapterModel adapter)
        {
            if (adapter == null) return;
            bool enable = !adapter.IsEnabled;
            IsLoading = true;
            try
            {
                await _networkService.ToggleAdapterAsync(adapter.Name, enable);
                await LoadDataAsync(); // Refresh list after toggle
            }
            finally
            {
                IsLoading = false;
            }
        }

        public async Task LoadDataAsync()
        {
            IsLoading = true;
            try
            {
                var adapters = await _networkService.GetNetworkAdaptersAsync();
                Adapters.Clear();
                foreach (var a in adapters) Adapters.Add(a);
                SelectedAdapter = Adapters.FirstOrDefault(a => a.Status == "Đang kết nối");
                PublicIp = await _networkService.GetPublicIpAsync();
                LastScanTime = DateTime.Now.ToString("HH:mm:ss dd/MM/yyyy");
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task DoPingAsync()
        {
            if (string.IsNullOrWhiteSpace(PingTarget)) return;
            
            if (IsContinuousPing)
            {
                PingOutput = "Đang ping liên tục... Bấm 'Dừng' để kết thúc.\n";
                _pingCts = new CancellationTokenSource();
                IsLoading = true;
                
                // Do not await if we want to let UI remain free, but await is fine since IsLoading is set
                // Actually if we await, the loading spinner spins. Let's just run it fire-and-forget.
                _ = _networkService.RunPingContinuousAsync(PingTarget, line =>
                {
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        PingOutput += line + "\n";
                    });
                }, _pingCts.Token).ContinueWith(t => 
                {
                    Application.Current.Dispatcher.Invoke(() => IsLoading = false);
                });
            }
            else
            {
                IsLoading = true;
                PingOutput = "Đang ping...";
                try
                {
                    PingOutput = await _networkService.PingHostAsync(PingTarget);
                }
                finally
                {
                    IsLoading = false;
                }
            }
        }

        private void StopPing()
        {
            if (_pingCts != null)
            {
                _pingCts.Cancel();
                PingOutput += "\n[Đã dừng ping]";
            }
        }

        private async Task DoSpeedtestAsync()
        {
            if (IsSpeedtestRunning) return;
            IsSpeedtestRunning = true;
            SpeedtestResult = null;
            SpeedtestOutput = "Đang đo tốc độ mạng bằng Ookla Speedtest...\n(Vui lòng chờ khoảng 10 - 20 giây)";

            try
            {
                var result = await _networkService.RunSpeedtestAsync();
                if (result.IsSuccess)
                {
                    SpeedtestResult = result;
                    SpeedtestOutput = $"Hoàn tất! Máy chủ: {result.ServerName} ({result.Isp})";
                }
                else
                {
                    SpeedtestOutput = result.ErrorMessage;
                }
            }
            catch (Exception ex)
            {
                SpeedtestOutput = "Lỗi khi chạy Speedtest: " + ex.Message;
            }
            finally
            {
                IsSpeedtestRunning = false;
            }
        }

        private async Task DoFlushDnsAsync()
        {
            IsLoading = true;
            CommandOutput = "Đang xóa DNS cache...";
            try
            {
                CommandOutput = await _networkService.FlushDnsAsync();
            }
            finally { IsLoading = false; }
        }

        private async Task DoRenewIpAsync()
        {
            IsLoading = true;
            CommandOutput = "Đang gia hạn IP (có thể mất vài giây)...";
            try
            {
                CommandOutput = await _networkService.RenewIpAsync();
            }
            finally { IsLoading = false; }
        }

        private async Task DoScanLanAsync()
        {
            if (string.IsNullOrWhiteSpace(ScanLanTarget)) return;
            IsScanLanRunning = true;
            ScanLanOutput = string.Empty;
            try
            {
                var progress = new Progress<string>(msg => 
                {
                    Application.Current.Dispatcher.Invoke(() => ScanLanOutput += msg);
                });
                var result = await _networkService.ScanSubnetAsync(ScanLanTarget, progress);
                ScanLanOutput += "\n" + result;
            }
            finally
            {
                IsScanLanRunning = false;
            }
        }

        private async Task DoTraceRouteAsync()
        {
            if (string.IsNullOrWhiteSpace(TraceRouteTarget)) return;
            IsTraceRouteRunning = true;
            TraceRouteOutput = string.Empty;
            try
            {
                var progress = new Progress<string>(msg => 
                {
                    Application.Current.Dispatcher.Invoke(() => TraceRouteOutput += msg);
                });
                await _networkService.TraceRouteAsync(TraceRouteTarget, progress);
                TraceRouteOutput += "\n[Hoàn tất]";
            }
            finally
            {
                IsTraceRouteRunning = false;
            }
        }

        private async Task DoLoadWifiAsync()
        {
            IsWifiLoading = true;
            try
            {
                var profiles = await _networkService.GetWifiProfilesAsync();
                WifiProfiles.Clear();
                foreach (var p in profiles) WifiProfiles.Add(p);
            }
            finally
            {
                IsWifiLoading = false;
            }
        }

        private async Task DoScanPortAsync()
        {
            if (string.IsNullOrWhiteSpace(ScanPortTarget) || string.IsNullOrWhiteSpace(ScanPortList)) return;
            IsScanPortRunning = true;
            ScanPortOutput = string.Empty;
            try
            {
                var portsStr = ScanPortList.Split(new[] { ',', ' ' }, StringSplitOptions.RemoveEmptyEntries);
                var ports = new List<int>();
                foreach (var ps in portsStr)
                {
                    if (int.TryParse(ps, out int p)) ports.Add(p);
                }
                
                ScanPortOutput = await _networkService.ScanPortsAsync(ScanPortTarget, ports.ToArray());
            }
            finally
            {
                IsScanPortRunning = false;
            }
        }

        private async Task DoNsLookupAsync()
        {
            if (string.IsNullOrWhiteSpace(NsLookupTarget)) return;
            IsNsLookupRunning = true;
            NsLookupOutput = "Đang phân giải...";
            try
            {
                NsLookupOutput = await _networkService.NsLookupAsync(NsLookupTarget);
            }
            finally
            {
                IsNsLookupRunning = false;
            }
        }

        private async Task DoMeasureLanBandwidthAsync()
        {
            if (IsLanBandwidthRunning) return;
            IsLanBandwidthRunning = true;
            LanBandwidthOutput = "Đang kiểm tra Link Speed và đo băng thông LAN...";
            var progress = new Progress<string>(text => LanBandwidthOutput = text);
            try
            {
                LanBandwidthOutput = await _networkService.MeasureLanBandwidthAsync(LanBandwidthTarget, progress);
            }
            catch (Exception ex)
            {
                LanBandwidthOutput += $"\n[!] Lỗi: {ex.Message}";
            }
            finally
            {
                IsLanBandwidthRunning = false;
            }
        }

        private void CopyToClipboard()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== THÔNG TIN MẠNG - Hoàng Phúc IT Toolkit ===");
            sb.AppendLine($"IP Công cộng: {PublicIp}");
            foreach (var a in Adapters)
            {
                sb.AppendLine($"\n[{a.Type}] {a.Name} — {a.Status}");
                sb.AppendLine($"  IPv4: {a.IPv4}");
                sb.AppendLine($"  Subnet: {a.SubnetMask}");
                sb.AppendLine($"  Gateway: {a.DefaultGateway}");
                sb.AppendLine($"  DNS: {a.DnsServers}");
                sb.AppendLine($"  MAC: {a.MacAddress}");
            }
            sb.AppendLine($"\nThời gian quét: {LastScanTime}");
            Clipboard.SetText(sb.ToString());
        }
    }
}
