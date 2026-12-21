using HoangPhucITToolkit.Models;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Net.NetworkInformation;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace HoangPhucITToolkit.ViewModels
{
    public class NetworkMonitorViewModel : BindableBase, IDisposable
    {
        private string _pingTarget = "8.8.8.8";
        public string PingTarget { get => _pingTarget; set => SetProperty(ref _pingTarget, value); }

        private bool _isMonitoring = false;
        public bool IsMonitoring { get => _isMonitoring; set => SetProperty(ref _isMonitoring, value); }

        // Metrics
        private string _avgLatency = "0 ms";
        public string AvgLatency { get => _avgLatency; set => SetProperty(ref _avgLatency, value); }

        private string _maxLatency = "0 ms";
        public string MaxLatency { get => _maxLatency; set => SetProperty(ref _maxLatency, value); }

        private string _minLatency = "0 ms";
        public string MinLatency { get => _minLatency; set => SetProperty(ref _minLatency, value); }

        private string _jitter = "0 ms";
        public string Jitter { get => _jitter; set => SetProperty(ref _jitter, value); }

        private string _packetLoss = "0 %";
        public string PacketLoss { get => _packetLoss; set => SetProperty(ref _packetLoss, value); }

        private string _currentDownSpeed = "0.00 MB/s";
        public string CurrentDownSpeed { get => _currentDownSpeed; set => SetProperty(ref _currentDownSpeed, value); }

        private string _currentUpSpeed = "0.00 MB/s";
        public string CurrentUpSpeed { get => _currentUpSpeed; set => SetProperty(ref _currentUpSpeed, value); }
        
        private string _activeAdapterName = "Đang tìm...";
        public string ActiveAdapterName { get => _activeAdapterName; set => SetProperty(ref _activeAdapterName, value); }

        private NetworkAdapterItem? _selectedAdapter;
        public NetworkAdapterItem? SelectedAdapter
        {
            get => _selectedAdapter;
            set
            {
                if (SetProperty(ref _selectedAdapter, value))
                {
                    OnSelectedAdapterChanged();
                }
            }
        }

        private bool _isAlerting = false;
        public bool IsAlerting { get => _isAlerting; set => SetProperty(ref _isAlerting, value); }

        public DelegateCommand StartMonitoringCommand { get; }
        public DelegateCommand StopMonitoringCommand { get; }
        public DelegateCommand RefreshAdaptersCommand { get; }

        // Danh sách các card mạng cho ComboBox
        public ObservableCollection<NetworkAdapterItem> AvailableAdapters { get; } = new();

        // Data arrays for the view to render
        public ObservableCollection<int> PingHistory { get; } = new();
        public ObservableCollection<double> TrafficDownHistory { get; } = new();
        public ObservableCollection<double> TrafficUpHistory { get; } = new();

        public event Action? OnDataUpdated;

        private CancellationTokenSource? _cts;
        private readonly int _maxHistory = 60; // Keep 60 seconds of data

        private NetworkInterface? _activeNic;
        private long _lastBytesReceived = 0;
        private long _lastBytesSent = 0;

        public NetworkMonitorViewModel()
        {
            StartMonitoringCommand = new DelegateCommand(StartMonitoring, () => !IsMonitoring)
                .ObservesProperty(() => IsMonitoring);
            StopMonitoringCommand = new DelegateCommand(StopMonitoring, () => IsMonitoring)
                .ObservesProperty(() => IsMonitoring);
            RefreshAdaptersCommand = new DelegateCommand(LoadAdapters);

            // Initialize with zeroes
            for (int i = 0; i < _maxHistory; i++)
            {
                PingHistory.Add(0);
                TrafficDownHistory.Add(0);
                TrafficUpHistory.Add(0);
            }

            // Quét và tải danh sách card mạng ban đầu
            LoadAdapters();
        }

        public void LoadAdapters()
        {
            try
            {
                var interfaces = NetworkInterface.GetAllNetworkInterfaces();
                string[] virtualKeywords = { "VMware", "Virtual", "Hyper-V", "Loopback", "TAP", "TUN" };

                var candidates = interfaces
                    .Where(nic => nic.OperationalStatus == OperationalStatus.Up &&
                                  nic.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .Select(nic =>
                    {
                        var ipProps = nic.GetIPProperties();
                        var ipv4Info = ipProps.UnicastAddresses.FirstOrDefault(u =>
                            u.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork &&
                            !u.Address.ToString().StartsWith("127."));

                        string ip = ipv4Info?.Address.ToString() ?? "";
                        bool hasGateway = ipProps.GatewayAddresses.Any(g =>
                            g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork &&
                            !g.Address.ToString().Equals("0.0.0.0"));

                        bool isVirtual = virtualKeywords.Any(kw =>
                            nic.Description.Contains(kw, StringComparison.OrdinalIgnoreCase) ||
                            nic.Name.Contains(kw, StringComparison.OrdinalIgnoreCase));

                        string display = string.IsNullOrWhiteSpace(ip)
                            ? $"{nic.Name} ({nic.Description})"
                            : $"{nic.Name} - {ip} ({nic.Description})";

                        int priority = 0;
                        if (!isVirtual && hasGateway && !string.IsNullOrWhiteSpace(ip)) priority = 4;
                        else if (!isVirtual && !string.IsNullOrWhiteSpace(ip)) priority = 3;
                        else if (hasGateway && !string.IsNullOrWhiteSpace(ip)) priority = 2;
                        else if (!string.IsNullOrWhiteSpace(ip)) priority = 1;

                        return new
                        {
                            Item = new NetworkAdapterItem
                            {
                                Interface = nic,
                                Name = nic.Name,
                                Description = nic.Description,
                                IpAddress = ip,
                                DisplayName = display
                            },
                            Priority = priority
                        };
                    })
                    .OrderByDescending(x => x.Priority)
                    .ThenBy(x => x.Item.Name)
                    .Select(x => x.Item)
                    .ToList();

                var currentSelectedId = SelectedAdapter?.Id;

                AvailableAdapters.Clear();
                foreach (var item in candidates)
                {
                    AvailableAdapters.Add(item);
                }

                if (!string.IsNullOrEmpty(currentSelectedId))
                {
                    SelectedAdapter = AvailableAdapters.FirstOrDefault(a => a.Id == currentSelectedId)
                                      ?? AvailableAdapters.FirstOrDefault();
                }
                else
                {
                    SelectedAdapter = AvailableAdapters.FirstOrDefault();
                }

                if (SelectedAdapter == null)
                {
                    ActiveAdapterName = "Không tìm thấy kết nối mạng";
                }
            }
            catch (Exception)
            {
                ActiveAdapterName = "Lỗi quét card mạng";
            }
        }

        private void OnSelectedAdapterChanged()
        {
            if (_selectedAdapter != null && _selectedAdapter.Interface != null)
            {
                _activeNic = _selectedAdapter.Interface;
                ActiveAdapterName = _selectedAdapter.Name;
                try
                {
                    var stats = _activeNic.GetIPv4Statistics();
                    _lastBytesReceived = stats.BytesReceived;
                    _lastBytesSent = stats.BytesSent;
                }
                catch
                {
                    _lastBytesReceived = 0;
                    _lastBytesSent = 0;
                }
                CurrentDownSpeed = "0.00 MB/s";
                CurrentUpSpeed = "0.00 MB/s";
            }
            else
            {
                _activeNic = null;
                ActiveAdapterName = "Chưa chọn card mạng";
                _lastBytesReceived = 0;
                _lastBytesSent = 0;
            }
        }

        private void StartMonitoring()
        {
            if (string.IsNullOrWhiteSpace(PingTarget)) return;

            if (_selectedAdapter == null || _activeNic == null)
            {
                LoadAdapters();
            }

            IsMonitoring = true;
            _cts = new CancellationTokenSource();

            Task.Run(() => MonitoringLoop(_cts.Token), _cts.Token);
        }

        private void StopMonitoring()
        {
            IsMonitoring = false;
            _cts?.Cancel();
            IsAlerting = false;
        }

        private async Task MonitoringLoop(CancellationToken token)
        {
            using var ping = new Ping();

            while (!token.IsCancellationRequested)
            {
                try
                {
                    // 1. Ping
                    int latency = -1;
                    try
                    {
                        var reply = await ping.SendPingAsync(PingTarget, 1000);
                        if (reply.Status == IPStatus.Success)
                        {
                            latency = (int)reply.RoundtripTime;
                        }
                    }
                    catch { latency = -1; }

                    // 2. Traffic
                    double mbpsDown = 0;
                    double mbpsUp = 0;
                    var nic = _activeNic;
                    if (nic != null)
                    {
                        try
                        {
                            var stats = nic.GetIPv4Statistics();
                            long currentReceived = stats.BytesReceived;
                            long currentSent = stats.BytesSent;

                            if (_lastBytesReceived > 0 && currentReceived >= _lastBytesReceived)
                            {
                                mbpsDown = (currentReceived - _lastBytesReceived) / 1024.0 / 1024.0;
                            }
                            if (_lastBytesSent > 0 && currentSent >= _lastBytesSent)
                            {
                                mbpsUp = (currentSent - _lastBytesSent) / 1024.0 / 1024.0;
                            }

                            _lastBytesReceived = currentReceived;
                            _lastBytesSent = currentSent;
                        }
                        catch
                        {
                            _lastBytesReceived = 0;
                            _lastBytesSent = 0;
                        }
                    }

                    // 3. Update UI Collections
                    Application.Current.Dispatcher.Invoke(() =>
                    {
                        PingHistory.RemoveAt(0);
                        PingHistory.Add(latency);

                        TrafficDownHistory.RemoveAt(0);
                        TrafficDownHistory.Add(mbpsDown);

                        TrafficUpHistory.RemoveAt(0);
                        TrafficUpHistory.Add(mbpsUp);

                        CalculateMetrics();
                        OnDataUpdated?.Invoke();
                    });
                }
                catch (Exception)
                {
                    // Ignore transient errors
                }

                await Task.Delay(1000, token); // Wait 1 second
            }
        }

        private void CalculateMetrics()
        {
            var validPings = PingHistory.Where(p => p >= 0).ToList();
            int totalPings = PingHistory.Count(p => p != 0); // Ignore initial zeroes
            if (totalPings == 0) totalPings = 1;

            int lostPings = PingHistory.Count(p => p == -1);

            if (validPings.Any())
            {
                AvgLatency = $"{(int)validPings.Average()} ms";
                MaxLatency = $"{validPings.Max()} ms";
                MinLatency = $"{validPings.Min()} ms";

                // Calculate Jitter (average of differences between consecutive pings)
                if (validPings.Count > 1)
                {
                    double jitterSum = 0;
                    for (int i = 1; i < validPings.Count; i++)
                    {
                        jitterSum += Math.Abs(validPings[i] - validPings[i - 1]);
                    }
                    Jitter = $"{(int)(jitterSum / (validPings.Count - 1))} ms";
                }
                else
                {
                    Jitter = "0 ms";
                }
            }
            else
            {
                AvgLatency = "-";
                MaxLatency = "-";
                MinLatency = "-";
                Jitter = "-";
            }

            double lossPct = (double)lostPings / _maxHistory * 100;
            PacketLoss = $"{lossPct:F1} %";

            CurrentDownSpeed = $"{TrafficDownHistory.Last():F2} MB/s";
            CurrentUpSpeed = $"{TrafficUpHistory.Last():F2} MB/s";

            // Visual Alert Logic
            int lastPing = PingHistory.Last();
            IsAlerting = lastPing == -1 || lastPing > 150;
        }

        public void Dispose()
        {
            _cts?.Cancel();
            _cts?.Dispose();
        }
    }
}
