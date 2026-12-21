using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Windows;
using HoangPhucITToolkit.Views;


namespace HoangPhucITToolkit.ViewModels
{
    public class AdminToolsViewModel : BindableBase
    {
        private readonly IAdminToolsService _adminToolsService;
        private readonly IPreviewFixService _previewFixService;
        private readonly ICopyCutService _copyCutService;
        private readonly IUsbStorageControlService _usbStorageControlService;
        private readonly ISmbShareUnlockService _smbShareUnlockService;
        private CancellationTokenSource? _profileSizeScanCancellation;

        private bool _isLoading;
        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }

        private string _commandOutput = string.Empty;
        public string CommandOutput { get => _commandOutput; set => SetProperty(ref _commandOutput, value); }

        private string _usbStorageStatus = "Chưa kiểm tra trạng thái USB.";
        public string UsbStorageStatus { get => _usbStorageStatus; set => SetProperty(ref _usbStorageStatus, value); }

        private string _sleepModeStatus = "Đang kiểm tra trạng thái Sleep...";
        public string SleepModeStatus { get => _sleepModeStatus; set => SetProperty(ref _sleepModeStatus, value); }

        private string _aiAgentPolicyStatus = "Đang kiểm tra trạng thái Policy AI Agent...";
        public string AiAgentPolicyStatus { get => _aiAgentPolicyStatus; set => SetProperty(ref _aiAgentPolicyStatus, value); }

        private string _copyCutStatus = "Đang kiểm tra trạng thái HP-CopyCut...";
        public string CopyCutStatus { get => _copyCutStatus; set => SetProperty(ref _copyCutStatus, value); }

        // === Local PC ===
        public ObservableCollection<ServiceItemModel> Services { get; } = new();
        public ObservableCollection<InstalledProgramModel> InstalledPrograms { get; } = new();
        public ObservableCollection<UserProfileModel> UserProfiles { get; } = new();
        public ObservableCollection<LocalUserAccountModel> LocalUserAccounts { get; } = new();

        private UserProfileModel? _selectedUserProfile;
        public UserProfileModel? SelectedUserProfile
        {
            get => _selectedUserProfile;
            set => SetProperty(ref _selectedUserProfile, value);
        }

        private LocalUserAccountModel? _selectedLocalUserAccount;
        public LocalUserAccountModel? SelectedLocalUserAccount
        {
            get => _selectedLocalUserAccount;
            set => SetProperty(ref _selectedLocalUserAccount, value);
        }

        private string _userProfileStatus = string.Empty;
        public string UserProfileStatus { get => _userProfileStatus; set => SetProperty(ref _userProfileStatus, value); }

        private string _localAccountStatus = string.Empty;
        public string LocalAccountStatus { get => _localAccountStatus; set => SetProperty(ref _localAccountStatus, value); }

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
        public DelegateCommand BlockUsbStorageCommand { get; }
        public DelegateCommand UnblockUsbStorageCommand { get; }
        public DelegateCommand DisableSleepModeCommand { get; }
        public DelegateCommand RestoreDefaultSleepModeCommand { get; }
        public DelegateCommand RefreshSleepModeStatusCommand { get; }
        public DelegateCommand LoadServicesCommand { get; }
        public DelegateCommand RestartServiceCommand { get; }
        public DelegateCommand LoadProgramsCommand { get; }
        public DelegateCommand OpenProgramsCommand { get; }
        public DelegateCommand LoadUserProfilesCommand { get; }
        public DelegateCommand DeleteUserProfileCommand { get; }
        public DelegateCommand LoadLocalUserAccountsCommand { get; }
        public DelegateCommand ResetLocalUserPasswordCommand { get; }
        public DelegateCommand EnableLocalUserAccountCommand { get; }
        public DelegateCommand DisableLocalUserAccountCommand { get; }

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
        // Commands - Preview Pane & Unblock
        public DelegateCommand QuickUnblockDownloadsCommand { get; }
        public DelegateCommand BrowseAndUnblockFolderCommand { get; }
        public DelegateCommand InstallContextMenuCommand { get; }
        public DelegateCommand UninstallContextMenuCommand { get; }
        public DelegateCommand ExportFixToolCommand { get; }

        // Commands - HostMonitor & VM
        public DelegateCommand OpenHostMonitorWebCommand { get; }
        public DelegateCommand FixHostLocalCommand { get; }
        public DelegateCommand CreateDnsRecordCommand { get; }
        public DelegateCommand GrantQuserVmCommand { get; }

        // Commands - HP-Navigator
        public DelegateCommand OpenNavigatorWebCommand { get; }
        public DelegateCommand SetupNavigatorClientCommand { get; }
        public DelegateCommand ExportNavigatorToolCommand { get; }

        // Commands - SMB & Port 445 Unlock
        public DelegateCommand FixSmbShareLocalCommand { get; }
        public DelegateCommand OpenSmbUnlockWindowCommand { get; }
        public DelegateCommand ExportSmbFixScriptCommand { get; }
        public DelegateCommand CopySmbQuickCommand { get; }
        public DelegateCommand OpenHpDriveOpenerCommand { get; }

        // Commands - AI Agent Extension / Policy IT Setup Mode
        public DelegateCommand UnlockAiAgentExtensionCommand { get; }
        public DelegateCommand DisableHardAiPolicyCommand { get; }
        public DelegateCommand LockAiAgentExtensionCommand { get; }
        public DelegateCommand RefreshAiAgentPolicyStatusCommand { get; }
        public DelegateCommand UnlockUltraViewerCommand { get; }

        // Commands - HP-CopyCut (CDE: Chép đến / Di chuyển đến)
        public DelegateCommand InstallCopyCutCommand { get; }
        public DelegateCommand UninstallCopyCutCommand { get; }
        public DelegateCommand RefreshCopyCutStatusCommand { get; }
        public DelegateCommand ViewCopyCutLogCommand { get; }
        public DelegateCommand ClearCopyCutRecentCommand { get; }
        public DelegateCommand OpenCopyCutDataFolderCommand { get; }
        public DelegateCommand ExportCopyCutInstallerCommand { get; }

