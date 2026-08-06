using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Microsoft.Win32;
using Serilog;
using System.Diagnostics;
using System.DirectoryServices.AccountManagement;
using System.Management;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.Json;
using System.IO;

namespace HoangPhucITToolkit.Services
{
    public class AdminToolsService : IAdminToolsService
    {
        private static readonly string _serverListPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "HoangPhucITToolkit", "servers.json");

        // ---- Local PC Tools ----
        public void OpenTool(string toolName)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = toolName,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Cannot open tool {ToolName}", toolName);
                throw;
            }
        }

        public async Task<string> RunGpUpdateAsync()
        {
            return await RunCommandAsync("gpupdate", "/force");
        }

        public async Task<List<ServiceItemModel>> GetServicesAsync()
        {
            return await Task.Run(() =>
            {
                var result = new List<ServiceItemModel>();
                try
                {
                    using var searcher = new ManagementObjectSearcher(
                        "SELECT Name, DisplayName, State, StartMode FROM Win32_Service");
                    foreach (ManagementObject obj in searcher.Get())
                    {
                        result.Add(new ServiceItemModel
                        {
                            ServiceName = obj["Name"]?.ToString() ?? "",
                            DisplayName = obj["DisplayName"]?.ToString() ?? "",
                            Status = obj["State"]?.ToString() ?? "",
                            StartType = obj["StartMode"]?.ToString() ?? ""
                        });
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error fetching services");
                }
                return result.OrderBy(s => s.DisplayName).ToList();
            });
        }

        public async Task<string> RestartServiceAsync(string serviceName)
        {
            try
            {
                var stop = await RunCommandAsync("net", $"stop \"{serviceName}\"");
                await Task.Delay(2000);
                var start = await RunCommandAsync("net", $"start \"{serviceName}\"");
                return $"Stop:\n{stop}\nStart:\n{start}";
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error restarting service {ServiceName}", serviceName);
                return $"Lỗi: {ex.Message}";
            }
        }

        public async Task<List<InstalledProgramModel>> GetInstalledProgramsAsync()
        {
            return await Task.Run(() =>
            {
                var programs = new List<InstalledProgramModel>();
                var keys = new[]
                {
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                    @"SOFTWARE\Wow6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
                };
                foreach (var keyPath in keys)
                {
                    using var key = Registry.LocalMachine.OpenSubKey(keyPath);
                    if (key == null) continue;
                    foreach (var subKeyName in key.GetSubKeyNames())
                    {
                        using var subKey = key.OpenSubKey(subKeyName);
                        var name = subKey?.GetValue("DisplayName")?.ToString();
                        if (string.IsNullOrWhiteSpace(name)) continue;
                        programs.Add(new InstalledProgramModel
                        {
                            Name = name,
                            Version = subKey?.GetValue("DisplayVersion")?.ToString() ?? "",
                            Publisher = subKey?.GetValue("Publisher")?.ToString() ?? "",
                            InstallDate = subKey?.GetValue("InstallDate")?.ToString() ?? ""
                        });
                    }
                }
                return programs.OrderBy(p => p.Name).DistinctBy(p => p.Name).ToList();
            });
        }

        // ---- AD Lookup (Read-Only) ----
        public async Task<AdUserInfoModel?> LookupAdUserAsync(string username)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (username.Contains("\\")) username = username.Split('\\').Last();
                    if (username.Contains("@")) username = username.Split('@').First();

                    PrincipalContext? ctx = null;
                    try { ctx = new PrincipalContext(ContextType.Domain, "hoangphuc.bd"); }
                    catch { ctx = new PrincipalContext(ContextType.Domain); }

                    using (ctx)
                    {
                        UserPrincipal? user = null;
                        try
                        {
                            user = UserPrincipal.FindByIdentity(ctx, username);
                        }
                        catch (Exception innerEx)
                        {
                            if (innerEx.Message.Contains("user name or password is incorrect", StringComparison.OrdinalIgnoreCase))
                            {
                                throw new Exception("Bạn đang chạy Tool bằng tài khoản Local. Hãy chạy bằng tài khoản Domain (VD: HOANGPHUC\\Admin) để tra cứu AD.");
                            }
                            throw;
                        }

                        if (user == null) return null;
                        return new AdUserInfoModel
                        {
                            SamAccountName = user.SamAccountName ?? "",
                            DisplayName = user.DisplayName ?? "",
                            Department = user.GetUnderlyingObject() is System.DirectoryServices.DirectoryEntry de
                                ? de.Properties["department"]?.Value?.ToString() ?? ""
                                : "",
                            Email = user.EmailAddress ?? "",
                            IsLocked = user.IsAccountLockedOut() ? "Đang bị khóa ⚠" : "Bình thường",
                            PasswordExpiry = user.PasswordNeverExpires
                                ? "Không hết hạn"
                                : "Không xác định",
                            Description = user.Description ?? ""
                        };
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning(ex, "AD User lookup failed for {Username}", username);
                    throw new Exception($"Lỗi tra cứu: {ex.Message}");
                }
            });
        }

        public async Task<AdComputerInfoModel?> LookupAdComputerAsync(string computerName)
        {
            return await Task.Run(() =>
            {
                try
                {
                    if (computerName.Contains("\\")) computerName = computerName.Split('\\').Last();

                    PrincipalContext? ctx = null;
                    try { ctx = new PrincipalContext(ContextType.Domain, "hoangphuc.bd"); }
                    catch { ctx = new PrincipalContext(ContextType.Domain); }

                    using (ctx)
                    {
                        ComputerPrincipal? computer = null;
                        try
                        {
                            computer = ComputerPrincipal.FindByIdentity(ctx, computerName);
                        }
                        catch (Exception innerEx)
                        {
                            if (innerEx.Message.Contains("user name or password is incorrect", StringComparison.OrdinalIgnoreCase))
                            {
                                throw new Exception("Bạn đang chạy Tool bằng tài khoản Local. Hãy chạy bằng tài khoản Domain (VD: HOANGPHUC\\Admin) để tra cứu AD.");
                            }
                            throw;
                        }

                        if (computer == null) return null;
                        var de = computer.GetUnderlyingObject() as System.DirectoryServices.DirectoryEntry;
                        
                        var lastLogon = de?.Properties["lastLogonTimestamp"]?.Value;
                        DateTime? lastLogonDt = null;
                        if (lastLogon != null)
                        {
                            try
                            {
                                long lgLong = 0;
                                if (lastLogon is long l) lgLong = l;
                                else if (lastLogon is string s && long.TryParse(s, out var p)) lgLong = p;
                                // Handle COM objects like IADsLargeInteger
                                else
                                {
                                    var highPart = (int)(lastLogon.GetType().InvokeMember("HighPart", System.Reflection.BindingFlags.GetProperty, null, lastLogon, null) ?? 0);
                                    var lowPart = (int)(lastLogon.GetType().InvokeMember("LowPart", System.Reflection.BindingFlags.GetProperty, null, lastLogon, null) ?? 0);
                                    lgLong = ((long)highPart << 32) + (uint)lowPart;
                                }
                                if (lgLong > 0)
                                    lastLogonDt = DateTime.FromFileTime(lgLong);
                            }
                            catch { }
                        }

                        return new AdComputerInfoModel
                        {
                            ComputerName = computer.Name ?? "",
                            OrganizationalUnit = computer.DistinguishedName?.Replace("CN=" + computer.Name + ",", "") ?? "",
                            LastLogon = lastLogonDt?.ToString("dd/MM/yyyy HH:mm") ?? "N/A",
                            OperatingSystem = de?.Properties["operatingSystem"]?.Value?.ToString() ?? "N/A"
                        };
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning(ex, "AD Computer lookup failed for {ComputerName}", computerName);
                    throw new Exception($"Lỗi tra cứu: {ex.Message}");
                }
            });
        }

        // ---- Server Management ----
        public List<ServerEntryModel> GetServerList()
        {
            try
            {
                if (!File.Exists(_serverListPath)) return new List<ServerEntryModel>();
                var json = File.ReadAllText(_serverListPath);
                return JsonSerializer.Deserialize<List<ServerEntryModel>>(json) ?? new List<ServerEntryModel>();
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error reading server list");
                return new List<ServerEntryModel>();
            }
        }

        public void SaveServerList(List<ServerEntryModel> servers)
        {
            try
            {
                var dir = Path.GetDirectoryName(_serverListPath)!;
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                var json = JsonSerializer.Serialize(servers, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(_serverListPath, json);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error saving server list");
            }
        }

        public async Task<string> PingServerAsync(string ipAddress)
        {
            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(ipAddress, 3000);
                return reply.Status == IPStatus.Success
                    ? $"✅ Online — {reply.RoundtripTime}ms"
                    : $"❌ Offline ({reply.Status})";
            }
            catch (Exception ex)
            {
                return $"❌ Lỗi: {ex.Message}";
            }
        }

        public async Task<string> ExecuteTracerouteAsync(string ipOrDomain, IProgress<string> progress)
        {
            try
            {
                var psi = new ProcessStartInfo
                {
                    FileName = "tracert",
                    Arguments = $"-d -h 15 -w 1000 {ipOrDomain}",
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    StandardOutputEncoding = Encoding.UTF8
                };

                using var process = new Process { StartInfo = psi };
                var output = new StringBuilder();

                process.OutputDataReceived += (_, e) =>
                {
                    if (e.Data != null)
                    {
                        output.AppendLine(e.Data);
                        progress.Report(e.Data + "\n");
                    }
                };

                process.ErrorDataReceived += (_, e) =>
                {
                    if (e.Data != null)
                    {
                        string err = "[ERR] " + e.Data;
                        output.AppendLine(err);
                        progress.Report(err + "\n");
                    }
                };

                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();

                await process.WaitForExitAsync();

                if (process.ExitCode == 0)
                {
                    progress.Report("\n[Hoàn tất Traceroute]");
                }
                else
                {
                    progress.Report($"\n[Lỗi] Lệnh kết thúc với mã lỗi: {process.ExitCode}");
                }

                return output.ToString();
            }
            catch (Exception ex)
            {
                progress.Report($"\n❌ Lỗi hệ thống: {ex.Message}");
                return $"Lỗi: {ex.Message}";
            }
        }

        public async Task<bool> TestTcpPortAsync(string ipAddress, int port)
        {
            try
            {
                using var client = new TcpClient();
                var connectTask = client.ConnectAsync(ipAddress, port);
                if (await Task.WhenAny(connectTask, Task.Delay(3000)) == connectTask)
                {
                    return client.Connected;
                }
                return false;
            }
            catch
            {
                return false;
            }
        }

        public void OpenRdp(string ipAddress)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "mstsc",
                    Arguments = $"/v:{ipAddress}",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Cannot open RDP for {IpAddress}", ipAddress);
                throw;
            }
        }

        private static async Task<string> RunCommandAsync(string fileName, string args)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = args,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8
            };
            using var process = new Process { StartInfo = psi };
            var output = new StringBuilder();
            process.OutputDataReceived += (_, e) => { if (e.Data != null) output.AppendLine(e.Data); };
            process.ErrorDataReceived += (_, e) => { if (e.Data != null) output.AppendLine("[ERR] " + e.Data); };
            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            await process.WaitForExitAsync();
            return output.ToString();
        }

        // ---- Drive Letter Management ----

        /// <summary>
        /// Lấy danh sách partition CÓ drive letter (để gỡ).
        /// Bảo vệ ổ hệ thống (C).
        /// </summary>
        public async Task<List<DrivePartitionModel>> GetPartitionsWithLetterAsync()
        {
            var script = @"
Get-Partition | Where-Object { $_.DriveLetter -and $_.DriveLetter -ne [char]0 -and $_.Type -notin @('System','Reserved','Recovery') } |
ForEach-Object {
    $sizeGB = [math]::Round($_.Size / 1GB, 2)
    $vol = Get-Volume -DriveLetter $_.DriveLetter -ErrorAction SilentlyContinue
    $label = if ($vol) { $vol.FileSystemLabel } else { '' }
    '{0}|{1}|{2}|{3}|{4}|{5}' -f $_.DiskNumber, $_.PartitionNumber, $_.DriveLetter, $sizeGB, $_.Type, $label
}";
            var output = await RunPowerShellScriptAsync(script);
            return ParsePartitionOutput(output);
        }

        /// <summary>
        /// Lấy danh sách partition KHÔNG có drive letter (để gán lại).
        /// </summary>
        public async Task<List<DrivePartitionModel>> GetUnassignedPartitionsAsync()
        {
            var script = @"
Get-Partition | Where-Object { (-not $_.DriveLetter -or $_.DriveLetter -eq [char]0) -and $_.Type -notin @('System','Reserved','Recovery') -and $_.Size -gt 50MB } |
ForEach-Object {
    $sizeGB = [math]::Round($_.Size / 1GB, 2)
    '{0}|{1}||{2}|{3}|' -f $_.DiskNumber, $_.PartitionNumber, $sizeGB, $_.Type
}";
            var output = await RunPowerShellScriptAsync(script);
            return ParsePartitionOutput(output);
        }

        /// <summary>
        /// Gỡ drive letter (ẩn ổ đĩa khỏi This PC).
        /// whatIfMode = true → chỉ mô phỏng, không thay đổi thật.
        /// Bảo vệ ổ C tuyệt đối.
        /// </summary>
        public async Task<string> RemoveDriveLetterAsync(string driveLetter, bool whatIfMode)
        {
            var letter = driveLetter.Trim().ToUpper().TrimEnd(':');
            if (letter.Length != 1 || !char.IsLetter(letter[0]))
                return "❌ Ký tự drive letter không hợp lệ.";

            var systemDrive = Environment.GetEnvironmentVariable("SystemDrive")?.TrimEnd(':')?.ToUpper() ?? "C";
            if (letter == systemDrive)
                return "❌ BỎ QUA — Đây là ổ hệ thống, không được phép gỡ.";

            if (whatIfMode)
            {
                var checkScript = $@"
$p = Get-Partition -DriveLetter '{letter}' -ErrorAction SilentlyContinue
if (-not $p) {{ Write-Output 'KHONG_TIM_THAY' }}
elseif ($p.Type -in @('System','Reserved','Recovery')) {{ Write-Output 'BO_QUA_PARTITION_HE_THONG' }}
else {{ Write-Output 'MO_PHONG_OK|Disk {letter}=$($p.DiskNumber)|Part=$($p.PartitionNumber)|Size=$([math]::Round($p.Size/1GB,2))GB' }}
";
                var result = (await RunPowerShellScriptAsync(checkScript)).Trim();
                if (result.Contains("KHONG_TIM_THAY"))
                    return $"❌ Không tìm thấy ổ {letter}: trên máy này.";
                if (result.Contains("BO_QUA_PARTITION_HE_THONG"))
                    return $"⚠ BỎ QUA — Partition loại hệ thống, không gỡ được.";
                return $"✅ MÔ PHỎNG — Sẽ gỡ letter {letter}: nếu chạy thật. ({result})";
            }
            else
            {
                var removeScript = $@"
$p = Get-Partition -DriveLetter '{letter}' -ErrorAction Stop
if ($p.Type -in @('System','Reserved','Recovery')) {{ Write-Output 'BO_QUA - Partition he thong' }}
else {{
    Remove-PartitionAccessPath -DiskNumber $p.DiskNumber -PartitionNumber $p.PartitionNumber -AccessPath '{letter}:\' -ErrorAction Stop
    Write-Output 'THANH_CONG - Da go letter {letter}: (can restart may de hoan tat)'
}}
";
                try
                {
                    var result = (await RunPowerShellScriptAsync(removeScript)).Trim();
                    Log.Information("Drive letter removed: {Letter} → {Result}", letter, result);
                    return result.Contains("THANH_CONG")
                        ? $"✅ THÀNH CÔNG — Đã gỡ letter {letter}: (cần restart máy để ổ biến mất hoàn toàn khỏi This PC)"
                        : $"⚠ {result}";
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error removing drive letter {Letter}", letter);
                    return $"❌ LỖI: {ex.Message}";
                }
            }
        }

        /// <summary>
        /// Gán lại drive letter cho partition đã bị gỡ trước đó.
        /// </summary>
        public async Task<string> AssignDriveLetterAsync(int diskNumber, int partitionNumber, string letter)
        {
            letter = letter.Trim().ToUpper().TrimEnd(':');
            if (letter.Length != 1 || !char.IsLetter(letter[0]))
                return "❌ Ký tự drive letter không hợp lệ.";

            var systemDrive = Environment.GetEnvironmentVariable("SystemDrive")?.TrimEnd(':')?.ToUpper() ?? "C";
            if (letter == systemDrive)
                return "❌ BỎ QUA — Không được gán đè lên ổ hệ thống.";

            var script = $@"
$daDung = Get-Volume -ErrorAction SilentlyContinue | Where-Object {{ $_.DriveLetter -eq '{letter}' }}
if ($daDung) {{ Write-Output 'DA_DUNG - Letter {letter}: dang duoc su dung boi o dia khac' }}
else {{
    Add-PartitionAccessPath -DiskNumber {diskNumber} -PartitionNumber {partitionNumber} -AccessPath '{letter}:\' -ErrorAction Stop
    Write-Output 'THANH_CONG - Da gan letter {letter}: cho Disk {diskNumber} Partition {partitionNumber}'
}}
";
            try
            {
                var result = (await RunPowerShellScriptAsync(script)).Trim();
                Log.Information("Drive letter assigned: {Letter} → Disk {Disk} Part {Part} → {Result}",
                    letter, diskNumber, partitionNumber, result);
                return result.Contains("THANH_CONG")
                    ? $"✅ THÀNH CÔNG — Đã gán letter {letter}: cho Disk {diskNumber} Partition {partitionNumber}"
                    : $"⚠ {result}";
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Error assigning drive letter {Letter}", letter);
                return $"❌ LỖI: {ex.Message}";
            }
        }

        private static async Task<string> RunPowerShellScriptAsync(string script)
        {
            return await RunCommandAsync("powershell.exe",
                $"-NoProfile -ExecutionPolicy Bypass -Command \"{script.Replace("\"", "\\\"")}\"");
        }

        private static List<DrivePartitionModel> ParsePartitionOutput(string output)
        {
            var list = new List<DrivePartitionModel>();
            foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var parts = line.Trim().Split('|');
                if (parts.Length < 5) continue;
                list.Add(new DrivePartitionModel
                {
                    DiskNumber = int.TryParse(parts[0], out var d) ? d : 0,
                    PartitionNumber = int.TryParse(parts[1], out var p) ? p : 0,
                    DriveLetter = parts[2],
                    SizeDisplay = parts[3] + " GB",
                    PartitionType = parts[4],
                    Label = parts.Length > 5 ? parts[5] : ""
                });
            }
            return list;
        }

        public async Task<string> AddRevitRouteAsync(string targetNetwork, string subnetMask)
        {
            return await Task.Run(() =>
            {
                try
                {
                    // 1. Find LAN Adapter
                    var interfaces = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces();
                    System.Net.NetworkInformation.NetworkInterface? bestNic = null;
                    System.Net.NetworkInformation.GatewayIPAddressInformation? bestGateway = null;

                    string[] virtualKeywords = { "HMA", "VPN", "WireGuard", "TAP", "TUN", "VMware", "Virtual", "Hyper-V", "Loopback" };

                    foreach (var nic in interfaces)
                    {
                        if (nic.OperationalStatus != System.Net.NetworkInformation.OperationalStatus.Up)
                            continue;

                        bool isVirtual = false;
                        foreach (var kw in virtualKeywords)
                        {
                            if (nic.Description.Contains(kw, StringComparison.OrdinalIgnoreCase) || 
                                nic.Name.Contains(kw, StringComparison.OrdinalIgnoreCase))
                            {
                                isVirtual = true;
                                break;
                            }
                        }

                        if (isVirtual) continue;

                        var ipProps = nic.GetIPProperties();
                        var gateway = ipProps.GatewayAddresses.FirstOrDefault(g => g.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);

                        if (gateway != null)
                        {
                            bestNic = nic;
                            bestGateway = gateway;
                            break;
                        }
                    }

                    if (bestNic == null || bestGateway == null)
                    {
                        return "Lỗi: Không tìm thấy mạng LAN/Wifi chính (hoặc không có Gateway). Vui lòng kiểm tra kết nối mạng công ty.";
                    }

                    int interfaceIndex = bestNic.GetIPProperties().GetIPv4Properties().Index;
                    string gatewayIp = bestGateway.Address.ToString();

                    string log = $"Đã tìm thấy Gateway mạng thực: {gatewayIp} (Interface {interfaceIndex} - {bestNic.Name})\n";

                    // 2. Add Route via Process
                    string args = $"/c route -p add {targetNetwork} mask {subnetMask} {gatewayIp} IF {interfaceIndex}";
                    
                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = args,
                        UseShellExecute = true,
                        Verb = "runas",
                        CreateNoWindow = true,
                        WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                    };

                    using (var process = System.Diagnostics.Process.Start(psi))
                    {
                        process?.WaitForExit();
                        if (process?.ExitCode == 0)
                        {
                            log += $"Đã thêm thành công định tuyến (Route) tĩnh cho {targetNetwork}!\nLệnh: route -p add {targetNetwork} mask {subnetMask} {gatewayIp}";
                        }
                        else
                        {
                            log += $"Lỗi khi thêm định tuyến (Exit Code: {process?.ExitCode}).\nLệnh: route -p add {targetNetwork} mask {subnetMask} {gatewayIp}";
                        }
                    }

                    return log;
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    return "Lỗi: Bạn đã từ chối quyền Administrator (UAC). Vui lòng chọn Yes để thêm Route.";
                }
                catch (Exception ex)
                {
                    return $"Lỗi hệ thống: {ex.Message}";
                }
            });
        }

        public async Task<string> RemoveRevitRouteAsync(string targetNetwork)
        {
            return await Task.Run(() =>
            {
                try
                {
                    string args = $"/c route delete {targetNetwork}";
                    
                    var psi = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "cmd.exe",
                        Arguments = args,
                        UseShellExecute = true,
                        Verb = "runas",
                        CreateNoWindow = true,
                        WindowStyle = System.Diagnostics.ProcessWindowStyle.Hidden
                    };

                    using (var process = System.Diagnostics.Process.Start(psi))
                    {
                        process?.WaitForExit();
                        if (process?.ExitCode == 0)
                        {
                            return $"Đã gỡ (Xóa) thành công định tuyến cho mạng {targetNetwork}!";
                        }
                        else
                        {
                            return $"Lỗi khi gỡ định tuyến (Exit Code: {process?.ExitCode}). Có thể Route không tồn tại.";
                        }
                    }
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    return "Lỗi: Bạn đã từ chối quyền Administrator (UAC). Vui lòng chọn Yes để gỡ Route.";
                }
                catch (Exception ex)
                {
                    return $"Lỗi hệ thống: {ex.Message}";
                }
            });
        }

        public async Task<List<RouteItemModel>> GetActiveRoutesAsync()
        {
            var routes = new List<RouteItemModel>();
            var output = await RunCommandAsync("route", "print -4");
            
            var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            bool isActiveRoutesSection = false;
            bool isPersistentRoutesSection = false;

            foreach (var line in lines)
            {
                var trimmed = line.Trim();
                
                if (trimmed.StartsWith("Active Routes:"))
                {
                    isActiveRoutesSection = true;
                    isPersistentRoutesSection = false;
                    continue;
                }
                
                if (trimmed.StartsWith("Persistent Routes:"))
                {
                    isActiveRoutesSection = false;
                    isPersistentRoutesSection = true;
                    continue;
                }
                
                if (trimmed.StartsWith("=====") || trimmed.StartsWith("Network Destination") || trimmed.StartsWith("Network Address"))
                    continue;

                // Parse Active routes
                if (isActiveRoutesSection)
                {
                    var parts = trimmed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 5)
                    {
                        routes.Add(new RouteItemModel
                        {
                            NetworkDestination = parts[0],
                            Netmask = parts[1],
                            Gateway = parts[2],
                            Interface = parts[3],
                            Metric = parts[4],
                            Type = "Active"
                        });
                    }
                }
                
                // Parse Persistent routes
                if (isPersistentRoutesSection)
                {
                    if (trimmed == "None") continue;
                    
                    var parts = trimmed.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 4)
                    {
                        routes.Add(new RouteItemModel
                        {
                            NetworkDestination = parts[0],
                            Netmask = parts[1],
                            Gateway = parts[2],
                            Metric = parts[3],
                            Interface = "N/A",
                            Type = "Persistent"
                        });
                    }
                }
            }

            return routes.OrderBy(r => r.NetworkDestination).ToList();
        }
    }
}

