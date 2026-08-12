using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Prism.Commands;
using Prism.Mvvm;
using System.Collections.ObjectModel;
using System.Windows;


namespace HoangPhucITToolkit.ViewModels
{
    public class AdminToolsViewModel : BindableBase
    {
        private readonly IAdminToolsService _adminToolsService;

        private bool _isLoading;
        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }

        private string _commandOutput = string.Empty;
        public string CommandOutput { get => _commandOutput; set => SetProperty(ref _commandOutput, value); }

        // === Local PC ===
        public ObservableCollection<ServiceItemModel> Services { get; } = new();
        public ObservableCollection<InstalledProgramModel> InstalledPrograms { get; } = new();

        private string _serviceFilter = string.Empty;
        public string ServiceFilter
        {
            get => _serviceFilter;
            set
            {
                SetProperty(ref _serviceFilter, value);
                FilterServices();
            }
        }

        private ObservableCollection<ServiceItemModel> _allServices = new();

        private ServiceItemModel? _selectedService;
        public ServiceItemModel? SelectedService { get => _selectedService; set => SetProperty(ref _selectedService, value); }

        private string _programFilter = string.Empty;
        public string ProgramFilter
        {
            get => _programFilter;
            set
            {
                SetProperty(ref _programFilter, value);
                FilterPrograms();
            }
        }
        private ObservableCollection<InstalledProgramModel> _allPrograms = new();

        // === AD ===
        private string _adUsername = string.Empty;
        public string AdUsername { get => _adUsername; set => SetProperty(ref _adUsername, value); }

        private string _adComputerName = string.Empty;
        public string AdComputerName { get => _adComputerName; set => SetProperty(ref _adComputerName, value); }

        private AdUserInfoModel? _adUserResult;
        public AdUserInfoModel? AdUserResult { get => _adUserResult; set => SetProperty(ref _adUserResult, value); }

        private AdComputerInfoModel? _adComputerResult;
        public AdComputerInfoModel? AdComputerResult { get => _adComputerResult; set => SetProperty(ref _adComputerResult, value); }

        private string _adLookupError = string.Empty;
        public string AdLookupError { get => _adLookupError; set => SetProperty(ref _adLookupError, value); }

        // === Servers ===
        public ObservableCollection<ServerEntryModel> Servers { get; } = new();

        private ServerEntryModel? _selectedServer;
        public ServerEntryModel? SelectedServer { get => _selectedServer; set => SetProperty(ref _selectedServer, value); }

        private string _newServerName = string.Empty;
        public string NewServerName { get => _newServerName; set => SetProperty(ref _newServerName, value); }

        private string _newServerIp = string.Empty;
        public string NewServerIp { get => _newServerIp; set => SetProperty(ref _newServerIp, value); }

        private string _newServerDesc = string.Empty;
        public string NewServerDesc { get => _newServerDesc; set => SetProperty(ref _newServerDesc, value); }

        private string _testPort = "3389";
        public string TestPort { get => _testPort; set => SetProperty(ref _testPort, value); }

        private string _portTestResult = string.Empty;
        public string PortTestResult { get => _portTestResult; set => SetProperty(ref _portTestResult, value); }

        private string _revitTargetNetwork = "192.168.10.0";
        public string RevitTargetNetwork { get => _revitTargetNetwork; set => SetProperty(ref _revitTargetNetwork, value); }

        private string _revitSubnetMask = "255.255.255.0";
        public string RevitSubnetMask { get => _revitSubnetMask; set => SetProperty(ref _revitSubnetMask, value); }

        private string _routeLog = "";
        public string RouteLog { get => _routeLog; set => SetProperty(ref _routeLog, value); }

        public ObservableCollection<RouteItemModel> RouteList { get; } = new();

        private RouteItemModel? _selectedRoute;
        public RouteItemModel? SelectedRoute
        {
            get => _selectedRoute;
            set
            {
                if (SetProperty(ref _selectedRoute, value))
                {
                    if (_selectedRoute != null && _selectedRoute.NetworkDestination != "0.0.0.0")
                    {
                        RevitTargetNetwork = _selectedRoute.NetworkDestination;
                        if (!string.IsNullOrWhiteSpace(_selectedRoute.Netmask) && _selectedRoute.Netmask != "255.255.255.255")
                            RevitSubnetMask = _selectedRoute.Netmask;
                    }
                }
            }
        }

