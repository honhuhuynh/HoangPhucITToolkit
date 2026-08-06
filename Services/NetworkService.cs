using System.IO;
using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Serilog;
using System.Diagnostics;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Net;
using System.Text.Json;

namespace HoangPhucITToolkit.Services
{
    public class NetworkService : INetworkService
    {
        private static readonly HttpClient _httpClient = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };

        public async Task<List<NetworkAdapterModel>> GetNetworkAdaptersAsync()
        {
            return await Task.Run(async () =>
            {
                var adapters = new List<NetworkAdapterModel>();
                try
                {
                    // Get adapter base details using PowerShell to include disabled ones
                    var psi = new ProcessStartInfo
                    {
                        FileName = "powershell",
                        Arguments = "-NoProfile -Command \"Get-NetAdapter | Select-Object Name, Status, InterfaceDescription, MacAddress | ConvertTo-Json\"",
                        RedirectStandardOutput = true,
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        StandardOutputEncoding = Encoding.UTF8
                    };

                    using var process = Process.Start(psi);
                    if (process == null) return adapters;
                    string output = await process.StandardOutput.ReadToEndAsync();
                    await process.WaitForExitAsync();

                    var psAdapters = new List<PsAdapter>();
                    if (!string.IsNullOrWhiteSpace(output))
                    {
                        try
                        {
                            if (output.Trim().StartsWith("["))
                                psAdapters = JsonSerializer.Deserialize<List<PsAdapter>>(output) ?? new List<PsAdapter>();
                            else
                            {
                                var single = JsonSerializer.Deserialize<PsAdapter>(output);
                                if (single != null) psAdapters.Add(single);
                            }
                        }
                        catch { }
                    }

                    // Get IP info from NetworkInterface
                    var activeInterfaces = NetworkInterface.GetAllNetworkInterfaces();

                    foreach (var psAdapter in psAdapters)
                    {
                        string friendlyStatus = psAdapter.Status switch
                        {
                            "Up" => "Đang kết nối",
                            "Disabled" => "Bị vô hiệu hóa",
                            "Not Present" => "Bị vô hiệu hóa (Not Present)",
                            "Disconnected" => "Ngắt kết nối (Cáp)",
                            _ => psAdapter.Status ?? "Không xác định"
                        };

                        var model = new NetworkAdapterModel
                        {
                            Name = psAdapter.Name ?? "",
                            Status = friendlyStatus,
                            Type = GetAdapterType(NetworkInterfaceType.Ethernet, psAdapter.InterfaceDescription ?? ""),
                            MacAddress = psAdapter.MacAddress?.Replace("-", ":") ?? ""
                        };

                        // Merge IP if it's active
                        var iface = activeInterfaces.FirstOrDefault(i => i.Name == model.Name);
                        if (iface != null)
                        {
                            model.Type = GetAdapterType(iface.NetworkInterfaceType, iface.Description);
                            var props = iface.GetIPProperties();

                            // IPv4
                            foreach (var ua in props.UnicastAddresses)
                            {
                                if (ua.Address.AddressFamily == AddressFamily.InterNetwork)
                                {
                                    model.IPv4 = ua.Address.ToString();
                                    model.SubnetMask = ua.IPv4Mask?.ToString() ?? "N/A";
                                    break;
                                }
                            }

                            // Gateway
                            var gw = props.GatewayAddresses.FirstOrDefault(g => g.Address.AddressFamily == AddressFamily.InterNetwork);
                            model.DefaultGateway = gw?.Address.ToString() ?? "N/A";

                            // DNS
                            var dnsAddresses = props.DnsAddresses
                                .Where(d => d.AddressFamily == AddressFamily.InterNetwork)
                                .Select(d => d.ToString());
                            model.DnsServers = string.Join(", ", dnsAddresses);
                            if (string.IsNullOrEmpty(model.DnsServers)) model.DnsServers = "N/A";
                        }

                        adapters.Add(model);
                    }
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Error fetching network adapters");
                }
                return adapters;
            });
        }

        private class PsAdapter
        {
            public string? Name { get; set; }
            public string? Status { get; set; }
            public string? InterfaceDescription { get; set; }
            public string? MacAddress { get; set; }
        }

        public async Task<string> GetPublicIpAsync()
        {
            try
            {
                return await _httpClient.GetStringAsync("https://api.ipify.org");
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Cannot get public IP");
                return "Không thể lấy IP công cộng (kiểm tra kết nối internet)";
            }
        }

        public async Task<string> PingHostAsync(string host)
        {
            try
            {
                using var ping = new Ping();
                var results = new List<string>();
                int lost = 0;
                for (int i = 0; i < 4; i++)
                {
                    var reply = await ping.SendPingAsync(host, 2000);
                    if (reply.Status == IPStatus.Success)
                        results.Add($"Reply from {reply.Address}: time={reply.RoundtripTime}ms");
                    else
                    {
                        results.Add($"Request timeout");
                        lost++;
                    }
                    await Task.Delay(200);
                }
                results.Add($"\nKết quả: 4 gói / {4 - lost} nhận / {lost} mất ({lost * 25}% packet loss)");
                return string.Join("\n", results);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Ping error to {Host}", host);
                return $"Lỗi ping: {ex.Message}";
            }
        }

