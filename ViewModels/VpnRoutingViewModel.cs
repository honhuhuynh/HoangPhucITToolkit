using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using System.Linq;

namespace HoangPhucITToolkit.ViewModels
{
    public class VpnRoutingViewModel : BindableBase
    {
        private readonly IAdminToolsService _adminToolsService;

        private string _targetIp = "192.168.10.0";
        public string TargetIp
        {
            get { return _targetIp; }
            set { SetProperty(ref _targetIp, value); }
        }

        private string _subnetMask = "255.255.255.0";
        public string SubnetMask
        {
            get { return _subnetMask; }
            set { SetProperty(ref _subnetMask, value); }
        }

        private string _logOutput = "Sẵn sàng.\nNhập thông tin IP và bấm nút để thực thi định tuyến...";
        public string LogOutput
        {
            get { return _logOutput; }
            set { SetProperty(ref _logOutput, value); }
        }

        private ObservableCollection<RouteItemModel>? _routeList;
        public ObservableCollection<RouteItemModel>? RouteList
        {
            get { return _routeList; }
            set { SetProperty(ref _routeList, value); }
        }

        private RouteItemModel? _selectedRoute;
        public RouteItemModel? SelectedRoute
        {
            get { return _selectedRoute; }
            set
            {
                SetProperty(ref _selectedRoute, value);
                if (_selectedRoute != null)
                {
                    TargetIp = _selectedRoute.NetworkDestination;
                    SubnetMask = _selectedRoute.Netmask;
                }
            }
        }

        public DelegateCommand AddRouteCommand { get; }
        public DelegateCommand DeleteRouteCommand { get; }
        public DelegateCommand LoadRoutesCommand { get; }

        public VpnRoutingViewModel(IAdminToolsService adminToolsService)
        {
            _adminToolsService = adminToolsService;
            RouteList = new ObservableCollection<RouteItemModel>();
            
            AddRouteCommand = new DelegateCommand(ExecuteAddRoute);
            DeleteRouteCommand = new DelegateCommand(ExecuteDeleteRoute);
            LoadRoutesCommand = new DelegateCommand(ExecuteLoadRoutes);
            
            // Auto load routes
            ExecuteLoadRoutes();
        }

        private async void ExecuteLoadRoutes()
        {
            LogOutput = "Đang tải danh sách Route...\n";
            try
            {
                var routes = await _adminToolsService.GetActiveRoutesAsync();
                RouteList = new ObservableCollection<RouteItemModel>(routes.Where(r => r.NetworkDestination != "0.0.0.0" && r.NetworkDestination != "127.0.0.0" && r.NetworkDestination != "224.0.0.0" && r.NetworkDestination != "255.255.255.255"));
                LogOutput += $"Đã tải {RouteList.Count} routes.";
            }
            catch (Exception ex)
            {
                LogOutput += $"[Lỗi tải Route]: {ex.Message}";
            }
        }

        private async void ExecuteAddRoute()
        {
            string script = $@"
$LAN = Get-NetIPConfiguration | Where-Object {{ $_.IPv4DefaultGateway -ne $null -and $_.InterfaceAlias -notmatch 'HMA|VPN|WireGuard|TAP|TUN|VMware|Virtual' }} | Select-Object -First 1

if ($LAN) {{
    $Gateway = $LAN.IPv4DefaultGateway.NextHop
    $InterfaceIndex = $LAN.InterfaceIndex
    Write-Host 'Đã tìm thấy Gateway mạng Công ty: ' $Gateway '(Interface' $InterfaceIndex ')'
    
    route -p add {TargetIp} mask {SubnetMask} $Gateway IF $InterfaceIndex
    Write-Host 'Đã thêm thành công định tuyến (Route)!'
}} else {{
    Write-Host 'Lỗi: Không tìm thấy mạng LAN/Wifi chính của công ty!'
}}
";
            LogOutput = "Đang xử lý thêm định tuyến...\n";
            string result = await RunPowerShellScriptAsync(script);
            LogOutput += result + "\n";
            ExecuteLoadRoutes();
        }

        private async void ExecuteDeleteRoute()
        {
            string script = $@"
$LAN = Get-NetIPConfiguration | Where-Object {{ $_.IPv4DefaultGateway -ne $null -and $_.InterfaceAlias -notmatch 'HMA|VPN|WireGuard|TAP|TUN|VMware|Virtual' }} | Select-Object -First 1

if ($LAN) {{
    route delete {TargetIp} mask {SubnetMask}
    Write-Host 'Đã xóa thành công định tuyến (Route)!'
}} else {{
    Write-Host 'Lỗi: Không tìm thấy mạng LAN/Wifi chính của công ty!'
}}
";
            LogOutput = "Đang xử lý xóa định tuyến...\n";
            string result = await RunPowerShellScriptAsync(script);
            LogOutput += result + "\n";
            ExecuteLoadRoutes();
        }

        private Task<string> RunPowerShellScriptAsync(string script)
        {
            return Task.Run(() =>
            {
                try
                {
                    var plainTextBytes = System.Text.Encoding.Unicode.GetBytes(script);
                    var base64 = Convert.ToBase64String(plainTextBytes);

                    var startInfo = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = $"-NoProfile -ExecutionPolicy Bypass -EncodedCommand {base64}",
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        Verb = "runas"
                    };

                    using (var process = Process.Start(startInfo))
                    {
                        if (process == null) return "Không thể khởi chạy PowerShell.";
                        
                        string output = process.StandardOutput.ReadToEnd();
                        string error = process.StandardError.ReadToEnd();
                        process.WaitForExit();

                        if (!string.IsNullOrWhiteSpace(error))
                        {
                            return output + "\n[Lỗi]: " + error;
                        }
                        return output;
                    }
                }
                catch (Exception ex)
                {
                    return $"[Lỗi Exception]: {ex.Message}\n(Lưu ý: Tool cần chạy bằng quyền Administrator để thêm/xoá Route)";
                }
            });
        }
    }
}