        // Commands - Local PC
        public DelegateCommand<string> OpenToolCommand { get; }
        public DelegateCommand RunGpUpdateCommand { get; }
        public DelegateCommand LoadServicesCommand { get; }
        public DelegateCommand RestartServiceCommand { get; }
        public DelegateCommand LoadProgramsCommand { get; }
        public DelegateCommand OpenProgramsCommand { get; }

        // Commands - AD
        public DelegateCommand LookupUserCommand { get; }
        public DelegateCommand LookupComputerCommand { get; }

        // Commands - Server
        public DelegateCommand AddServerCommand { get; }
        public DelegateCommand RemoveServerCommand { get; }
        public DelegateCommand PingServerCommand { get; }
        public DelegateCommand OpenRdpCommand { get; }
        public DelegateCommand TestPortCommand { get; }
        public DelegateCommand AddRevitRouteCommand { get; }
        public DelegateCommand RemoveRevitRouteCommand { get; }
        public DelegateCommand LoadRoutesCommand { get; }

        // === Drive Letter ===
        public ObservableCollection<DrivePartitionModel> DrivePartitions { get; } = new();
        public ObservableCollection<DrivePartitionModel> UnassignedPartitions { get; } = new();

        private DrivePartitionModel? _selectedPartition;
        public DrivePartitionModel? SelectedPartition { get => _selectedPartition; set => SetProperty(ref _selectedPartition, value); }

        private DrivePartitionModel? _selectedUnassigned;
        public DrivePartitionModel? SelectedUnassigned { get => _selectedUnassigned; set => SetProperty(ref _selectedUnassigned, value); }

        private string _removeLetterInput = string.Empty;
        public string RemoveLetterInput { get => _removeLetterInput; set => SetProperty(ref _removeLetterInput, value); }

        private string _assignLetterInput = string.Empty;
        public string AssignLetterInput { get => _assignLetterInput; set => SetProperty(ref _assignLetterInput, value); }

        private string _driveLetterResult = string.Empty;
        public string DriveLetterResult { get => _driveLetterResult; set => SetProperty(ref _driveLetterResult, value); }

        public DelegateCommand FixPrintSpoolerCommand { get; }
        public DelegateCommand FixSharePrinterCommand { get; }
        public DelegateCommand FixNetworkCommand { get; }
        public DelegateCommand RestartExplorerCommand { get; }
        public DelegateCommand FixWinUpdateCommand { get; }
        public DelegateCommand FixTimeSyncCommand { get; }
        public DelegateCommand FixNetworkDiscoveryCommand { get; }
        public DelegateCommand FixSystemRestoreCommand { get; }

        // Commands - Drive Letter
        public DelegateCommand LoadDrivePartitionsCommand { get; }
        public DelegateCommand RemoveLetterWhatIfCommand { get; }
        public DelegateCommand RemoveLetterRealCommand { get; }
        public DelegateCommand LoadUnassignedCommand { get; }
        public DelegateCommand AssignLetterCommand { get; }

