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

        private bool _isAlerting = false;
        public bool IsAlerting { get => _isAlerting; set => SetProperty(ref _isAlerting, value); }

        public DelegateCommand StartMonitoringCommand { get; }
        public DelegateCommand StopMonitoringCommand { get; }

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
                
            // Initialize with zeroes
            for (int i = 0; i < _maxHistory; i++)
            {
                PingHistory.Add(0);
                TrafficDownHistory.Add(0);
                TrafficUpHistory.Add(0);
            }
        }

        private void StartMonitoring()
        {
            if (string.IsNullOrWhiteSpace(PingTarget)) return;

            IsMonitoring = true;
            _cts = new CancellationTokenSource();
            
            FindActiveNetworkAdapter();

            Task.Run(() => MonitoringLoop(_cts.Token), _cts.Token);
        }

        private void StopMonitoring()
        {
            IsMonitoring = false;
            _cts?.Cancel();
            IsAlerting = false;
        }

        private void FindActiveNetworkAdapter()
        {
            var interfaces = NetworkInterface.GetAllNetworkInterfaces();
            
            // Tìm adapter có cấu hình Gateway (thường là mạng chính ra Internet)
            _activeNic = interfaces.FirstOrDefault(nic => 
                nic.OperationalStatus == OperationalStatus.Up && 
                nic.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                nic.GetIPProperties().GatewayAddresses.Count > 0);

            // Fallback: nếu không tìm thấy (ví dụ một số VPN), chọn adapter có lưu lượng nhận lớn nhất
            if (_activeNic == null)
            {
                _activeNic = interfaces
                    .Where(nic => nic.OperationalStatus == OperationalStatus.Up && nic.NetworkInterfaceType != NetworkInterfaceType.Loopback)
                    .OrderByDescending(nic => nic.GetIPv4Statistics().BytesReceived)
                    .FirstOrDefault();
            }

            if (_activeNic != null)
            {
                ActiveAdapterName = _activeNic.Name;
                _lastBytesReceived = _activeNic.GetIPv4Statistics().BytesReceived;
                _lastBytesSent = _activeNic.GetIPv4Statistics().BytesSent;
            }
            else
            {
                ActiveAdapterName = "Không tìm thấy kết nối mạng";
            }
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
                    if (_activeNic != null)
                    {
                        var stats = _activeNic.GetIPv4Statistics();
                        long currentReceived = stats.BytesReceived;
                        long currentSent = stats.BytesSent;

                        if (currentReceived >= _lastBytesReceived)
                        {
                            mbpsDown = (currentReceived - _lastBytesReceived) / 1024.0 / 1024.0;
                        }
                        if (currentSent >= _lastBytesSent)
                        {
                            mbpsUp = (currentSent - _lastBytesSent) / 1024.0 / 1024.0;
                        }

                        _lastBytesReceived = currentReceived;
                        _lastBytesSent = currentSent;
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