        public async Task RunPingContinuousAsync(string host, Action<string> onOutput, CancellationToken token)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "ping",
                Arguments = $"-t {host}",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8
            };

            using var process = new Process { StartInfo = psi };
            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data != null) onOutput(e.Data);
            };
            
            process.Start();
            process.BeginOutputReadLine();

            try
            {
                // Wait indefinitely until cancellation is requested
                await Task.Delay(-1, token);
            }
            catch (TaskCanceledException)
            {
                try { process.Kill(); } catch { }
            }
        }

        public async Task<SpeedtestResultModel> RunSpeedtestAsync()
        {
            var result = new SpeedtestResultModel();
            string basePath = Path.GetDirectoryName(Environment.ProcessPath) ?? AppDomain.CurrentDomain.BaseDirectory;
            string exePath = Path.Combine(basePath, "Resources", "Speedtest", "speedtest.exe");
            if (!File.Exists(exePath))
            {
                result.ErrorMessage = "Lỗi: Không tìm thấy speedtest.exe trong thư mục cài đặt.";
                return result;
            }

            try
            {
                string jsonOutput = await RunCommandAsync(exePath, "--accept-license --accept-gdpr -f json");
                if (string.IsNullOrWhiteSpace(jsonOutput))
                {
                    result.ErrorMessage = "Không nhận được phản hồi từ máy chủ Ookla.";
                    return result;
                }

                using var doc = System.Text.Json.JsonDocument.Parse(jsonOutput);
                var root = doc.RootElement;

                if (root.TryGetProperty("ping", out var pingProp))
                {
                    result.Ping = pingProp.TryGetProperty("latency", out var latencyProp) ? Math.Round(latencyProp.GetDouble(), 2) : 0;
                    result.Jitter = pingProp.TryGetProperty("jitter", out var jitterProp) ? Math.Round(jitterProp.GetDouble(), 2) : 0;
                }
                
                if (root.TryGetProperty("download", out var downloadProp) && downloadProp.TryGetProperty("bandwidth", out var downBandwidthProp))
                {
                    result.DownloadSpeedMbps = Math.Round((downBandwidthProp.GetDouble() * 8) / 1000000.0, 2);
                }

                if (root.TryGetProperty("upload", out var uploadProp) && uploadProp.TryGetProperty("bandwidth", out var upBandwidthProp))
                {
                    result.UploadSpeedMbps = Math.Round((upBandwidthProp.GetDouble() * 8) / 1000000.0, 2);
                }

                if (root.TryGetProperty("packetLoss", out var packetLossProp) && packetLossProp.ValueKind != System.Text.Json.JsonValueKind.Null)
                {
                    result.PacketLoss = Math.Round(packetLossProp.GetDouble(), 2);
                }

                if (root.TryGetProperty("isp", out var ispProp))
                {
                    result.Isp = ispProp.GetString() ?? "";
                }

                if (root.TryGetProperty("server", out var serverProp) && serverProp.TryGetProperty("name", out var serverNameProp))
                {
                    result.ServerName = serverNameProp.GetString() ?? "";
                }

                if (root.TryGetProperty("result", out var resultProp) && resultProp.TryGetProperty("url", out var urlProp))
                {
                    result.ResultUrl = urlProp.GetString() ?? "";
                }

                result.IsSuccess = true;
            }
            catch (Exception ex)
            {
                result.ErrorMessage = "Lỗi khi phân tích dữ liệu Speedtest: " + ex.Message;
            }

            return result;
        }

        public async Task<string> ScanSubnetAsync(string baseIp, IProgress<string> progress)
        {
            var sb = new StringBuilder();
            var tasks = new List<Task>();
            var activeIps = new System.Collections.Concurrent.ConcurrentBag<string>();

            var parts = baseIp.Split('.');
            if (parts.Length == 4)
                baseIp = $"{parts[0]}.{parts[1]}.{parts[2]}";

            progress?.Report($"Đang quét dải {baseIp}.1 đến {baseIp}.254...\n");

            for (int i = 1; i <= 254; i++)
            {
                var ip = $"{baseIp}.{i}";
                tasks.Add(Task.Run(async () =>
                {
                    using var ping = new Ping();
                    try
                    {
                        var reply = await ping.SendPingAsync(ip, 500);
                        if (reply.Status == IPStatus.Success)
                        {
                            activeIps.Add(ip);
                            progress?.Report($"[+] {ip} - Đang hoạt động ({reply.RoundtripTime}ms)\n");
                        }
                    }
                    catch { }
                }));
            }

            await Task.WhenAll(tasks);
            var sorted = activeIps.OrderBy(ip => int.Parse(ip.Split('.')[3])).ToList();
            sb.AppendLine("--- KẾT QUẢ QUÉT ---");
            sb.AppendLine($"Tìm thấy {sorted.Count} thiết bị đang hoạt động:");
            foreach (var ip in sorted)
            {
                sb.AppendLine(ip);
            }
            return sb.ToString();
        }

        public async Task<string> TraceRouteAsync(string host, IProgress<string> progress)
        {
            var psi = new ProcessStartInfo
            {
                FileName = "tracert",
                Arguments = host,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                StandardOutputEncoding = Encoding.UTF8
            };

            using var process = new Process { StartInfo = psi };
            var sb = new StringBuilder();
            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    sb.AppendLine(e.Data);
                    progress?.Report(e.Data + "\n");
                }
            };
            
            process.Start();
            process.BeginOutputReadLine();
            await process.WaitForExitAsync();
            return sb.ToString();
        }

        public async Task<List<WifiProfileModel>> GetWifiProfilesAsync()
        {
            var profiles = new List<WifiProfileModel>();
            var output = await RunCommandAsync("netsh", "wlan show profile");
            var profileNames = new List<string>();
            foreach (var line in output.Split('\n'))
            {
                if (line.Contains("All User Profile") || line.Contains("Hồ sơ Mọi Người dùng"))
                {
                    var parts = line.Split(':');
                    if (parts.Length > 1)
                    {
                        profileNames.Add(parts[1].Trim());
                    }
                }
            }

            foreach (var name in profileNames)
            {
                var details = await RunCommandAsync("netsh", $"wlan show profile name=\"{name}\" key=clear");
                string pass = "Trống";
                foreach (var line in details.Split('\n'))
                {
                    if (line.Contains("Key Content") || line.Contains("Nội dung Chính"))
                    {
                        var parts = line.Split(':');
                        if (parts.Length > 1)
                        {
                            pass = parts[1].Trim();
                            break;
                        }
                    }
                }
                profiles.Add(new WifiProfileModel { Ssid = name, Password = pass });
            }
            return profiles;
        }

        public async Task<string> ScanPortsAsync(string host, int[] ports)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"Đang quét port cho {host}...\n");
            foreach (var port in ports)
            {
                using var client = new TcpClient();
                try
                {
                    var connectTask = client.ConnectAsync(host, port);
                    var timeoutTask = Task.Delay(1000);
                    if (await Task.WhenAny(connectTask, timeoutTask) == connectTask)
                    {
                        sb.AppendLine($"[+] Port {port}: MỞ (OPEN)");
                    }
                    else
                    {
                        sb.AppendLine($"[-] Port {port}: ĐÓNG (CLOSED / TIMEOUT)");
                    }
                }
                catch
                {
                    sb.AppendLine($"[-] Port {port}: ĐÓNG (CLOSED)");
                }
            }
            return sb.ToString();
        }

        public async Task<string> NsLookupAsync(string host)
        {
            var sb = new StringBuilder();
            try
            {
                var addresses = await Dns.GetHostAddressesAsync(host);
                sb.AppendLine($"Kết quả phân giải DNS cho: {host}");
                foreach (var address in addresses)
                {
                    sb.AppendLine($"- IP: {address}");
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine($"Lỗi phân giải DNS: {ex.Message}");
            }
            return sb.ToString();
        }

        public async Task<string> FlushDnsAsync()
        {
            return await RunCommandAsync("ipconfig", "/flushdns");
        }

        public async Task<string> RenewIpAsync()
        {
            var release = await RunCommandAsync("ipconfig", "/release");
            await Task.Delay(1000);
            var renew = await RunCommandAsync("ipconfig", "/renew");
            return $"--- Release ---\n{release}\n--- Renew ---\n{renew}";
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
            process.Start();
            process.BeginOutputReadLine();
            await process.WaitForExitAsync();
            return output.ToString();
        }

        private static string GetAdapterType(NetworkInterfaceType type, string description)
        {
            var desc = description.ToLowerInvariant();
            if (desc.Contains("wi-fi") || desc.Contains("wifi") || desc.Contains("wireless") || type == NetworkInterfaceType.Wireless80211)
                return "Wi-Fi";
            if (desc.Contains("vpn") || desc.Contains("tap") || desc.Contains("tun"))
                return "VPN";
            if (type == NetworkInterfaceType.Ethernet)
                return "Ethernet";
            return type.ToString();
        }

        private static string FormatMac(string rawMac)
        {
            if (rawMac.Length == 12)
                return string.Join("-", Enumerable.Range(0, 6).Select(i => rawMac.Substring(i * 2, 2)));
            return rawMac;
        }

        public async Task ToggleAdapterAsync(string adapterName, bool enable)
        {
            await Task.Run(() =>
            {
                try
                {
                    var action = enable ? "Enable-NetAdapter" : "Disable-NetAdapter";
                    var processInfo = new ProcessStartInfo
                    {
                        FileName = "powershell",
                        Arguments = $"-Command \"{action} -Name '{adapterName}' -Confirm:$false\"",
                        UseShellExecute = true,
                        Verb = "runas",
                        CreateNoWindow = true,
                        WindowStyle = ProcessWindowStyle.Hidden
                    };
                    var process = Process.Start(processInfo);
                    process?.WaitForExit();
                }
                catch (Exception ex)
                {
                    Log.Error(ex, $"Error toggling network adapter {adapterName}");
                }
            });
        }
    }
}