        public AdminToolsViewModel(IAdminToolsService adminToolsService)
        {
            _adminToolsService = adminToolsService;

            OpenToolCommand = new DelegateCommand<string>(tool =>
            {
                try { _adminToolsService.OpenTool(tool); }
                catch (Exception ex) { CommandOutput = $"Lỗi mở {tool}: {ex.Message}"; }
            });

            RunGpUpdateCommand = new DelegateCommand(async () =>
            {
                IsLoading = true;
                CommandOutput = "Đang chạy gpupdate /force...";
                try { CommandOutput = await _adminToolsService.RunGpUpdateAsync(); }
                finally { IsLoading = false; }
            });

            LoadServicesCommand = new DelegateCommand(async () => await LoadServicesAsync());
            RestartServiceCommand = new DelegateCommand(async () => await RestartSelectedServiceAsync(),
                () => SelectedService != null)
                .ObservesProperty(() => SelectedService);

            LoadProgramsCommand = new DelegateCommand(async () => await LoadProgramsAsync());
            OpenProgramsCommand = new DelegateCommand(() =>
            {
                try { _adminToolsService.OpenTool("appwiz.cpl"); }
                catch { }
            });

            LookupUserCommand = new DelegateCommand(async () => await LookupUserAsync(),
                () => !string.IsNullOrWhiteSpace(AdUsername))
                .ObservesProperty(() => AdUsername);

            LookupComputerCommand = new DelegateCommand(async () => await LookupComputerAsync(),
                () => !string.IsNullOrWhiteSpace(AdComputerName))
                .ObservesProperty(() => AdComputerName);

            AddServerCommand = new DelegateCommand(AddServer,
                () => !string.IsNullOrWhiteSpace(NewServerName) && !string.IsNullOrWhiteSpace(NewServerIp))
                .ObservesProperty(() => NewServerName)
                .ObservesProperty(() => NewServerIp);

            RemoveServerCommand = new DelegateCommand(RemoveServer,
                () => SelectedServer != null)
                .ObservesProperty(() => SelectedServer);

            PingServerCommand = new DelegateCommand(async () => await PingSelectedServerAsync(),
                () => SelectedServer != null)
                .ObservesProperty(() => SelectedServer);

            OpenRdpCommand = new DelegateCommand(() =>
            {
                if (SelectedServer == null) return;
                try { _adminToolsService.OpenRdp(SelectedServer.IpAddress); }
                catch (Exception ex) { CommandOutput = $"Lỗi RDP: {ex.Message}"; }
            }, () => SelectedServer != null).ObservesProperty(() => SelectedServer);

            TestPortCommand = new DelegateCommand(async () => await TestPortAsync(),
                () => SelectedServer != null)
                .ObservesProperty(() => SelectedServer);
            
            AddRevitRouteCommand = new DelegateCommand(async () => await DoAddRevitRouteAsync());
            RemoveRevitRouteCommand = new DelegateCommand(async () => await DoRemoveRevitRouteAsync());
            LoadRoutesCommand = new DelegateCommand(async () => await LoadRoutesAsync());

            // Initialize Helpdesk Commands
            FixPrintSpoolerCommand = new DelegateCommand(async () => await RunFixCommandAsync(
                "Sửa lỗi kẹt lệnh in (Print Spooler)",
                "net stop spooler\ndel /Q /F /S \"%systemroot%\\System32\\Spool\\Printers\\*.*\"\nnet start spooler"
            ));

            FixSharePrinterCommand = new DelegateCommand(async () => await RunFixCommandAsync(
                "Sửa lỗi kết nối máy in LAN (0x0000011b)",
                "reg add \"HKEY_LOCAL_MACHINE\\System\\CurrentControlSet\\Control\\Print\" /v RpcAuthnLevelPrivacyEnabled /t REG_DWORD /d 0 /f\nnet stop spooler\nnet start spooler"
            ));

            FixNetworkCommand = new DelegateCommand(async () => await RunFixCommandAsync(
                "Reset Mạng & DNS",
                "ipconfig /release\nipconfig /renew\nipconfig /flushdns\nnetsh winsock reset\nnetsh int ip reset"
            ));

            RestartExplorerCommand = new DelegateCommand(async () => await RunFixCommandAsync(
                "Khởi động lại Windows Explorer",
                "taskkill /f /im explorer.exe\nstart explorer.exe"
            ));

            FixWinUpdateCommand = new DelegateCommand(async () => await RunFixCommandAsync(
                "Reset Windows Update & Xóa đệm",
                "net stop wuauserv\nnet stop cryptSvc\nnet stop bits\nnet stop msiserver\nif exist \"%windir%\\SoftwareDistribution.bak\" rmdir /s /q \"%windir%\\SoftwareDistribution.bak\"\nren \"%windir%\\SoftwareDistribution\" SoftwareDistribution.bak\nif exist \"%windir%\\System32\\catroot2.bak\" rmdir /s /q \"%windir%\\System32\\catroot2.bak\"\nren \"%windir%\\System32\\catroot2\" catroot2.bak\nnet start wuauserv\nnet start cryptSvc\nnet start bits\nnet start msiserver"
            ));

            FixTimeSyncCommand = new DelegateCommand(async () => await RunFixCommandAsync(
                "Đồng bộ hóa Thời gian (Sửa lỗi HTTPS)",
                "net stop w32time\nw32tm /unregister\nw32tm /register\nnet start w32time\nw32tm /resync /force"
            ));

            FixNetworkDiscoveryCommand = new DelegateCommand(async () => await RunFixCommandAsync(
                "Khắc phục tàng hình trong LAN (Network Discovery)",
                "sc config fdPHost start=auto\nsc config FDResPub start=auto\nsc config Dnscache start=auto\nsc config upnphost start=auto\nnet start fdPHost\nnet start FDResPub\nnet start Dnscache\nnet start upnphost"
            ));

            FixSystemRestoreCommand = new DelegateCommand(async () => await RunFixCommandAsync(
                "Quét & Phục hồi Hệ thống (SFC / DISM)",
                "echo Dang chay SFC Quet loi he thong...\nsfc /scannow\necho Dang chay DISM Phuc hoi anh he thong...\nDISM /Online /Cleanup-Image /RestoreHealth"
            ));

            LoadServerList();

            // Drive Letter commands
            LoadDrivePartitionsCommand = new DelegateCommand(async () => await LoadDrivePartitionsAsync());
            RemoveLetterWhatIfCommand = new DelegateCommand(async () => await RemoveLetterAsync(true),
                () => !string.IsNullOrWhiteSpace(RemoveLetterInput))
                .ObservesProperty(() => RemoveLetterInput);
            RemoveLetterRealCommand = new DelegateCommand(async () => await RemoveLetterAsync(false),
                () => !string.IsNullOrWhiteSpace(RemoveLetterInput))
                .ObservesProperty(() => RemoveLetterInput);
            LoadUnassignedCommand = new DelegateCommand(async () => await LoadUnassignedAsync());
            AssignLetterCommand = new DelegateCommand(async () => await AssignLetterAsync(),
                () => SelectedUnassigned != null && !string.IsNullOrWhiteSpace(AssignLetterInput))
                .ObservesProperty(() => SelectedUnassigned)
                .ObservesProperty(() => AssignLetterInput);
        }