        public AdminToolsViewModel(
            IAdminToolsService adminToolsService,
            IPreviewFixService previewFixService,
            ICopyCutService copyCutService,
            IUsbStorageControlService usbStorageControlService,
            ISmbShareUnlockService smbShareUnlockService)
        {
            _adminToolsService = adminToolsService;
            _previewFixService = previewFixService;
            _copyCutService = copyCutService;
            _usbStorageControlService = usbStorageControlService;
            _smbShareUnlockService = smbShareUnlockService;

            try
            {
                UsbStorageStatus = _usbStorageControlService.GetUsbStorageStatus();
            }
            catch (Exception ex)
            {
                UsbStorageStatus = $"Không thể đọc trạng thái USB: {ex.Message}";
            }

            RefreshAiAgentPolicyStatus();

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

            BlockUsbStorageCommand = new DelegateCommand(async () =>
                {
                    var confirmation = MessageBox.Show(
                        "Ổ USB lưu trữ đang sử dụng sẽ bị ngắt ngay. Hãy lưu công việc và đóng các tệp đang mở trên ổ USB trước khi tiếp tục.\n\nUSB mới sẽ bị policy chặn sau lần khởi động lại Windows kế tiếp. Tiếp tục?",
                        "Xác nhận chặn USB lưu trữ",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);
                    if (confirmation == MessageBoxResult.Yes)
                        await SetUsbStorageBlockedAsync(true);
                },
                () => !IsLoading)
                .ObservesProperty(() => IsLoading);
            UnblockUsbStorageCommand = new DelegateCommand(async () => await SetUsbStorageBlockedAsync(false),
                    () => !IsLoading)
                .ObservesProperty(() => IsLoading);

            DisableSleepModeCommand = new DelegateCommand(async () => await DisableSleepModeAsync(),
                    () => !IsLoading)
                .ObservesProperty(() => IsLoading);
            RestoreDefaultSleepModeCommand = new DelegateCommand(async () => await RestoreDefaultSleepModeAsync(),
                    () => !IsLoading)
                .ObservesProperty(() => IsLoading);
            RefreshSleepModeStatusCommand = new DelegateCommand(async () => await RefreshSleepModeStatusAsync(),
                    () => !IsLoading)
                .ObservesProperty(() => IsLoading);
            _ = RefreshSleepModeStatusAsync();

            LoadServicesCommand = new DelegateCommand(async () => await LoadServicesAsync());
            RestartServiceCommand = new DelegateCommand(async () => await RestartSelectedServiceAsync(),
                () => SelectedService != null)
                .ObservesProperty(() => SelectedService);

            LoadProgramsCommand = new DelegateCommand(async () => await LoadProgramsAsync());
            LoadUserProfilesCommand = new DelegateCommand(async () => await LoadUserProfilesAsync(),
                    () => !IsLoading)
                .ObservesProperty(() => IsLoading);
            DeleteUserProfileCommand = new DelegateCommand(async () => await DeleteSelectedUserProfileAsync(),
                    () => !IsLoading && SelectedUserProfile?.IsDeletable == true)
                .ObservesProperty(() => IsLoading)
                .ObservesProperty(() => SelectedUserProfile);
            LoadLocalUserAccountsCommand = new DelegateCommand(async () => await LoadLocalUserAccountsAsync(),
                    () => !IsLoading)
                .ObservesProperty(() => IsLoading);
            ResetLocalUserPasswordCommand = new DelegateCommand(async () => await ResetSelectedLocalUserPasswordAsync(),
                    () => !IsLoading && SelectedLocalUserAccount != null)
                .ObservesProperty(() => IsLoading)
                .ObservesProperty(() => SelectedLocalUserAccount);
            EnableLocalUserAccountCommand = new DelegateCommand(async () => await SetSelectedLocalUserAccountEnabledAsync(true),
                    () => !IsLoading && SelectedLocalUserAccount?.IsDisabled == true)
                .ObservesProperty(() => IsLoading)
                .ObservesProperty(() => SelectedLocalUserAccount);
            DisableLocalUserAccountCommand = new DelegateCommand(async () => await SetSelectedLocalUserAccountEnabledAsync(false),
                    () => !IsLoading && SelectedLocalUserAccount?.IsDisabled == false)
                .ObservesProperty(() => IsLoading)
                .ObservesProperty(() => SelectedLocalUserAccount);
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

            // SMB & Port 445 Helpdesk Commands
            FixSmbShareLocalCommand = new DelegateCommand(async () =>
            {
                IsLoading = true;
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang thực hiện mở khóa File Sharing & Cổng 445 (SMB) trên máy này...\n";
                try
                {
                    var progress = new Progress<string>(msg => CommandOutput += msg);
                    await _smbShareUnlockService.UnlockLocalSmbShareAsync(progress);
                    MessageBox.Show(
                        "Đã hoàn tất mở khóa File Sharing, Cổng 445 (SMB) và ổ đĩa C$, D$!\n\nBạn có thể mở HP Drive Opener để quét lại các ổ đĩa.",
                        "Hoàn tất Mở khóa Port 445",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    CommandOutput += $"[LỖI] {ex.Message}\n";
                    MessageBox.Show($"Lỗi mở khóa: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsLoading = false;
                }
            });

            OpenSmbUnlockWindowCommand = new DelegateCommand(() =>
            {
                try
                {
                    var vm = new SmbShareUnlockViewModel(_smbShareUnlockService);
                    var dialog = new SmbShareUnlockWindow(vm)
                    {
                        Owner = Application.Current?.MainWindow
                    };
                    dialog.ShowDialog();
                }
                catch (Exception ex)
                {
                    CommandOutput += $"[LỖI MỞ CỬA SỔ] {ex.Message}\n";
                    MessageBox.Show($"Lỗi mở cửa sổ: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            });

            ExportSmbFixScriptCommand = new DelegateCommand(async () =>
            {
                var res = await _smbShareUnlockService.ExportFixScriptAsync();
                if (res.Success)
                {
                    CommandOutput += $"[{DateTime.Now:HH:mm:ss}] {res.Message}\n";
                    var ask = MessageBox.Show(
                        $"{res.Message}\n\nBạn có muốn mở thư mục chứa file script ngay bây giờ không?",
                        "Xuất Script Sửa Lỗi Thành Công",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Information);

                    if (ask == MessageBoxResult.Yes)
                    {
                        try
                        {
                            Process.Start(new ProcessStartInfo
                            {
                                FileName = "explorer.exe",
                                Arguments = $"/select,\"{res.Path}\"",
                                UseShellExecute = true
                            });
                        }
                        catch { }
                    }
                }
                else
                {
                    MessageBox.Show(res.Message, "Lỗi xuất file", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            });

            CopySmbQuickCommand = new DelegateCommand(() =>
            {
                try
                {
                    string cmd = _smbShareUnlockService.GetQuickPowerShellCommand();
                    Clipboard.SetText(cmd);
                    CommandOutput += $"[{DateTime.Now:HH:mm:ss}] Đã sao chép lệnh PowerShell mở khóa 1-dòng vào Clipboard!\n";
                    MessageBox.Show(
                        "Đã sao chép lệnh PowerShell mở khóa 1-dòng vào Clipboard!\n\n" +
                        "Dán vào Run (Win + R) hoặc PowerShell trên máy đích (qua UltraViewer/TeamViewer) để mở khóa tức thì.",
                        "Đã sao chép",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Lỗi sao chép: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            });

            OpenHpDriveOpenerCommand = new DelegateCommand(() =>
            {
                string[] possiblePaths = new[]
                {
                    @"C:\Users\HP\Desktop\TEST antigravity\01_Projects\HP-DriveOpener\HP-DriveOpener.exe",
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "HP-DriveOpener.exe"),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\..\..\HP-DriveOpener\HP-DriveOpener.exe")
                };

                foreach (var path in possiblePaths)
                {
                    if (File.Exists(path))
                    {
                        try
                        {
                            Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
                            CommandOutput += $"[{DateTime.Now:HH:mm:ss}] Đã mở HP Drive Opener ({path})\n";
                            return;
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show($"Không thể mở HP Drive Opener: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                            return;
                        }
                    }
                }

                MessageBox.Show("Không tìm thấy tệp HP-DriveOpener.exe trên máy tính.", "Thông báo", MessageBoxButton.OK, MessageBoxImage.Warning);
            });

            RefreshAiAgentPolicyStatusCommand = new DelegateCommand(RefreshAiAgentPolicyStatus);

            UnlockAiAgentExtensionCommand = new DelegateCommand(async () =>
            {
                IsLoading = true;
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang mở khóa quyền cài đặt Extension, Skill & MCP...\n";
                try
                {
                    string script = @"
$ErrorActionPreference = 'SilentlyContinue'
$vsPol = 'HKLM:\SOFTWARE\Policies\Microsoft\VSCode'
if (-not (Test-Path $vsPol)) { New-Item -Path $vsPol -Force | Out-Null }
Set-ItemProperty -Path $vsPol -Name 'AllowedExtensions' -Value '{""*"":false,""ms-vscode.*"":true,""ms-python.*"":true,""ms-dotnettools.*"":true}' -Type String
$cKey = 'HKLM:\SOFTWARE\Policies\Claude'
if (-not (Test-Path $cKey)) { New-Item -Path $cKey -Force | Out-Null }
Set-ItemProperty -Path $cKey -Name 'isClaudeCodeForDesktopEnabled' -Value 1 -Type DWord
Set-ItemProperty -Path $cKey -Name 'isDesktopExtensionEnabled' -Value 1 -Type DWord
Set-ItemProperty -Path $cKey -Name 'isDesktopExtensionDirectoryEnabled' -Value 1 -Type DWord
Set-ItemProperty -Path $cKey -Name 'isLocalDevMcpEnabled' -Value 1 -Type DWord

$excluded = @('Public', 'Default', 'Default User', 'All Users')
Get-ChildItem -Path 'C:\Users' -Directory | Where-Object { $excluded -notcontains $_.Name -and (Test-Path ""$($_.FullName)\NTUSER.DAT"") } | ForEach-Object {
    $r = $_.FullName
    foreach ($d in @('.gemini\config\skills','.gemini\config\plugins','.agents\skills','.claude\skills','.claude\plugins','.claude\commands','.claude\agents','.antigravity\extensions','.antigravity-ide\extensions','.vscode\extensions')) {
        $p = Join-Path $r $d
        if (Test-Path $p) { icacls $p /grant 'Users:(OI)(CI)M' /Q | Out-Null }
    }
    $mcp = Join-Path $r '.gemini\config\mcp_config.json'
    if (Test-Path $mcp) { icacls $mcp /grant 'Users:M' /Q | Out-Null }
}
Write-Output '[OK] Da mo khoa cai dat Skill, Extension va MCP thanh cong!'";
                    string output = await RunEncodedPowerShellAsync(script);
                    CommandOutput += output + "\n";
                    RefreshAiAgentPolicyStatus();
                    MessageBox.Show(
                        "Đã MỞ KHÓA quyền cài đặt Extension, Skill và MCP thành công!",
                        "Hoàn tất Mở khóa",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    CommandOutput += $"[LỖI] {ex.Message}\n";
                    MessageBox.Show($"Lỗi mở khóa Policy AI: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsLoading = false;
                }
            });

            DisableHardAiPolicyCommand = new DelegateCommand(async () =>
            {
                var confirm = MessageBox.Show(
                    "Thao tác này sẽ GỠ TẠM THỜI toàn bộ Policy AI Agent (CLAUDE.md, managed-settings.json, hoangphuc-policy.md, GEMINI.md, chặn IDE/CLI/Web AI) và mở Cowork/MCP/Extension trên máy này để IT sử dụng Full quyền.\n\n(Không ảnh hưởng UltraViewer, Remote Access hay phân quyền Server).\n\nBạn có chắc chắn muốn gỡ Policy AI trên máy này không?",
                    "Xác nhận Gỡ Policy AI (Full IT)",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);
                if (confirm != MessageBoxResult.Yes) return;

                IsLoading = true;
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang gỡ tạm thời toàn bộ Policy cứng AI Agent trên máy này...\n";
                try
                {
                    string script = @"
$ErrorActionPreference = 'SilentlyContinue'
$cKey = 'HKLM:\SOFTWARE\Policies\Claude'
if (-not (Test-Path $cKey)) { New-Item -Path $cKey -Force | Out-Null }
Set-ItemProperty -Path $cKey -Name 'isClaudeCodeForDesktopEnabled' -Value 1 -Type DWord
Set-ItemProperty -Path $cKey -Name 'isDesktopExtensionEnabled' -Value 1 -Type DWord
Set-ItemProperty -Path $cKey -Name 'isDesktopExtensionDirectoryEnabled' -Value 1 -Type DWord
Set-ItemProperty -Path $cKey -Name 'secureVmFeaturesEnabled' -Value 1 -Type DWord
Set-ItemProperty -Path $cKey -Name 'isLocalDevMcpEnabled' -Value 1 -Type DWord
$vsPol = 'HKLM:\SOFTWARE\Policies\Microsoft\VSCode'
if (-not (Test-Path $vsPol)) { New-Item -Path $vsPol -Force | Out-Null }
Set-ItemProperty -Path $vsPol -Name 'AllowedExtensions' -Value '{""*"":false,""ms-vscode.*"":true,""ms-python.*"":true,""ms-dotnettools.*"":true}' -Type String

$claudeDir = 'C:\Program Files\ClaudeCode'
if (Test-Path $claudeDir) {
    icacls $claudeDir /grant 'Administrators:(OI)(CI)F' /Q | Out-Null
    foreach ($f in @('CLAUDE.md','managed-settings.json')) {
        $fp = Join-Path $claudeDir $f
        if (Test-Path $fp) { Move-Item -Path $fp -Destination ""$fp.bak"" -Force }
    }
}

$excluded = @('Public', 'Default', 'Default User', 'All Users')
Get-ChildItem -Path 'C:\Users' -Directory | Where-Object { $excluded -notcontains $_.Name -and (Test-Path ""$($_.FullName)\NTUSER.DAT"") } | ForEach-Object {
    $r = $_.FullName
    $rulesDir = Join-Path $r '.gemini\config\rules'
    if (Test-Path $rulesDir) {
        icacls $rulesDir /grant 'Administrators:(OI)(CI)F' 'Users:(OI)(CI)M' /Q | Out-Null
        $pol = Join-Path $rulesDir 'hoangphuc-policy.md'
        if (Test-Path $pol) { attrib -R -H -S $pol; Move-Item -Path $pol -Destination ""$pol.bak"" -Force }
    }
    $gmd = Join-Path $r '.gemini\GEMINI.md'
    if (Test-Path $gmd) {
        icacls $gmd /grant 'Administrators:F' 'Users:M' /Q | Out-Null
        attrib -R -H -S $gmd
        Move-Item -Path $gmd -Destination ""$gmd.bak"" -Force
    }
    foreach ($openDir in @('.gemini\config\skills','.agents\skills','.claude\skills','.antigravity\extensions','.antigravity-ide\extensions','.vscode\extensions','.antigravity','.antigravity-ide','.cursor','.windsurf','.gemini','.codex','.copilot','.codeium','.ollama','.lmstudio')) {
        $op = Join-Path $r $openDir
        if (Test-Path $op) { icacls $op /grant 'Users:(OI)(CI)M' /Q | Out-Null }
    }
}

# Go tam lop chan AI Agent khac (IFEO, DisallowRun, SRP HP-Chan-AI-Agent-Khac, URLBlocklist AI)
$ifeoBase = 'HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion\Image File Execution Options'
foreach ($exe in @('Antigravity.exe','Antigravity IDE.exe','agy-desktop-helper.exe','agy-desktop-rtc.exe','Cursor.exe','Windsurf.exe','Trae.exe','Kiro.exe','Zed.exe','Void.exe','PearAI.exe','Aide.exe','Gemini.exe','GeminiAppLauncher.exe','copilotapp.exe','copilotapphost.exe','CopilotComputerUse.exe','ChatGPT.exe','Perplexity.exe','Poe.exe','DeepSeek.exe','Grok.exe','Cherry Studio.exe','Jan.exe','ollama.exe','ollama app.exe','LM Studio.exe','gpt4all.exe','koboldcpp.exe','llama-server.exe','llama-cli.exe','opencode.exe','aider.exe','goose.exe','amp.exe')) {
    $k = Join-Path $ifeoBase $exe
    if (Test-Path $k) { Remove-ItemProperty -Path $k -Name 'Debugger' -ErrorAction SilentlyContinue }
}
$expPol = 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\Explorer'
if (Test-Path $expPol) { Set-ItemProperty -Path $expPol -Name 'DisallowRun' -Value 0 -Type DWord -ErrorAction SilentlyContinue }
$srpPaths = 'HKLM:\SOFTWARE\Policies\Microsoft\Windows\Safer\CodeIdentifiers\0\Paths'
if (Test-Path $srpPaths) {
    Get-ChildItem $srpPaths -ErrorAction SilentlyContinue | Where-Object {
        (Get-ItemPropertyValue -Path $_.PSPath -Name 'Description' -ErrorAction SilentlyContinue) -eq 'HP-Chan-AI-Agent-Khac'
    } | ForEach-Object { Remove-Item -Path $_.PSPath -Recurse -Force -ErrorAction SilentlyContinue }
}
$aiUrls = @('cursor.com','windsurf.com','codeium.com','trae.ai','kiro.dev','antigravity.google','opencode.ai','aider.chat','ollama.com','lmstudio.ai','jan.ai','cline.bot','roocode.com','continue.dev','chatgpt.com','chat.openai.com','gemini.google.com','aistudio.google.com','notebooklm.google.com','copilot.microsoft.com','chat.deepseek.com','grok.com','x.ai','perplexity.ai','poe.com','chat.qwen.ai','kimi.ai','kimi.moonshot.cn','chat.mistral.ai','huggingface.co/chat','character.ai')
foreach ($br in @('HKLM:\SOFTWARE\Policies\Google\Chrome\URLBlocklist','HKLM:\SOFTWARE\Policies\Microsoft\Edge\URLBlocklist','HKLM:\SOFTWARE\Policies\CocCoc\Browser\URLBlocklist')) {
    if (Test-Path $br) {
        (Get-Item $br).Property | ForEach-Object {
            $v = [string](Get-ItemPropertyValue -Path $br -Name $_ -ErrorAction SilentlyContinue)
            if ($aiUrls -contains $v) { Remove-ItemProperty -Path $br -Name $_ -ErrorAction SilentlyContinue }
        }
    }
}
Write-Output '[OK] Da go tam thoi Policy cung! Hay tat han Claude Desktop / IDE va mo lai de dung Full quyen.'";
                    string output = await RunEncodedPowerShellAsync(script);
                    CommandOutput += output + "\n";
                    RefreshAiAgentPolicyStatus();
                    MessageBox.Show(
                        "Đã GỠ TẠM THỜI toàn bộ Policy AI Agent trên máy này!\n\nHãy thoát hẳn Claude Desktop / IDE rồi mở lại để dùng Full quyền. Khi cần áp lại, bấm 'Khóa lại Policy AI'.",
                        "Đã gỡ Policy AI",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    CommandOutput += $"[LỖI] {ex.Message}\n";
                    MessageBox.Show($"Lỗi gỡ Policy cứng: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsLoading = false;
                }
            });

            UnlockUltraViewerCommand = new DelegateCommand(async () =>
            {
                var confirm = MessageBox.Show(
                    "Thao tác này sẽ MỞ KHÓA TẠM THỜI UltraViewer trên máy này (gỡ rule SRP chặn UltraViewer, gỡ chặn ultraviewer.net trên trình duyệt và bật lại dịch vụ UltraView nếu có).\n\nLưu ý: Nếu máy chưa nằm trong nhóm AD 'HP-May-Giu-UltraViewer', GPO sẽ áp lại khi khởi động lại máy.\n\nBạn có muốn tiếp tục không?",
                    "Mở khóa UltraViewer (IT)",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);
                if (confirm != MessageBoxResult.Yes) return;

                IsLoading = true;
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang mở khóa tạm thời UltraViewer trên máy này...\n";
                try
                {
                    string script = @"
$ErrorActionPreference = 'SilentlyContinue'
$countSrp = 0
foreach ($sub in @('0\Paths','0\Hashes')) {
    $srpKey = ""HKLM:\SOFTWARE\Policies\Microsoft\Windows\Safer\CodeIdentifiers\$sub""
    if (Test-Path $srpKey) {
        Get-ChildItem $srpKey | ForEach-Object {
            $itemData = [string](Get-ItemPropertyValue -Path $_.PSPath -Name 'ItemData' -ErrorAction SilentlyContinue)
            $desc = [string](Get-ItemPropertyValue -Path $_.PSPath -Name 'Description' -ErrorAction SilentlyContinue)
            if ($itemData -match '(?i)ultraview' -or $desc -match '(?i)ultraview') {
                $relPath = $_.PSPath -replace '^Microsoft\.PowerShell\.Core\\Registry::HKEY_LOCAL_MACHINE\\', ''
                $parentPath = Split-Path $relPath -Parent
                $childName = Split-Path $relPath -Leaf
                $pk = [Microsoft.Win32.Registry]::LocalMachine.OpenSubKey($parentPath, $true)
                if ($pk) { $pk.DeleteSubKeyTree($childName, $false); $pk.Close(); $countSrp++ }
            }
        }
    }
}
$countUrl = 0
foreach ($br in @('HKLM:\SOFTWARE\Policies\Google\Chrome\URLBlocklist','HKLM:\SOFTWARE\Policies\Microsoft\Edge\URLBlocklist','HKLM:\SOFTWARE\Policies\CocCoc\Browser\URLBlocklist')) {
    if (Test-Path $br) {
        (Get-Item $br).Property | ForEach-Object {
            $v = [string](Get-ItemPropertyValue -Path $br -Name $_ -ErrorAction SilentlyContinue)
            if ($v -match '(?i)ultraviewer\.net') {
                Remove-ItemProperty -Path $br -Name $_ -ErrorAction SilentlyContinue
                $countUrl++
            }
        }
    }
}
$countSvc = 0
Get-Service | Where-Object { $_.Name -match '(?i)ultraview' -or $_.DisplayName -match '(?i)ultraview' } | ForEach-Object {
    Set-Service -Name $_.Name -StartupType Automatic -ErrorAction SilentlyContinue
    Start-Service -Name $_.Name -ErrorAction SilentlyContinue
    $countSvc++
}
Write-Output ""[OK] Da mo khoa UltraViewer (SRP=$countSrp, URL=$countUrl, Service=$countSvc).""";
                    string output = await RunEncodedPowerShellAsync(script);
                    CommandOutput += output + "\n";
                    MessageBox.Show(
                        "Đã MỞ KHÓA tạm thời UltraViewer trên máy này!\n\nNếu máy chưa có sẵn bộ cài UltraViewer (do GPO đã gỡ), IT có thể cài đặt lại để sử dụng. Lưu ý: nếu máy không thuộc nhóm AD 'HP-May-Giu-UltraViewer', GPO sẽ áp lại khi Restart.",
                        "Đã mở khóa UltraViewer",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    CommandOutput += $"[LỖI] {ex.Message}\n";
                    MessageBox.Show($"Lỗi mở khóa UltraViewer: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsLoading = false;
                }
            });

            LockAiAgentExtensionCommand = new DelegateCommand(async () =>
            {
                IsLoading = true;
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang áp Policy chuẩn (khóa Rules/Cowork/MCP, giữ mở Skill & Extension)...\n";
                try
                {
                    string script = @"
$ErrorActionPreference = 'SilentlyContinue'
$cKey = 'HKLM:\SOFTWARE\Policies\Claude'
if (-not (Test-Path $cKey)) { New-Item -Path $cKey -Force | Out-Null }
Set-ItemProperty -Path $cKey -Name 'isClaudeCodeForDesktopEnabled' -Value 1 -Type DWord
Set-ItemProperty -Path $cKey -Name 'isDesktopExtensionEnabled' -Value 1 -Type DWord
Set-ItemProperty -Path $cKey -Name 'isDesktopExtensionDirectoryEnabled' -Value 1 -Type DWord
Set-ItemProperty -Path $cKey -Name 'secureVmFeaturesEnabled' -Value 0 -Type DWord
Set-ItemProperty -Path $cKey -Name 'isLocalDevMcpEnabled' -Value 0 -Type DWord

$vsPol = 'HKLM:\SOFTWARE\Policies\Microsoft\VSCode'
if (-not (Test-Path $vsPol)) { New-Item -Path $vsPol -Force | Out-Null }
Set-ItemProperty -Path $vsPol -Name 'AllowedExtensions' -Value '{""*"":false,""ms-vscode.*"":true,""ms-python.*"":true,""ms-dotnettools.*"":true}' -Type String

$dcDir = '\\hoangphuc.bd\NETLOGON\GPO_AI_Agent_Policy'
$localDir = 'c:\Users\HP\Desktop\TEST antigravity\01_Projects\HoangPhucITToolkit\GPO_AI_Agent_Policy'
$srcDir = if (Test-Path ""$dcDir\hoangphuc-policy.md"") { $dcDir } elseif (Test-Path ""$localDir\hoangphuc-policy.md"") { $localDir } else { $null }

$claudeDir = 'C:\Program Files\ClaudeCode'
if (-not (Test-Path $claudeDir)) { New-Item -Path $claudeDir -ItemType Directory -Force | Out-Null }
icacls $claudeDir /grant 'SYSTEM:(OI)(CI)F' 'Administrators:(OI)(CI)F' /Q | Out-Null
if ($srcDir) {
    Copy-Item ""$srcDir\hoangphuc-policy.md"" ""$claudeDir\CLAUDE.md"" -Force
    if (Test-Path ""$srcDir\managed-settings.json"") {
        Copy-Item ""$srcDir\managed-settings.json"" ""$claudeDir\managed-settings.json"" -Force
    }
} else {
    foreach ($f in @('CLAUDE.md','managed-settings.json')) {
        $fp = Join-Path $claudeDir $f
        if ((-not (Test-Path $fp)) -and (Test-Path ""$fp.bak"")) { Move-Item -Path ""$fp.bak"" -Destination $fp -Force }
    }
}
icacls $claudeDir /setowner 'Administrators' /T /Q | Out-Null
icacls $claudeDir /inheritance:r /grant:r 'SYSTEM:(OI)(CI)F' 'Administrators:(OI)(CI)F' 'Users:(OI)(CI)RX' /Q | Out-Null

$excluded = @('Public', 'Default', 'Default User', 'All Users')
Get-ChildItem -Path 'C:\Users' -Directory | Where-Object { $excluded -notcontains $_.Name -and (Test-Path ""$($_.FullName)\NTUSER.DAT"") } | ForEach-Object {
    $r = $_.FullName
    $rulesDir = Join-Path $r '.gemini\config\rules'
    if (-not (Test-Path $rulesDir)) { New-Item -Path $rulesDir -ItemType Directory -Force | Out-Null }
    icacls $rulesDir /grant 'Administrators:(OI)(CI)F' /Q | Out-Null
    $pol = Join-Path $rulesDir 'hoangphuc-policy.md'
    if ($srcDir) {
        if (Test-Path $pol) { attrib -R -H -S $pol }
        Copy-Item ""$srcDir\hoangphuc-policy.md"" $pol -Force
    } elseif ((-not (Test-Path $pol)) -and (Test-Path ""$pol.bak"")) {
        Move-Item -Path ""$pol.bak"" -Destination $pol -Force
    }
    icacls $rulesDir /setowner 'Administrators' /T /Q | Out-Null
    icacls $rulesDir /inheritance:r /grant:r 'SYSTEM:(OI)(CI)F' 'Administrators:(OI)(CI)F' 'Users:(OI)(CI)RX' /Q | Out-Null

    $gmd = Join-Path $r '.gemini\GEMINI.md'
    if ($srcDir) {
        if (Test-Path $gmd) { icacls $gmd /grant 'Administrators:F' /Q | Out-Null; attrib -R -H -S $gmd }
        Copy-Item ""$srcDir\hoangphuc-policy.md"" $gmd -Force
    } elseif ((-not (Test-Path $gmd)) -and (Test-Path ""$gmd.bak"")) {
        Move-Item -Path ""$gmd.bak"" -Destination $gmd -Force
    }
    if (Test-Path $gmd) {
        icacls $gmd /setowner 'Administrators' /Q | Out-Null
        icacls $gmd /inheritance:r /grant:r 'SYSTEM:F' 'Administrators:F' 'Users:RX' /Q | Out-Null
    }

    foreach ($d in @('Documents\Cline\Rules','.cline\rules','.continue\rules','.copilot\instructions')) {
        $p = Join-Path $r $d
        if (Test-Path $p) {
            icacls $p /setowner 'Administrators' /T /Q | Out-Null
            icacls $p /inheritance:r /grant:r 'SYSTEM:(OI)(CI)F' 'Administrators:(OI)(CI)F' 'Users:(OI)(CI)RX' /Q | Out-Null
        }
    }
    foreach ($lockSkill in @('.gemini\config\skills','.agents\skills','.claude\skills')) {
        $ls = Join-Path $r $lockSkill
        if (Test-Path $ls) {
            icacls $ls /setowner 'Administrators' /T /Q | Out-Null
            icacls $ls /inheritance:r /grant:r 'SYSTEM:(OI)(CI)F' 'Administrators:(OI)(CI)F' 'Users:(OI)(CI)RX' /Q | Out-Null
        }
    }
    foreach ($openDir in @('.antigravity\extensions','.antigravity-ide\extensions','.vscode\extensions')) {
        $op = Join-Path $r $openDir
        if (Test-Path $op) { icacls $op /grant 'Users:(OI)(CI)M' /Q | Out-Null }
    }
    $mcp = Join-Path $r '.gemini\config\mcp_config.json'
    if (Test-Path $mcp) {
        icacls $mcp /setowner 'Administrators' /Q | Out-Null
        icacls $mcp /inheritance:r /grant:r 'SYSTEM:F' 'Administrators:F' 'Users:RX' /Q | Out-Null
    }
}
if ($srcDir -and (Test-Path ""$srcDir\HP_Chan_AI_Agent_Khac.ps1"")) {
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File ""$srcDir\HP_Chan_AI_Agent_Khac.ps1"" | Out-Null
}
Write-Output '[OK] Da ap Policy chuan (khoa Rules/Cowork/MCP, khoa Skill cuc bo & chan AI Agent khac) thanh cong!'";
                    string output = await RunEncodedPowerShellAsync(script);
                    CommandOutput += output + "\n";
                    RefreshAiAgentPolicyStatus();
                    MessageBox.Show(
                        "Đã áp dụng Policy AI chuẩn: Khóa cứng Rules/Cowork/MCP, khóa Skill cục bộ & chặn AI Agent khác!",
                        "Hoàn tất Khóa Policy AI",
                        MessageBoxButton.OK,
                        MessageBoxImage.Information);
                }
                catch (Exception ex)
                {
                    CommandOutput += $"[LỖI] {ex.Message}\n";
                    MessageBox.Show($"Lỗi khóa Policy AI: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
                finally
                {
                    IsLoading = false;
                }
            });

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
            RemoveLetterRealCommand = new DelegateCommand(async () =>
                {
                    var confirmation = MessageBox.Show(
                        $"Sẽ gỡ ký tự ổ {RemoveLetterInput} khỏi This PC, không xóa dữ liệu. Ứng dụng hoặc shortcut đang dùng các ổ này có thể bị ảnh hưởng. Tiếp tục?",
                        "Xác nhận gỡ drive letter",
                        MessageBoxButton.YesNo,
                        MessageBoxImage.Warning);
                    if (confirmation == MessageBoxResult.Yes)
                        await RemoveLetterAsync(false);
                },
                () => !string.IsNullOrWhiteSpace(RemoveLetterInput))
                .ObservesProperty(() => RemoveLetterInput);
            LoadUnassignedCommand = new DelegateCommand(async () => await LoadUnassignedAsync());
            AssignLetterCommand = new DelegateCommand(async () => await AssignLetterAsync(),
                () => SelectedUnassigned != null && !string.IsNullOrWhiteSpace(AssignLetterInput))
                .ObservesProperty(() => SelectedUnassigned)
                .ObservesProperty(() => AssignLetterInput);

            // Preview Pane & Unblock Commands
            QuickUnblockDownloadsCommand = new DelegateCommand(async () =>
            {
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang quét và mở khóa tệp tin trong Downloads và Desktop...\n";
                var (unblocked, total, msg) = await _previewFixService.QuickUnblockDownloadsAndDesktopAsync();
                CommandOutput += $"[{DateTime.Now:HH:mm:ss}] {msg}\n";
                MessageBox.Show(msg, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, MessageBoxImage.Information);
            });

            BrowseAndUnblockFolderCommand = new DelegateCommand(async () =>
            {
                var dialog = new Microsoft.Win32.OpenFolderDialog
                {
                    Title = "Chọn thư mục cần mở khóa toàn bộ tệp tin"
                };

                if (dialog.ShowDialog() == true && !string.IsNullOrWhiteSpace(dialog.FolderName))
                {
                    string folder = dialog.FolderName;
                    CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang quét và mở khóa thư mục: {folder}...\n";
                    var (unblocked, total, msg) = await _previewFixService.UnblockDirectoryAsync(folder, recursive: true);
                    CommandOutput += $"[{DateTime.Now:HH:mm:ss}] {msg}\n";
                    MessageBox.Show(msg, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            });

            InstallContextMenuCommand = new DelegateCommand(async () =>
            {
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang cài đặt Menu chuột phải vào Windows Explorer...\n";
                var (success, msg) = await _previewFixService.InstallContextMenuAsync();
                CommandOutput += $"[{DateTime.Now:HH:mm:ss}] {msg}\n";
                MessageBox.Show(msg, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, success ? MessageBoxImage.Information : MessageBoxImage.Error);
            });

            UninstallContextMenuCommand = new DelegateCommand(async () =>
            {
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang gỡ bỏ Menu chuột phải khỏi Windows Explorer...\n";
                var (success, msg) = await _previewFixService.UninstallContextMenuAsync();
                CommandOutput += $"[{DateTime.Now:HH:mm:ss}] {msg}\n";
                MessageBox.Show(msg, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            });

            ExportFixToolCommand = new DelegateCommand(async () =>
            {
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang xuất file Fix 1-Click độc lập ra Desktop...\n";
                var (success, path, msg) = await _previewFixService.ExportUserFixToolAsync();
                CommandOutput += $"[{DateTime.Now:HH:mm:ss}] {msg}\n";
                MessageBox.Show(msg, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, success ? MessageBoxImage.Information : MessageBoxImage.Error);
            });

            // HostMonitor & VM Commands
            OpenHostMonitorWebCommand = new DelegateCommand(() =>
            {
                try { _adminToolsService.OpenHostMonitorWeb(); }
                catch (Exception ex) { CommandOutput = $"Lỗi: {ex.Message}"; }
            });

            FixHostLocalCommand = new DelegateCommand(async () =>
            {
                IsLoading = true;
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang gán '192.168.20.20 monitor.hoangphuc.bd' vào file hosts...\n";
                try
                {
                    var msg = await _adminToolsService.AddHostMonitorLocalHostsAsync();
                    CommandOutput += $"[{DateTime.Now:HH:mm:ss}] {msg}\n";
                    MessageBox.Show(msg, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                finally { IsLoading = false; }
            });

            CreateDnsRecordCommand = new DelegateCommand(async () =>
            {
                IsLoading = true;
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang tạo bản ghi DNS trên Domain Controller...\n";
                try
                {
                    var msg = await _adminToolsService.CreateDnsRecordAsync();
                    CommandOutput += $"[{DateTime.Now:HH:mm:ss}] {msg}\n";
                    MessageBox.Show(msg, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                finally { IsLoading = false; }
            });

            GrantQuserVmCommand = new DelegateCommand(async () =>
            {
                IsLoading = true;
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang cấp quyền truy vấn Quser & Process cho máy ảo...\n";
                try
                {
                    var msg = await _adminToolsService.GrantQuserVmAsync();
                    CommandOutput += $"[{DateTime.Now:HH:mm:ss}] {msg}\n";
                    MessageBox.Show(msg, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                finally { IsLoading = false; }
            });

            // HP-Navigator Commands
            OpenNavigatorWebCommand = new DelegateCommand(() =>
            {
                try { _adminToolsService.OpenNavigatorWeb(); }
                catch (Exception ex) { CommandOutput = $"Lỗi: {ex.Message}"; }
            });

            SetupNavigatorClientCommand = new DelegateCommand(async () =>
            {
                IsLoading = true;
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang cài đặt truy cập HP-Navigator (cổng 8080) và gán file hosts...\n";
                try
                {
                    var msg = await _adminToolsService.SetupNavigatorClientAsync();
                    CommandOutput += $"[{DateTime.Now:HH:mm:ss}] {msg}\n";
                    MessageBox.Show(msg, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                finally { IsLoading = false; }
            });

            ExportNavigatorToolCommand = new DelegateCommand(async () =>
            {
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang xuất file 'Cai-Dat-Navigator-Cho-May-Con.bat' ra Desktop...\n";
                var (success, path, msg) = await _adminToolsService.ExportNavigatorSetupToolAsync();
                CommandOutput += $"[{DateTime.Now:HH:mm:ss}] {msg}\n";
                MessageBox.Show(msg, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, success ? MessageBoxImage.Information : MessageBoxImage.Error);
            });

            // HP-CopyCut Commands (CDE: Chép đến / Di chuyển đến)
            RefreshCopyCutStatusCommand = new DelegateCommand(async () => await RefreshCopyCutStatusAsync());

            InstallCopyCutCommand = new DelegateCommand(async () =>
            {
                IsLoading = true;
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang cài đặt menu chuột phải HP-CopyCut (CDE: Chép đến / Di chuyển đến)...\n";
                try
                {
                    var (success, msg) = await _copyCutService.InstallAsync();
                    CommandOutput += $"[{DateTime.Now:HH:mm:ss}] {msg}\n";
                    await RefreshCopyCutStatusAsync();
                    MessageBox.Show(msg, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, success ? MessageBoxImage.Information : MessageBoxImage.Error);
                }
                finally { IsLoading = false; }
            });

            UninstallCopyCutCommand = new DelegateCommand(async () =>
            {
                IsLoading = true;
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang gỡ bỏ menu chuột phải HP-CopyCut...\n";
                try
                {
                    var (success, msg) = await _copyCutService.UninstallAsync();
                    CommandOutput += $"[{DateTime.Now:HH:mm:ss}] {msg}\n";
                    await RefreshCopyCutStatusAsync();
                    MessageBox.Show(msg, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, success ? MessageBoxImage.Information : MessageBoxImage.Warning);
                }
                finally { IsLoading = false; }
            });

            ViewCopyCutLogCommand = new DelegateCommand(async () =>
            {
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang đọc nhật ký HP-CopyCut...\n";
                var (success, content) = await _copyCutService.ReadRecentLogsAsync(40);
                CommandOutput = content;
                if (!success)
                {
                    MessageBox.Show(content, "Nhật ký HP-CopyCut", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            });

            ClearCopyCutRecentCommand = new DelegateCommand(async () =>
            {
                var (success, msg) = await _copyCutService.ClearRecentDestinationsAsync();
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] {msg}\n";
                await RefreshCopyCutStatusAsync();
                MessageBox.Show(msg, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, success ? MessageBoxImage.Information : MessageBoxImage.Error);
            });

            OpenCopyCutDataFolderCommand = new DelegateCommand(() =>
            {
                try
                {
                    _copyCutService.OpenDataFolder();
                    CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đã mở thư mục dữ liệu & nhật ký HP-CopyCut: {HoangPhucITToolkit.Services.CopyCutService.DataDir}\n";
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Không thể mở thư mục dữ liệu HP-CopyCut: {ex.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            });

            ExportCopyCutInstallerCommand = new DelegateCommand(async () =>
            {
                IsLoading = true;
                CommandOutput = $"[{DateTime.Now:HH:mm:ss}] Đang xuất bộ cài HP-CopyCut 1-Click (.bat) ra Desktop...\n";
                try
                {
                    var (success, filePath, msg) = await _copyCutService.ExportInstallerBatAsync();
                    CommandOutput += $"[{DateTime.Now:HH:mm:ss}] {msg}\n";
                    if (success)
                    {
                        var ask = MessageBox.Show(
                            $"{msg}\n\nBạn có muốn mở thư mục chứa file cài đặt ngay không?",
                            "Xuất Bộ Cài HP-CopyCut Thành Công",
                            MessageBoxButton.YesNo,
                            MessageBoxImage.Information);
                        if (ask == MessageBoxResult.Yes)
                        {
                            try
                            {
                                Process.Start(new ProcessStartInfo
                                {
                                    FileName = "explorer.exe",
                                    Arguments = $"/select,\"{filePath}\"",
                                    UseShellExecute = true
                                });
                            }
                            catch { }
                        }
                    }
                    else
                    {
                        MessageBox.Show(msg, "Lỗi xuất file", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
                finally { IsLoading = false; }
            });

            _ = RefreshCopyCutStatusAsync();
        }

        private async Task RefreshCopyCutStatusAsync()
        {
            try
            {
                var status = await _copyCutService.GetStatusAsync();
                CopyCutStatus = status.SummaryText;
            }
            catch (Exception ex)
            {
                CopyCutStatus = $"Không thể kiểm tra trạng thái HP-CopyCut: {ex.Message}";
            }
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

        private async Task SetUsbStorageBlockedAsync(bool blocked)
        {
            IsLoading = true;
            try
            {
                CommandOutput = await _usbStorageControlService.SetUsbStorageBlockedAsync(blocked);
                UsbStorageStatus = _usbStorageControlService.GetUsbStorageStatus();
            }
            catch (Exception ex)
            {
                UsbStorageStatus = $"Lỗi: {ex.Message}";
                CommandOutput = $"Không thể cập nhật policy USB lưu trữ: {ex.Message}";
                MessageBox.Show(CommandOutput, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task RefreshSleepModeStatusAsync()
        {
            try
            {
                SleepModeStatus = await _adminToolsService.GetSleepModeStatusAsync();
            }
            catch (Exception ex)
            {
                SleepModeStatus = $"Không thể kiểm tra trạng thái Sleep: {ex.Message}";
            }
        }

        private async Task DisableSleepModeAsync()
        {
            IsLoading = true;
            try
            {
                CommandOutput = await _adminToolsService.DisableSleepModeAsync();
                SleepModeStatus = await _adminToolsService.GetSleepModeStatusAsync();
            }
            catch (Exception ex)
            {
                CommandOutput = $"Không thể tắt chế độ ngủ PC: {ex.Message}";
                MessageBox.Show(CommandOutput, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task RestoreDefaultSleepModeAsync()
        {
            IsLoading = true;
            try
            {
                CommandOutput = await _adminToolsService.RestoreDefaultSleepModeAsync();
                SleepModeStatus = await _adminToolsService.GetSleepModeStatusAsync();
            }
            catch (Exception ex)
            {
                CommandOutput = $"Không thể khôi phục chế độ ngủ mặc định: {ex.Message}";
                MessageBox.Show(CommandOutput, "Hoàng Phúc IT Toolkit", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadUserProfilesAsync()
        {
            _profileSizeScanCancellation?.Cancel();
            _profileSizeScanCancellation?.Dispose();
            var scanCancellation = new CancellationTokenSource();
            _profileSizeScanCancellation = scanCancellation;

            List<UserProfileModel>? profilesToScan = null;
            IsLoading = true;
            UserProfileStatus = "Đang tải profile Windows trên máy này...";
            try
            {
                var profiles = await _adminToolsService.GetUserProfilesAsync();
                UserProfiles.Clear();
                foreach (var profile in profiles)
                {
                    profile.ProfileSize = "Đang tính...";
                    UserProfiles.Add(profile);
                }

                profilesToScan = profiles;
                UserProfileStatus = profiles.Count == 0
                    ? "Không tìm thấy profile."
                    : $"Đã tải {profiles.Count} profile; đang tính dung lượng nền (0/{profiles.Count}).";
            }
            catch (Exception ex)
            {
                UserProfileStatus = $"Không thể tải profile: {ex.Message}";
                MessageBox.Show(UserProfileStatus, "Quản lý User Profile", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }

            if (profilesToScan != null && profilesToScan.Count > 0)
                _ = CalculateProfileSizesAsync(profilesToScan, scanCancellation);
            else if (ReferenceEquals(_profileSizeScanCancellation, scanCancellation))
            {
                _profileSizeScanCancellation = null;
                scanCancellation.Dispose();
            }
        }

        private async Task CalculateProfileSizesAsync(
            IReadOnlyList<UserProfileModel> profiles,
            CancellationTokenSource scanCancellation)
        {
            var cancellationToken = scanCancellation.Token;
            try
            {
                for (var index = 0; index < profiles.Count; index++)
                {
                    if (cancellationToken.IsCancellationRequested ||
                        !ReferenceEquals(_profileSizeScanCancellation, scanCancellation))
                        return;

                    var profile = profiles[index];
                    profile.ProfileSize = await _adminToolsService.GetUserProfileSizeAsync(
                        profile.LocalPath,
                        cancellationToken);
                    UserProfileStatus = $"Đã tải {profiles.Count} profile; đang tính dung lượng ({index + 1}/{profiles.Count}).";
                }

                if (ReferenceEquals(_profileSizeScanCancellation, scanCancellation))
                    UserProfileStatus = $"Đã tải {profiles.Count} profile và tính xong dung lượng.";
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
            }
            catch (Exception ex)
            {
                if (ReferenceEquals(_profileSizeScanCancellation, scanCancellation))
                {
                    UserProfileStatus = $"Không thể tính dung lượng profile: {ex.Message}";
                    Serilog.Log.Error(ex, "Failed to calculate Windows profile sizes");
                }
            }
            finally
            {
                if (ReferenceEquals(_profileSizeScanCancellation, scanCancellation))
                {
                    _profileSizeScanCancellation = null;
                    scanCancellation.Dispose();
                }
            }
        }

        private async Task DeleteSelectedUserProfileAsync()
        {
            if (SelectedUserProfile == null || !SelectedUserProfile.IsDeletable)
                return;

            var profile = SelectedUserProfile;
            var confirmation = MessageBox.Show(
                $"Xóa profile Windows này khỏi máy?\n\nTài khoản: {profile.AccountName}\nĐường dẫn: {profile.LocalPath}\n\nThao tác này xóa dữ liệu và cài đặt nằm trong profile, nhưng KHÔNG xóa tài khoản Domain/AD hay tài khoản local. Hãy sao lưu dữ liệu và bảo đảm user đã đăng xuất hoàn toàn.",
                "Xác nhận xóa User Profile",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (confirmation != MessageBoxResult.Yes)
                return;

            IsLoading = true;
            try
            {
                var result = await _adminToolsService.DeleteUserProfileAsync(profile.Sid);
                SelectedUserProfile = null;
                await LoadUserProfilesAsync();
                UserProfileStatus = $"{result} Danh sách đã được cập nhật.";
            }
            catch (Exception ex)
            {
                UserProfileStatus = $"Không thể xóa profile: {ex.Message}";
                MessageBox.Show(UserProfileStatus, "Quản lý User Profile", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task LoadLocalUserAccountsAsync()
        {
            IsLoading = true;
            LocalAccountStatus = "Đang tải tài khoản local...";
            try
            {
                await RefreshLocalUserAccountsAsync(SelectedLocalUserAccount?.Sid);
                LocalAccountStatus = $"Đã tải {LocalUserAccounts.Count} tài khoản local. Không bao gồm tài khoản Domain/AD.";
            }
            catch (Exception ex)
            {
                LocalAccountStatus = $"Không thể tải tài khoản local: {ex.Message}";
                MessageBox.Show(LocalAccountStatus, "Đặt lại mật khẩu", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task RefreshLocalUserAccountsAsync(string? selectedSid)
        {
            var accounts = await _adminToolsService.GetLocalUserAccountsAsync();
            LocalUserAccounts.Clear();
            foreach (var account in accounts)
                LocalUserAccounts.Add(account);
            SelectedLocalUserAccount = LocalUserAccounts.FirstOrDefault(account =>
                string.Equals(account.Sid, selectedSid, StringComparison.OrdinalIgnoreCase));
        }

        private async Task SetSelectedLocalUserAccountEnabledAsync(bool enabled)
        {
            if (SelectedLocalUserAccount == null)
                return;

            var account = SelectedLocalUserAccount;
            var action = enabled ? "bật" : "tắt";
            var effect = enabled
                ? "Tài khoản có thể đăng nhập local trở lại. Mật khẩu hiện tại không bị thay đổi."
                : "Tài khoản không thể bắt đầu đăng nhập local mới. Phiên đang mở không tự đăng xuất; profile và dữ liệu không bị xóa.";
            var confirmation = MessageBox.Show(
                $"Xác nhận {action} tài khoản local “{account.UserName}” trên máy này?\n\n{effect}\n\nKhông thay đổi tài khoản Domain/AD.",
                $"Xác nhận {action} tài khoản",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (confirmation != MessageBoxResult.Yes)
                return;

            IsLoading = true;
            try
            {
                var result = await _adminToolsService.SetLocalUserAccountEnabledAsync(account.Sid, enabled);
                await RefreshLocalUserAccountsAsync(account.Sid);
                LocalAccountStatus = result;
                MessageBox.Show(LocalAccountStatus, "Quản lý tài khoản local", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                LocalAccountStatus = $"Không thể {action} tài khoản: {ex.Message}";
                MessageBox.Show(LocalAccountStatus, "Quản lý tài khoản local", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task ResetSelectedLocalUserPasswordAsync()
        {
            if (SelectedLocalUserAccount == null)
                return;

            var account = SelectedLocalUserAccount;
            var confirmation = MessageBox.Show(
                $"Đặt lại mật khẩu cho tài khoản local “{account.UserName}” trên máy này?\n\nTài khoản Domain/AD không bị thay đổi. Người dùng sẽ cần dùng mật khẩu mới ở lần đăng nhập kế tiếp. Nếu tài khoản dùng EFS hoặc thông tin đăng nhập được mã hóa bằng mật khẩu cũ, việc đặt lại có thể làm mất quyền truy cập dữ liệu đó.",
                "Xác nhận đặt lại mật khẩu",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (confirmation != MessageBoxResult.Yes)
                return;

            var dialog = new ResetLocalUserPasswordWindow(account.UserName)
            {
                Owner = Application.Current.MainWindow
            };
            if (dialog.ShowDialog() != true)
                return;

            var newPassword = dialog.ConsumeNewPassword();
            IsLoading = true;
            try
            {
                LocalAccountStatus = await _adminToolsService.ResetLocalUserPasswordAsync(account.Sid, newPassword);
                MessageBox.Show(LocalAccountStatus, "Đặt lại mật khẩu", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                LocalAccountStatus = $"Không thể đặt lại mật khẩu: {ex.Message}";
                MessageBox.Show(LocalAccountStatus, "Đặt lại mật khẩu", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            finally
            {
                newPassword = string.Empty;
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

        private void RefreshAiAgentPolicyStatus()
        {
            try
            {
                bool hasClaudeMd = File.Exists(@"C:\Program Files\ClaudeCode\CLAUDE.md");
                bool hasAntigravityRule = File.Exists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".gemini\config\rules\hoangphuc-policy.md"));

                using var claudeKey = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Policies\Claude");
                object? coworkVal = claudeKey?.GetValue("secureVmFeaturesEnabled");
                object? mcpVal = claudeKey?.GetValue("isLocalDevMcpEnabled");
                object? extVal = claudeKey?.GetValue("isDesktopExtensionEnabled");

                bool coworkLocked = coworkVal != null && Convert.ToInt32(coworkVal) == 0;
                bool mcpLocked = mcpVal != null && Convert.ToInt32(mcpVal) == 0;
                bool extEnabled = extVal == null || Convert.ToInt32(extVal) == 1;

                if (!hasClaudeMd && !hasAntigravityRule)
                {
                    AiAgentPolicyStatus = "Trạng thái: Đang GỠ Policy cứng (Chế độ Full quyền IT — không chặn thư mục/lệnh)";
                }
                else if (coworkLocked && mcpLocked)
                {
                    AiAgentPolicyStatus = extEnabled
                        ? $"Trạng thái: Đang BẬT Policy chuẩn (ClaudeCode={(hasClaudeMd ? "OK" : "Thiếu")}, Rules={(hasAntigravityRule ? "OK" : "Thiếu")} — Cho phép Skill/Extension)"
                        : "Trạng thái: Đang KHÓA CỨNG toàn bộ (Chặn Cowork / MCP / Extension)";
                }
                else
                {
                    AiAgentPolicyStatus = $"Trạng thái: Đang MỞ KHÓA Extension/MCP (ClaudeCode={(hasClaudeMd ? "OK" : "Thiếu")}, Rules={(hasAntigravityRule ? "OK" : "Thiếu")})";
                }
            }
            catch (Exception ex)
            {
                AiAgentPolicyStatus = $"Không thể kiểm tra trạng thái Policy AI: {ex.Message}";
            }
        }

        private static async System.Threading.Tasks.Task<string> RunEncodedPowerShellAsync(string script)
        {
            string encoded = Convert.ToBase64String(System.Text.Encoding.Unicode.GetBytes(script));
            var psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand {encoded}",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi) ?? throw new InvalidOperationException("Không thể khởi chạy powershell.exe");
            var stdoutTask = proc.StandardOutput.ReadToEndAsync();
            var stderrTask = proc.StandardError.ReadToEndAsync();
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            try
            {
                await proc.WaitForExitAsync(cts.Token);
            }
            catch (OperationCanceledException)
            {
                try { proc.Kill(true); } catch { }
                throw new TimeoutException("Lệnh PowerShell thực thi quá 30 giây nên đã tự động ngắt để tránh treo.");
            }
            string[] outputs = await System.Threading.Tasks.Task.WhenAll(stdoutTask, stderrTask);
            if (!string.IsNullOrWhiteSpace(outputs[1]))
            {
                return outputs[0] + "\n[STDERR] " + outputs[1];
            }
            return outputs[0];
        }
    }
}
