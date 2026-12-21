using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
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

        private string _targetIp = "192.168.20.0";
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

        private string _checkPortIp = "192.168.20.30";
        public string CheckPortIp
        {
            get { return _checkPortIp; }
            set { SetProperty(ref _checkPortIp, value); }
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
        public DelegateCommand AddCompanyRoutesCommand { get; }
        public DelegateCommand DeleteRouteCommand { get; }
        public DelegateCommand LoadRoutesCommand { get; }
        public DelegateCommand CheckPort445Command { get; }

        public VpnRoutingViewModel(IAdminToolsService adminToolsService)
        {
            _adminToolsService = adminToolsService;
            RouteList = new ObservableCollection<RouteItemModel>();
            
            AddRouteCommand = new DelegateCommand(ExecuteAddRoute);
            AddCompanyRoutesCommand = new DelegateCommand(ExecuteAddCompanyRoutes);
            DeleteRouteCommand = new DelegateCommand(ExecuteDeleteRoute);
            LoadRoutesCommand = new DelegateCommand(ExecuteLoadRoutes);
            CheckPort445Command = new DelegateCommand(ExecuteCheckPort445);
            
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
            if (string.IsNullOrWhiteSpace(TargetIp) || string.IsNullOrWhiteSpace(SubnetMask))
            {
                LogOutput = "Lỗi: Vui lòng nhập đầy đủ IP Đích và Subnet Mask!\n";
                return;
            }

            await AddRoutesAsync(new[] { (TargetIp.Trim(), SubnetMask.Trim()) }, "Đang xử lý thêm định tuyến...");
        }

        private async void ExecuteAddCompanyRoutes()
        {
            var companyRoutes = new[]
            {
                ("192.168.20.0", "255.255.255.0")
            };
            await AddRoutesAsync(companyRoutes, "Đang thêm nhanh Route LAN (192.168.20.0/24)...");
        }

        private async Task AddRoutesAsync((string Network, string Mask)[] routes, string statusMessage)
        {
            var routeCommands = string.Join("\n", routes.Select(r => $@"
    Write-Output '-> Thêm route {r.Network} mask {r.Mask} qua $Gateway (metric 1)...'
    route -p delete {r.Network} 2>$null | Out-Null
    $out = cmd /c ""route -p add {r.Network} mask {r.Mask} $Gateway metric 1 IF $InterfaceIndex 2>&1""
    Write-Output ($out | Out-String).Trim()"));

            string script = $@"
$LAN = Get-NetIPConfiguration | Where-Object {{ $_.IPv4DefaultGateway -ne $null -and $_.InterfaceAlias -notmatch 'HMA|VPN|WireGuard|TAP|TUN|VMware|Virtual' }} | Select-Object -First 1
if (-not $LAN) {{
    $defRoute = Get-NetRoute -DestinationPrefix '0.0.0.0/0' -ErrorAction SilentlyContinue | Where-Object {{ $_.NextHop -ne '0.0.0.0' -and $_.InterfaceAlias -notmatch 'HMA|VPN|WireGuard|TAP|TUN|VMware|Virtual' }} | Sort-Object RouteMetric | Select-Object -First 1
    if ($defRoute) {{
        $Gateway = $defRoute.NextHop
        $InterfaceIndex = $defRoute.InterfaceIndex
    }}
}} else {{
    $Gateway = $LAN.IPv4DefaultGateway.NextHop
    $InterfaceIndex = $LAN.InterfaceIndex
}}

if ($Gateway -and $InterfaceIndex) {{
    Write-Output ""Đã tìm thấy Gateway mạng Công ty: $Gateway (Interface $InterfaceIndex)""
{routeCommands}
    Write-Output 'Hoàn tất cấu hình định tuyến tĩnh!'
}} else {{
    Write-Output 'Lỗi: Không tìm thấy Gateway mạng LAN/Wifi chính của công ty! (Nếu đang bật VPN, hãy tắt VPN tạm thời hoặc kiểm tra lại card mạng)'
}}
";
            LogOutput = statusMessage + "\n";
            string result = await RunPowerShellScriptAsync(script);
            LogOutput += result + "\n";
            ExecuteLoadRoutes();
        }

        private async void ExecuteDeleteRoute()
        {
            if (string.IsNullOrWhiteSpace(TargetIp))
            {
                LogOutput = "Lỗi: Vui lòng chọn hoặc nhập IP Đích cần xóa!\n";
                return;
            }

            string script = $@"
route -p delete {TargetIp}
route delete {TargetIp}
Remove-NetRoute -DestinationPrefix '{TargetIp}/24' -PolicyStore PersistentStore -Confirm:$false -ErrorAction SilentlyContinue
Remove-NetRoute -DestinationPrefix '{TargetIp}/24' -PolicyStore ActiveStore -Confirm:$false -ErrorAction SilentlyContinue
Write-Host 'Đã gửi lệnh xóa định tuyến (Route) {TargetIp} thành công!'
";
            LogOutput = "Đang xử lý xóa định tuyến...\n";
            string result = await RunPowerShellScriptAsync(script);
            LogOutput += result + "\n";
            ExecuteLoadRoutes();
        }

        private async void ExecuteCheckPort445()
        {
            string host = (CheckPortIp ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(host) || host.IndexOfAny(new[] { '\'', '"', ';', '&', '|', '`', '$', '\r', '\n' }) >= 0)
            {
                LogOutput = "Lỗi: Vui lòng nhập địa chỉ IP hoặc tên máy hợp lệ (ví dụ: 192.168.20.30 hoặc 192.168.10.38)!\n";
                return;
            }

            LogOutput = $"Đang kiểm tra Port 445 tới {host}...\n";

            // 1. Kiểm tra nhanh bằng TcpClient (timeout 1.5 giây)
            string tcpFastResult = await Task.Run(() =>
            {
                var sw = Stopwatch.StartNew();
                try
                {
                    using (var tcp = new TcpClient())
                    {
                        var ar = tcp.BeginConnect(host, 445, null, null);
                        bool ok = ar.AsyncWaitHandle.WaitOne(1500, false);
                        sw.Stop();
                        if (ok && tcp.Connected)
                        {
                            tcp.EndConnect(ar);
                            return $"[TcpClient 1.5s] 445/tcp OPEN ({sw.ElapsedMilliseconds} ms)";
                        }
                        return $"[TcpClient 1.5s] 445/tcp CLOSED/FILTERED (timeout/refused sau {sw.ElapsedMilliseconds} ms)";
                    }
                }
                catch (Exception ex)
                {
                    sw.Stop();
                    return $"[TcpClient 1.5s] Lỗi kết nối: {ex.Message}";
                }
            });

            LogOutput += tcpFastResult + "\nĐang chạy Test-NetConnection -Port 445...\n";

            // 2. Kiểm tra chi tiết bằng PowerShell Test-NetConnection
            string psScript = $@"
$r = Test-NetConnection -ComputerName '{host}' -Port 445 -WarningAction SilentlyContinue
if ($r) {{
    Write-Output ""[Test-NetConnection] RemoteAddress: $($r.RemoteAddress) | PingSucceeded: $($r.PingSucceeded) | TcpTestSucceeded: $($r.TcpTestSucceeded)""
    if ($r.PingSucceeded -and -not $r.TcpTestSucceeded) {{
        Write-Output '-> Gợi ý: Ping thông nhưng 445 bị chặn -> kiểm tra Windows Firewall hoặc Kaspersky trên máy đích.'
    }} elseif (-not $r.PingSucceeded -and -not $r.TcpTestSucceeded) {{
        Write-Output '-> Gợi ý: Cả Ping và 445 đều không thông -> kiểm tra máy đích có bật không, Router/FortiGate hoặc VPN/Static Route.'
    }}
}} else {{
    Write-Output '[Test-NetConnection] Không nhận được phản hồi.'
}}";
            string tncResult = await RunPowerShellScriptAsync(psScript);
            LogOutput += tncResult + "\n";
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