        private async Task LoadServicesAsync()
        {
            IsLoading = true;
            try
            {
                var services = await _adminToolsService.GetServicesAsync();
                _allServices.Clear();
                Services.Clear();
                foreach (var s in services) { _allServices.Add(s); Services.Add(s); }
            }
            finally { IsLoading = false; }
        }

        private async Task RestartSelectedServiceAsync()
        {
            if (SelectedService == null) return;
            IsLoading = true;
            CommandOutput = $"Đang restart service: {SelectedService.DisplayName}...";
            try { CommandOutput = await _adminToolsService.RestartServiceAsync(SelectedService.ServiceName); }
            finally { IsLoading = false; }
        }

        private async Task LoadProgramsAsync()
        {
            IsLoading = true;
            try
            {
                var programs = await _adminToolsService.GetInstalledProgramsAsync();
                _allPrograms.Clear();
                InstalledPrograms.Clear();
                foreach (var p in programs) { _allPrograms.Add(p); InstalledPrograms.Add(p); }
            }
            finally { IsLoading = false; }
        }

        private void FilterServices()
        {
            Services.Clear();
            foreach (var s in _allServices)
                if (string.IsNullOrEmpty(ServiceFilter) ||
                    s.DisplayName.Contains(ServiceFilter, StringComparison.OrdinalIgnoreCase) ||
                    s.ServiceName.Contains(ServiceFilter, StringComparison.OrdinalIgnoreCase))
                    Services.Add(s);
        }

        private void FilterPrograms()
        {
            InstalledPrograms.Clear();
            foreach (var p in _allPrograms)
                if (string.IsNullOrEmpty(ProgramFilter) ||
                    p.Name.Contains(ProgramFilter, StringComparison.OrdinalIgnoreCase) ||
                    p.Publisher.Contains(ProgramFilter, StringComparison.OrdinalIgnoreCase))
                    InstalledPrograms.Add(p);
        }

        private async Task LookupUserAsync()
        {
            IsLoading = true;
            AdUserResult = null;
            AdLookupError = string.Empty;
            try
            {
                var result = await _adminToolsService.LookupAdUserAsync(AdUsername);
                if (result == null) AdLookupError = $"Không tìm thấy user: {AdUsername}";
                else AdUserResult = result;
            }
            catch (Exception ex)
            {
                AdLookupError = ex.Message;
            }
            finally { IsLoading = false; }
        }

        private async Task LookupComputerAsync()
        {
            IsLoading = true;
            AdComputerResult = null;
            AdLookupError = string.Empty;
            try
            {
                var result = await _adminToolsService.LookupAdComputerAsync(AdComputerName);
                if (result == null) AdLookupError = $"Không tìm thấy máy: {AdComputerName}";
                else AdComputerResult = result;
            }
            catch (Exception ex)
            {
                AdLookupError = ex.Message;
            }
            finally { IsLoading = false; }
        }

        private void LoadServerList()
        {
            Servers.Clear();
            foreach (var s in _adminToolsService.GetServerList()) Servers.Add(s);
        }

        private void AddServer()
        {
            var server = new ServerEntryModel
            {
                Name = NewServerName,
                IpAddress = NewServerIp,
                Description = NewServerDesc
            };
            Servers.Add(server);
            _adminToolsService.SaveServerList(Servers.ToList());
            NewServerName = NewServerIp = NewServerDesc = string.Empty;
        }

        private void RemoveServer()
        {
            if (SelectedServer == null) return;
            Servers.Remove(SelectedServer);
            _adminToolsService.SaveServerList(Servers.ToList());
        }

        private async Task PingSelectedServerAsync()
        {
            if (SelectedServer == null) return;
            IsLoading = true;
            try
            {
                var result = await _adminToolsService.PingServerAsync(SelectedServer.IpAddress);
                var reachable = result.Contains("Online");
                
                var index = Servers.IndexOf(SelectedServer);
                if (index >= 0)
                {
                    var updated = new ServerEntryModel
                    {
                        Name = SelectedServer.Name,
                        IpAddress = SelectedServer.IpAddress,
                        Description = SelectedServer.Description,
                        PingResult = result,
                        IsReachable = reachable
                    };
                    Servers[index] = updated;
                    SelectedServer = updated;
                }
            }
            finally { IsLoading = false; }
        }

        private async Task TestPortAsync()
        {
            if (SelectedServer == null || string.IsNullOrWhiteSpace(TestPort)) return;
            IsLoading = true;
            try
            {
                if (int.TryParse(TestPort, out int port))
                {
                    var isOpen = await _adminToolsService.TestTcpPortAsync(SelectedServer.IpAddress, port);
                    var index = Servers.IndexOf(SelectedServer);
                    if (index >= 0)
                    {
                        var updated = new ServerEntryModel
                        {
                            Name = SelectedServer.Name,
                            IpAddress = SelectedServer.IpAddress,
                            Description = SelectedServer.Description,
                            PingResult = isOpen ? $"Port {port}: Mở (Open)" : $"Port {port}: Đóng (Closed)",
                            IsReachable = isOpen
                        };
                        Servers[index] = updated;
                        SelectedServer = updated;
                    }
                }
            }
            finally { IsLoading = false; }
        }

        private async Task DoAddRevitRouteAsync()
        {
            if (string.IsNullOrWhiteSpace(RevitTargetNetwork) || string.IsNullOrWhiteSpace(RevitSubnetMask))
            {
                RouteLog = "Vui lòng nhập đầy đủ Target Network và Subnet Mask.";
                return;
            }

            IsLoading = true;
            RouteLog = $"Đang xử lý thêm Route cho {RevitTargetNetwork}...\n";
            string result = await _adminToolsService.AddRevitRouteAsync(RevitTargetNetwork, RevitSubnetMask);
            RouteLog += result;
            IsLoading = false;
            
            await LoadRoutesAsync();
        }

        private async Task DoRemoveRevitRouteAsync()
        {
            if (string.IsNullOrWhiteSpace(RevitTargetNetwork))
            {
                RouteLog = "Vui lòng nhập Target Network cần xóa.";
                return;
            }

            IsLoading = true;
            RouteLog = $"Đang xử lý xóa Route cho {RevitTargetNetwork}...\n";
            string result = await _adminToolsService.RemoveRevitRouteAsync(RevitTargetNetwork);
            RouteLog += result;
            IsLoading = false;

            await LoadRoutesAsync();
        }

        private async Task LoadRoutesAsync()
        {
            IsLoading = true;
            try
            {
                var routes = await _adminToolsService.GetActiveRoutesAsync();
                RouteList.Clear();
                foreach (var r in routes) RouteList.Add(r);
                RouteLog = $"Đã tải {RouteList.Count} định tuyến.\n";
            }
            catch (Exception ex)
            {
                RouteLog = $"Lỗi tải định tuyến: {ex.Message}";
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task RunFixCommandAsync(string fixName, string commandScript)
        {
            IsLoading = true;
            CommandOutput = $"Đang thực thi công cụ: {fixName}...\n";
            try
            {
                string tempBat = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "autofix_helpdesk.bat");
                System.IO.File.WriteAllText(tempBat, commandScript);

                var psi = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = tempBat,
                    Verb = "runas",
                    UseShellExecute = true,
                    WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                };

                using var process = System.Diagnostics.Process.Start(psi);
                if (process != null)
                {
                    await process.WaitForExitAsync();
                    CommandOutput += $"\n[Thành công] Đã xử lý xong: {fixName}.\nVui lòng kiểm tra lại sự cố đang gặp.";
                    MessageBox.Show($"Đã xử lý tự động xong: {fixName}!\n\n(Nếu sự cố vẫn còn, bạn có thể thử Khởi động lại máy tính)", "Hoàn tất Sửa lỗi", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                CommandOutput += $"\n[Lỗi] Không thể thực thi: {ex.Message}";
                MessageBox.Show($"Lỗi thực thi lệnh sửa chữa:\n{ex.Message}\n\nBạn hãy chắc chắn mình đã cấp quyền Administrator khi có bảng thông báo hiện lên (Bấm Yes).", "Lỗi Phân Quyền", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        // ---- Drive Letter Methods ----
        private async Task LoadDrivePartitionsAsync()
        {
            IsLoading = true;
            try
            {
                var partitions = await _adminToolsService.GetPartitionsWithLetterAsync();
                DrivePartitions.Clear();
                foreach (var p in partitions) DrivePartitions.Add(p);
            }
            finally { IsLoading = false; }
        }

        private async Task RemoveLetterAsync(bool whatIfMode)
        {
            IsLoading = true;
            DriveLetterResult = whatIfMode ? "Đang mô phỏng..." : "Đang gỡ drive letter...";
            try
            {
                DriveLetterResult = await _adminToolsService.RemoveDriveLetterAsync(RemoveLetterInput, whatIfMode);
                if (!whatIfMode) await LoadDrivePartitionsAsync();
            }
            finally { IsLoading = false; }
        }

        private async Task LoadUnassignedAsync()
        {
            IsLoading = true;
            try
            {
                var partitions = await _adminToolsService.GetUnassignedPartitionsAsync();
                UnassignedPartitions.Clear();
                foreach (var p in partitions) UnassignedPartitions.Add(p);
            }
            finally { IsLoading = false; }
        }

        private async Task AssignLetterAsync()
        {
            if (SelectedUnassigned == null) return;
            IsLoading = true;
            DriveLetterResult = "Đang gán lại drive letter...";
            try
            {
                DriveLetterResult = await _adminToolsService.AssignDriveLetterAsync(
                    SelectedUnassigned.DiskNumber, SelectedUnassigned.PartitionNumber, AssignLetterInput);
                await LoadUnassignedAsync();
                await LoadDrivePartitionsAsync();
            }
            finally { IsLoading = false; }
        }
    }
}
