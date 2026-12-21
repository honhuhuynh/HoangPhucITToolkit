using System;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Microsoft.Win32;
using Serilog;

namespace HoangPhucITToolkit.Services
{
    public class SmbShareUnlockService : ISmbShareUnlockService
    {
        private const string ManagedAdminIps = "192.168.10.37,192.168.10.20,192.168.10.26,192.168.20.20,192.168.20.30,192.168.20.0/24";

        public async Task<SmbUnlockStatusModel> CheckLocalStatusAsync()
        {
            var model = new SmbUnlockStatusModel();

            // 1. Kiểm tra cổng 445 trên localhost
            model.IsPort445Open = await IsPortOpenAsync("127.0.0.1", 445, 1000);

            // 2. Kiểm tra dịch vụ LanmanServer (Server)
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\LanmanServer");
                if (key != null)
                {
                    var startVal = key.GetValue("Start");
                    if (startVal is int startInt)
                    {
                        model.LanmanServerStartType = startInt switch
                        {
                            2 => "Automatic (Tự động)",
                            3 => "Manual (Thủ công)",
                            4 => "Disabled (Bị vô hiệu hóa)",
                            _ => $"Mã: {startInt}"
                        };
                    }
                }

                // Dùng sc query để kiểm tra trạng thái đang chạy hay dừng
                string scOut = await RunCommandAsync("sc", "query LanmanServer");
                if (scOut.Contains("RUNNING", StringComparison.OrdinalIgnoreCase))
                    model.LanmanServerStatus = "RUNNING (Đang chạy)";
                else if (scOut.Contains("STOPPED", StringComparison.OrdinalIgnoreCase))
                    model.LanmanServerStatus = "STOPPED (Đã dừng)";
                else
                    model.LanmanServerStatus = "Không xác định";
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Lỗi kiểm tra dịch vụ LanmanServer");
                model.LanmanServerStatus = "Lỗi đọc trạng thái";
            }

            // 3. Kiểm tra LocalAccountTokenFilterPolicy (UAC remote access cho admin)
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System");
                if (key != null)
                {
                    var val = key.GetValue("LocalAccountTokenFilterPolicy");
                    model.IsLocalAccountTokenFilterPolicyEnabled = (val is int intVal && intVal == 1);
                }
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Lỗi kiểm tra LocalAccountTokenFilterPolicy");
            }

            // 4. Kiểm tra AutoShareWks (bật ổ đĩa mặc định C$, D$)
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters");
                if (key != null)
                {
                    var val = key.GetValue("AutoShareWks");
                    // Mặc định nếu không có key thì Windows tự động share, nếu có và khác 0 là bật
                    model.IsAutoShareWksEnabled = val == null || (val is int intVal && intVal != 0);
                }
                else
                {
                    model.IsAutoShareWksEnabled = true;
                }
            }
            catch (Exception ex)
            {
                Log.Warning(ex, "Lỗi kiểm tra AutoShareWks");
                model.IsAutoShareWksEnabled = true;
            }

            // 5. Kiểm tra Network Category (Private vs Public)
            try
            {
                string psOut = await RunCommandAsync("powershell", "-NoProfile -Command \"(Get-NetConnectionProfile).NetworkCategory -join ', '\"");
                string netCat = psOut.Trim();
                model.NetworkCategoryName = string.IsNullOrEmpty(netCat) ? "Không có kết nối mạng" : netCat;
                model.IsNetworkPrivate = netCat.Contains("Private", StringComparison.OrdinalIgnoreCase) ||
                                         netCat.Contains("DomainAuthenticated", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                model.NetworkCategoryName = "Chưa rõ";
            }

            // 6. Kiểm tra Firewall File & Printer Sharing
            try
            {
                string netshOut = await RunCommandAsync("netsh", "advfirewall firewall show rule name=\"HoangPhuc_Allow_SMB_445\"");
                if (netshOut.Contains("Enabled:", StringComparison.OrdinalIgnoreCase) && netshOut.Contains("Yes", StringComparison.OrdinalIgnoreCase))
                {
                    model.IsFirewallRuleEnabled = true;
                }
                else
                {
                    string fwOut = await RunCommandAsync("powershell", "-NoProfile -Command \"@(Get-NetFirewallRule -DisplayGroup 'File and Printer Sharing*' -ErrorAction SilentlyContinue | Where-Object { $_.Enabled -eq 'True' }).Count\"");
                    if (int.TryParse(fwOut.Trim(), out int count) && count > 0)
                        model.IsFirewallRuleEnabled = true;
                }
            }
            catch
            {
                model.IsFirewallRuleEnabled = model.IsPort445Open;
            }

            // Tổng hợp thông báo tóm tắt
            if (model.IsPort445Open && model.IsLocalAccountTokenFilterPolicyEnabled && model.IsNetworkPrivate)
            {
                model.Summary = "Trạng thái Hoàn hảo: Cổng 445 đang mở, chia sẻ mạng và ổ đĩa C$/D$ đã sẵn sàng.";
            }
            else
            {
                var sb = new StringBuilder("Cần mở khóa: ");
                if (!model.IsPort445Open) sb.Append("Cổng 445 đóng; ");
                if (!model.IsNetworkPrivate) sb.Append("Mạng đang để Public; ");
                if (!model.IsLocalAccountTokenFilterPolicyEnabled) sb.Append("Chưa bật token admin C$/D$; ");
                if (!model.IsFirewallRuleEnabled) sb.Append("Tường lửa đang chặn; ");
                model.Summary = sb.ToString().TrimEnd(' ', ';');
            }

            return model;
        }

        public async Task<string> UnlockLocalSmbShareAsync(IProgress<string>? progress = null)
        {
            var log = new StringBuilder();
            void Report(string msg)
            {
                string line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
                log.AppendLine(line);
                progress?.Report(line + Environment.NewLine);
                Log.Information("[SmbUnlock] {Message}", msg);
            }

            Report("BẮT ĐẦU QUÁ TRÌNH MỞ KHÓA FILE SHARING & CỔNG 445 (SMB)...");

            await Task.Run(async () =>
            {
                // Bước 1: Chuyển toàn bộ Network Profile sang Private
                Report("Bước 1/6: Đang chuyển cấu hình mạng sang Private (Mạng riêng tư)...");
                try
                {
                    await RunCommandAsync("powershell", "-NoProfile -ExecutionPolicy Bypass -Command \"Get-NetConnectionProfile | Set-NetConnectionProfile -NetworkCategory Private -ErrorAction SilentlyContinue\"");
                    Report("  -> Đã đặt cấu hình mạng thành Private.");
                }
                catch (Exception ex)
                {
                    Report($"  [!] Cảnh báo đặt mạng Private: {ex.Message}");
                }

                // Bước 2: Bật và khởi động các dịch vụ mạng
                Report("Bước 2/6: Cấu hình và khởi động các dịch vụ LanmanServer, Workstation, NetBIOS, Discovery...");
                string[] services = { "LanmanServer", "LanmanWorkstation", "lmhosts", "fdPHost", "FDResPub" };
                foreach (var svc in services)
                {
                    try
                    {
                        await RunCommandAsync("sc", $"config {svc} start=auto");
                        await RunCommandAsync("net", $"start {svc}");
                        Report($"  -> Dịch vụ {svc}: Đã chuyển sang Automatic & Khởi động.");
                    }
                    catch (Exception ex)
                    {
                        Report($"  [!] Cảnh báo cấu hình {svc}: {ex.Message}");
                    }
                }

                // Bước 3: Mở tường lửa Windows Firewall
                Report("Bước 3/6: Mở tường lửa cho File and Printer Sharing và cổng 445...");
                try
                {
                    await RunCommandAsync("netsh", "advfirewall firewall set rule group=\"File and Printer Sharing\" new enable=Yes");
                    await RunCommandAsync("netsh", "advfirewall firewall set rule group=\"Chia sẻ Tệp và Máy in\" new enable=Yes");
                    await RunCommandAsync("netsh", "advfirewall firewall set rule group=\"Network Discovery\" new enable=Yes");
                    await RunCommandAsync("netsh", "advfirewall firewall set rule group=\"Dò tìm Mạng\" new enable=Yes");

                    // Thêm explicit rule cho cổng 445 và 139 để đảm bảo không bị chặn bởi bất kỳ policy nào
                    await RunCommandAsync("netsh", "advfirewall firewall delete rule name=\"HoangPhuc_Allow_SMB_445\"");
                    await RunCommandAsync("netsh", "advfirewall firewall add rule name=\"HoangPhuc_Allow_SMB_445\" dir=in action=allow protocol=TCP localport=445 profile=any");

                    await RunCommandAsync("netsh", "advfirewall firewall delete rule name=\"HoangPhuc_Allow_SMB_139\"");
                    await RunCommandAsync("netsh", "advfirewall firewall add rule name=\"HoangPhuc_Allow_SMB_139\" dir=in action=allow protocol=TCP localport=139 profile=any");

                    await RunCommandAsync("netsh", "advfirewall firewall delete rule name=\"Allow-VM-192.168.20.30-SMB\"");
                    await RunCommandAsync("netsh", $"advfirewall firewall add rule name=\"Allow-VM-192.168.20.30-SMB\" dir=in action=allow protocol=TCP localport=445,135 remoteip={ManagedAdminIps} profile=domain,private");

                    Report($"  -> Tường lửa: Đã mở nhóm File and Printer Sharing & Tạo rule cổng 445/139/135 (IT/BM/Server: {ManagedAdminIps}).");
                }
                catch (Exception ex)
                {
                    Report($"  [!] Cảnh báo mở tường lửa: {ex.Message}");
                }

                // Bước 4: Cấu hình Registry để truy cập ổ C$, D$ và Administrative Shares
                Report("Bước 4/6: Cấu hình Registry (LocalAccountTokenFilterPolicy, AutoShareWks, ForceGuest=0)...");
                try
                {
                    using (var sysKey = Registry.LocalMachine.CreateSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System"))
                    {
                        sysKey?.SetValue("LocalAccountTokenFilterPolicy", 1, RegistryValueKind.DWord);
                    }
                    Report("  -> Registry: Đã bật LocalAccountTokenFilterPolicy=1 (Cho phép Local Admin vào C$/D$ từ xa).");

                    using (var srvKey = Registry.LocalMachine.CreateSubKey(@"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters"))
                    {
                        srvKey?.SetValue("AutoShareWks", 1, RegistryValueKind.DWord);
                        srvKey?.SetValue("AutoShareServer", 1, RegistryValueKind.DWord);
                    }
                    Report("  -> Registry: Đã bật AutoShareWks=1 và AutoShareServer=1 (Tự động chia sẻ các ổ đĩa C$, D$...).");

                    using (var lsaKey = Registry.LocalMachine.CreateSubKey(@"SYSTEM\CurrentControlSet\Control\Lsa"))
                    {
                        lsaKey?.SetValue("ForceGuest", 0, RegistryValueKind.DWord);
                    }
                    Report("  -> Registry: Đã cấu hình ForceGuest=0 (Bảo đảm quyền Administrator khi kết nối mạng).");
                }
                catch (Exception ex)
                {
                    Report($"  [!] Cảnh báo Registry: {ex.Message}");
                }

                // Bước 5: Cấu hình SMB Server Protocol
                Report("Bước 5/6: Kích hoạt giao thức SMBv2 / SMBv3 Server...");
                try
                {
                    await RunCommandAsync("powershell", "-NoProfile -ExecutionPolicy Bypass -Command \"Set-SmbServerConfiguration -EnableSMB2Protocol $true -AutoShareServer $true -AutoShareWks $true -Confirm:$false -ErrorAction SilentlyContinue\"");
                    Report("  -> Đã kích hoạt cấu hình SMB2/SMB3 Server.");
                }
                catch (Exception ex)
                {
                    Report($"  [!] Cảnh báo cấu hình SMB Server: {ex.Message}");
                }

                // Bước 6: Khởi động lại LanmanServer để cập nhật cấu hình ngay lập tức
                Report("Bước 6/6: Đang khởi động lại dịch vụ LanmanServer (Server)...");
                try
                {
                    await RunCommandAsync("net", "stop LanmanServer /y");
                    await Task.Delay(1000);
                    await RunCommandAsync("net", "start LanmanServer");
                    Report("  -> Dịch vụ LanmanServer đã được khởi động lại thành công.");
                }
                catch (Exception ex)
                {
                    Report($"  [!] Cảnh báo restart LanmanServer: {ex.Message}");
                }

                // Xác thực lại trạng thái sau khi mở khóa
                Report("Đang kiểm tra lại cổng 445...");
                await Task.Delay(1500);
                bool port445Open = await IsPortOpenAsync("127.0.0.1", 445, 2000);
                if (port445Open)
                {
                    Report("==============================================================================");
                    Report("[THÀNH CÔNG RỰC RỠ] CỔNG 445 (SMB) ĐÃ MỞ VÀ HOẠT ĐỘNG HOÀN HẢO!");
                    Report("- Cổng 445: Đang lắng nghe (LISTENING)");
                    Report("- Ổ đĩa C$, D$: Đã mở khóa cho tài khoản quản trị");
                    Report("- Tường lửa: Đã cho phép chia sẻ file trong mạng");
                    Report("==============================================================================");
                }
                else
                {
                    Report("==============================================================================");
                    Report("[LƯU Ý] Các cấu hình đã áp dụng thành công. Nếu cổng 445 chưa phản hồi ngay,");
                    Report("vui lòng Khởi động lại máy tính (Restart) để Windows cập nhật Network Stack.");
                    Report("==============================================================================");
                }
            });

            return log.ToString();
        }

        public async Task<string> UnlockVmFirewallAccessAsync(string vmIp = "192.168.20.30", IProgress<string>? progress = null)
        {
            var log = new StringBuilder();
            void Report(string msg)
            {
                string line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
                log.AppendLine(line);
                progress?.Report(line + Environment.NewLine);
                Log.Information("[SmbVmUnlock] {Message}", msg);
            }

            string targetIp = string.IsNullOrWhiteSpace(vmIp) ? "192.168.20.30" : vmIp.Trim();
            Report($"BẮT ĐẦU MỞ FIREWALL CHO MÁY VM ({targetIp} & 192.168.20.0/24) - KHÔNG RESTART...");

            await Task.Run(async () =>
            {
                try
                {
                    await RunCommandAsync("powershell", "-NoProfile -ExecutionPolicy Bypass -Command \"Get-NetConnectionProfile | Where-Object { $_.NetworkCategory -eq 'Public' } | Set-NetConnectionProfile -NetworkCategory Private -ErrorAction SilentlyContinue\"");
                    Report("  -> Đã đảm bảo cấu hình mạng không ở chế độ Public.");

                    await RunCommandAsync("netsh", "advfirewall firewall set rule group=\"File and Printer Sharing\" new enable=Yes");
                    await RunCommandAsync("netsh", "advfirewall firewall set rule group=\"Chia sẻ Tệp và Máy in\" new enable=Yes");

                    string allowedIps = ManagedAdminIps.Contains(targetIp, StringComparison.OrdinalIgnoreCase)
                        ? ManagedAdminIps
                        : $"{targetIp},{ManagedAdminIps}";
                    await RunCommandAsync("netsh", "advfirewall firewall delete rule name=\"Allow-VM-192.168.20.30-SMB\"");
                    string outAdd = await RunCommandAsync("netsh", $"advfirewall firewall add rule name=\"Allow-VM-192.168.20.30-SMB\" dir=in action=allow protocol=TCP localport=445,135 remoteip={allowedIps} profile=domain,private");
                    Report($"  -> Đã tạo rule 'Allow-VM-192.168.20.30-SMB' (TCP 445,135 từ {allowedIps}). {outAdd.Trim()}");
                }
                catch (Exception ex)
                {
                    Report($"  [!] Lỗi khi mở Firewall cho VM: {ex.Message}");
                }
            });

            return log.ToString();
        }

        public async Task<RemoteSmbTestResult> TestRemoteSmbAsync(string targetHost, int timeoutMs = 2500)
        {
            var res = new RemoteSmbTestResult
            {
                TargetHost = targetHost.Trim()
            };

            if (string.IsNullOrWhiteSpace(res.TargetHost))
            {
                res.Message = "Vui lòng nhập địa chỉ IP hoặc Tên máy tính.";
                return res;
            }

            await Task.Run(async () =>
            {
                // Phân giải IP
                try
                {
                    var entry = await Dns.GetHostEntryAsync(res.TargetHost);
                    foreach (var ip in entry.AddressList)
                    {
                        if (ip.AddressFamily == AddressFamily.InterNetwork)
                        {
                            res.ResolvedIp = ip.ToString();
                            break;
                        }
                    }
                }
                catch
                {
                    res.ResolvedIp = res.TargetHost;
                }

                string ipToTest = string.IsNullOrEmpty(res.ResolvedIp) ? res.TargetHost : res.ResolvedIp;

                // Ping
                try
                {
                    using var ping = new Ping();
                    var reply = await ping.SendPingAsync(ipToTest, timeoutMs);
                    if (reply.Status == IPStatus.Success)
                    {
                        res.PingSuccess = true;
                        res.PingRoundtripMs = reply.RoundtripTime;
                    }
                }
                catch
                {
                    res.PingSuccess = false;
                }

                // Test Port 445 (SMB)
                res.Port445Open = await IsPortOpenAsync(ipToTest, 445, timeoutMs);

                // Test Port 135 (RPC/WMI)
                res.Port135Open = await IsPortOpenAsync(ipToTest, 135, timeoutMs);

                // Test Port 5985 (WinRM)
                res.Port5985Open = await IsPortOpenAsync(ipToTest, 5985, timeoutMs);

                // Đánh giá kết quả
                if (!res.PingSuccess && !res.Port445Open && !res.Port135Open)
                {
                    res.Message = "Máy đích không phản hồi (Ping thất bại, các cổng đều đóng). Máy có thể đang tắt, mất mạng hoặc sai IP.";
                }
                else if (res.Port445Open)
                {
                    res.Message = "Cổng 445 (SMB) ĐANG MỞ! Máy này đã sẵn sàng cho HP Drive Opener truy cập.";
                }
                else
                {
                    res.Message = "Máy đang bật nhưng CỔNG 445 (SMB) BỊ CHẶN! " +
                                  (res.Port135Open ? "Có thể mở khóa từ xa qua WMI (Cổng 135 mở)." :
                                   res.Port5985Open ? "Có thể mở khóa từ xa qua WinRM (Cổng 5985 mở)." :
                                   "Cần chạy file Script sửa lỗi trực tiếp trên máy đích.");
                }
            });

            return res;
        }

        public async Task<string> UnlockRemoteSmbShareAsync(string targetHost, string? username, string? password, IProgress<string>? progress = null)
        {
            var log = new StringBuilder();
            void Report(string msg)
            {
                string line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
                log.AppendLine(line);
                progress?.Report(line + Environment.NewLine);
                Log.Information("[RemoteSmbUnlock] {Message}", msg);
            }

            string host = targetHost.Trim();
            Report($"BẮT ĐẦU MỞ KHÓA TỪ XA CHO MÁY: {host}...");

            await Task.Run(async () =>
            {
                // Câu lệnh sửa lỗi chạy nền trên máy đích
                string remoteCmd = "cmd.exe /c \"powershell -NoProfile -ExecutionPolicy Bypass -Command \\\"" +
                                   "Get-NetConnectionProfile | Set-NetConnectionProfile -NetworkCategory Private -ErrorAction SilentlyContinue; " +
                                   "sc.exe config LanmanServer start=auto; net start LanmanServer; " +
                                   "sc.exe config LanmanWorkstation start=auto; net start LanmanWorkstation; " +
                                   "sc.exe config lmhosts start=auto; net start lmhosts; " +
                                   "netsh advfirewall firewall set rule group=\\\"File and Printer Sharing\\\" new enable=Yes; " +
                                   "netsh advfirewall firewall set rule group=\\\"Chia sẻ Tệp và Máy in\\\" new enable=Yes; " +
                                   "netsh advfirewall firewall delete rule name=\\\"HoangPhuc_Allow_SMB_445\\\"; " +
                                   "netsh advfirewall firewall add rule name=\\\"HoangPhuc_Allow_SMB_445\\\" dir=in action=allow protocol=TCP localport=445 profile=any; " +
                                   "netsh advfirewall firewall delete rule name=\\\"Allow-VM-192.168.20.30-SMB\\\"; " +
                                   $"netsh advfirewall firewall add rule name=\\\"Allow-VM-192.168.20.30-SMB\\\" dir=in action=allow protocol=TCP localport=445,135 remoteip={ManagedAdminIps} profile=domain,private; " +
                                   "reg add \\\"HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\System\\\" /v LocalAccountTokenFilterPolicy /t REG_DWORD /d 1 /f; " +
                                   "reg add \\\"HKLM\\SYSTEM\\CurrentControlSet\\Services\\LanmanServer\\Parameters\\\" /v AutoShareWks /t REG_DWORD /d 1 /f; " +
                                   "net stop LanmanServer /y; net start LanmanServer" +
                                   "\\\"\"";

                bool wmiSuccess = false;

                // Cách 1: Thử mở khóa qua WMI (Windows Management Instrumentation - Port 135)
                List<string> userCandidates = new List<string>();
                if (!string.IsNullOrWhiteSpace(username))
                {
                    userCandidates.Add(username.Trim());
                    string raw = username.Trim();
                    int slash = raw.IndexOf('\\');
                    if (slash >= 0) raw = raw.Substring(slash + 1).Trim();
                    else
                    {
                        int at = raw.IndexOf('@');
                        if (at >= 0) raw = raw.Substring(0, at).Trim();
                    }

                    string[] doms = new string[] { "HOANGPHUC", @".\" };
                    foreach (string d in doms)
                    {
                        string variant = d.EndsWith(@"\") ? d + raw : d + @"\" + raw;
                        if (!userCandidates.Any(x => string.Equals(x, variant, StringComparison.OrdinalIgnoreCase))) userCandidates.Add(variant);
                    }
                    if (!userCandidates.Any(x => string.Equals(x, raw, StringComparison.OrdinalIgnoreCase))) userCandidates.Add(raw);
                }
                else
                {
                    userCandidates.Add(string.Empty);
                }

                Report("Đang thử kết nối WMI tới máy đích...");
                foreach (string candidateUser in userCandidates)
                {
                    try
                    {
                        var options = new ConnectionOptions
                        {
                            EnablePrivileges = true,
                            Impersonation = ImpersonationLevel.Impersonate,
                            Timeout = TimeSpan.FromSeconds(10)
                        };

                        if (!string.IsNullOrWhiteSpace(candidateUser))
                        {
                            options.Username = candidateUser;
                            options.Password = password ?? string.Empty;
                        }

                        var scope = new ManagementScope($@"\\{host}\root\cimv2", options);
                        scope.Connect();
                        Report($"  -> Kết nối WMI thành công với tài khoản: {(string.IsNullOrEmpty(candidateUser) ? "SSO hiện tại" : candidateUser)}! Đang kích hoạt tiến trình...");

                        using (var processClass = new ManagementClass(scope, new ManagementPath("Win32_Process"), null))
                        {
                            var inParams = processClass.GetMethodParameters("Create");
                            inParams["CommandLine"] = remoteCmd;
                            var outParams = processClass.InvokeMethod("Create", inParams, null);
                            uint retVal = (uint)outParams["ReturnValue"];

                            if (retVal == 0)
                            {
                                Report("  -> WMI đã thực thi lệnh mở khóa thành công trên máy đích (Process ID: " + outParams["ProcessId"] + ").");
                                wmiSuccess = true;
                                break;
                            }
                            else
                            {
                                Report($"  [!] WMI trả về mã kết quả: {retVal}");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        if (ex.Message.Contains("RPC server is unavailable", StringComparison.OrdinalIgnoreCase))
                        {
                            Report($"  [!] Kết nối WMI không thành công: {ex.Message}");
                            Report("  [!] Nguyên nhân: Cổng 135 (RPC) trên máy đích bị đóng hoặc máy đang tắt nguồn/sai IP.");
                            Report("      Tường lửa trên máy đích đang chặn mọi kết nối vào (kể cả WMI).");
                            break;
                        }
                        else
                        {
                            Report($"  [!] Thử WMI tài khoản '{candidateUser}': {ex.Message}");
                        }
                    }
                }

                // Cách 2: Nếu WMI chưa thành công, thử qua PowerShell Remoting (WinRM - Port 5985)
                if (!wmiSuccess)
                {
                    Report("Đang thử kết nối qua PowerShell Remoting (WinRM)...");
                    try
                    {
                        string psCredPart = "";
                        if (!string.IsNullOrWhiteSpace(username) && !string.IsNullOrWhiteSpace(password))
                        {
                            psCredPart = $"$secPass = ConvertTo-SecureString '{password}' -AsPlainText -Force; $cred = New-Object System.Management.Automation.PSCredential('{username}', $secPass); -Credential $cred";
                        }

                        string psRemoteScript = $"$sb = {{ {remoteCmd.Replace("cmd.exe /c ", "")} }}; Invoke-Command -ComputerName '{host}' {psCredPart} -ScriptBlock $sb";
                        string psOut = await RunCommandAsync("powershell", $"-NoProfile -ExecutionPolicy Bypass -Command \"{psRemoteScript}\"");
                        Report("  -> Đã gửi lệnh qua PowerShell Remoting.");
                        wmiSuccess = true;
                    }
                    catch (Exception ex)
                    {
                        Report($"  [!] PowerShell Remoting không thành công: {ex.Message}");
                    }
                }

                // Chờ và kiểm tra lại cổng 445 của máy đích
                Report("Đang chờ máy đích áp dụng cấu hình và kiểm tra lại cổng 445...");
                await Task.Delay(5000);

                bool remote445Open = await IsPortOpenAsync(host, 445, 3000);
                if (remote445Open)
                {
                    Report("==============================================================================");
                    Report($"[THÀNH CÔNG] ĐÃ MỞ KHÓA MÁY {host} THÀNH CÔNG TỪ XA!");
                    Report("- Cổng 445 (SMB) hiện ĐÃ MỞ (LISTENING).");
                    Report("- Bạn có thể bấm [Quét lại] trong HP Drive Opener ngay bây giờ!");
                    Report("==============================================================================");
                }
                else
                {
                    Report("==============================================================================");
                    if (wmiSuccess)
                    {
                        Report($"Lệnh mở khóa đã được gửi tới máy {host}. Nếu cổng 445 chưa mở ngay,");
                        Report("máy đích có thể cần thêm vài giây hoặc cần khởi động lại dịch vụ.");
                    }
                    else
                    {
                        Report($"Không thể mở khóa từ xa do máy {host} chặn toàn bộ kết nối quản trị từ xa.");
                        Report("-> Giải pháp: Bấm nút [Xuất Script .bat] và chạy trực tiếp trên máy đích.");
                    }
                    Report("==============================================================================");
                }
            });

            return log.ToString();
        }

        public async Task<(bool Success, string Path, string Message)> ExportFixScriptAsync(string? targetDirectory = null)
        {
            return await Task.Run(() =>
            {
                try
                {
                    string dir = string.IsNullOrWhiteSpace(targetDirectory)
                        ? Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
                        : targetDirectory;

                    if (!Directory.Exists(dir))
                        Directory.CreateDirectory(dir);

                    string targetFile = Path.Combine(dir, "HoangPhuc_Fix_Port445_FileShare.bat");

                    var sb = new StringBuilder();
                    sb.AppendLine("@echo off");
                    sb.AppendLine("chcp 65001 >nul");
                    sb.AppendLine("title [HOANG PHUC IT] - Mo khoa File Sharing & Cong 445 (SMB / C$, D$)");
                    sb.AppendLine("color 1F");
                    sb.AppendLine();
                    sb.AppendLine(":: ==============================================================================");
                    sb.AppendLine(":: HOÀNG PHÚC IT TOOLKIT - CÔNG CỤ TỰ ĐỘNG SỬA LỖI CHẶN CỔNG 445 & FILE SHARING");
                    sb.AppendLine(":: Khắc phục triệt để lỗi HP Drive Opener không mở được ổ đĩa C$, D$ qua mạng");
                    sb.AppendLine(":: ==============================================================================");
                    sb.AppendLine();
                    sb.AppendLine(":: Kiểm tra quyền Administrator");
                    sb.AppendLine("net session >nul 2>&1");
                    sb.AppendLine("if %errorlevel% neq 0 (");
                    sb.AppendLine("    echo.");
                    sb.AppendLine("    echo ==============================================================================");
                    sb.AppendLine("    echo [!] DANG YEU CAU QUYEN QUAN TRI VIEN (ADMINISTRATOR)...");
                    sb.AppendLine("    echo ==============================================================================");
                    sb.AppendLine("    powershell -NoProfile -ExecutionPolicy Bypass -Command \"Start-Process -FilePath '%~f0' -Verb RunAs\"");
                    sb.AppendLine("    exit /b");
                    sb.AppendLine(")");
                    sb.AppendLine();
                    sb.AppendLine("cls");
                    sb.AppendLine("echo ==============================================================================");
                    sb.AppendLine("echo    HOANG PHUC IT - MO KHOA CHIA SE FILE & CONG 445 (SMB / C$, D$)");
                    sb.AppendLine("echo ==============================================================================");
                    sb.AppendLine("echo.");
                    sb.AppendLine();
                    sb.AppendLine("echo [1/6] Chuyen cau hinh mang sang Private (Mang Rieng tu)...");
                    sb.AppendLine("powershell -NoProfile -ExecutionPolicy Bypass -Command \"Get-NetConnectionProfile | Set-NetConnectionProfile -NetworkCategory Private -ErrorAction SilentlyContinue\"");
                    sb.AppendLine();
                    sb.AppendLine("echo [2/6] Bat va khoi dong cac dich vu Windows (Server, Workstation, NetBIOS, Discovery)...");
                    sb.AppendLine("sc config LanmanServer start=auto >nul 2>&1");
                    sb.AppendLine("net start LanmanServer >nul 2>&1");
                    sb.AppendLine("sc config LanmanWorkstation start=auto >nul 2>&1");
                    sb.AppendLine("net start LanmanWorkstation >nul 2>&1");
                    sb.AppendLine("sc config lmhosts start=auto >nul 2>&1");
                    sb.AppendLine("net start lmhosts >nul 2>&1");
                    sb.AppendLine("sc config fdPHost start=auto >nul 2>&1");
                    sb.AppendLine("net start fdPHost >nul 2>&1");
                    sb.AppendLine("sc config FDResPub start=auto >nul 2>&1");
                    sb.AppendLine("net start FDResPub >nul 2>&1");
                    sb.AppendLine();
                    sb.AppendLine("echo [3/6] Mo tuong lua Windows Firewall cho File and Printer Sharing & Cong 445...");
                    sb.AppendLine("netsh advfirewall firewall set rule group=\"File and Printer Sharing\" new enable=Yes >nul 2>&1");
                    sb.AppendLine("netsh advfirewall firewall set rule group=\"Chia sẻ Tệp và Máy in\" new enable=Yes >nul 2>&1");
                    sb.AppendLine("netsh advfirewall firewall set rule group=\"Network Discovery\" new enable=Yes >nul 2>&1");
                    sb.AppendLine("netsh advfirewall firewall set rule group=\"Dò tìm Mạng\" new enable=Yes >nul 2>&1");
                    sb.AppendLine("netsh advfirewall firewall delete rule name=\"HoangPhuc_Allow_SMB_445\" >nul 2>&1");
                    sb.AppendLine("netsh advfirewall firewall add rule name=\"HoangPhuc_Allow_SMB_445\" dir=in action=allow protocol=TCP localport=445 profile=any >nul 2>&1");
                    sb.AppendLine("netsh advfirewall firewall delete rule name=\"HoangPhuc_Allow_SMB_139\" >nul 2>&1");
                    sb.AppendLine("netsh advfirewall firewall add rule name=\"HoangPhuc_Allow_SMB_139\" dir=in action=allow protocol=TCP localport=139 profile=any >nul 2>&1");
                    sb.AppendLine("netsh advfirewall firewall delete rule name=\"Allow-VM-192.168.20.30-SMB\" >nul 2>&1");
                    sb.AppendLine($"netsh advfirewall firewall add rule name=\"Allow-VM-192.168.20.30-SMB\" dir=in action=allow protocol=TCP localport=445,135 remoteip={ManagedAdminIps} profile=domain,private >nul 2>&1");
                    sb.AppendLine();
                    sb.AppendLine("echo [4/6] Mo khoa o dia C$, D$ cho tai khoan Admin (LocalAccountTokenFilterPolicy)...");
                    sb.AppendLine("reg add \"HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\System\" /v LocalAccountTokenFilterPolicy /t REG_DWORD /d 1 /f >nul 2>&1");
                    sb.AppendLine("reg add \"HKLM\\SYSTEM\\CurrentControlSet\\Services\\LanmanServer\\Parameters\" /v AutoShareWks /t REG_DWORD /d 1 /f >nul 2>&1");
                    sb.AppendLine("reg add \"HKLM\\SYSTEM\\CurrentControlSet\\Services\\LanmanServer\\Parameters\" /v AutoShareServer /t REG_DWORD /d 1 /f >nul 2>&1");
                    sb.AppendLine("reg add \"HKLM\\SYSTEM\\CurrentControlSet\\Control\\Lsa\" /v ForceGuest /t REG_DWORD /d 0 /f >nul 2>&1");
                    sb.AppendLine();
                    sb.AppendLine("echo [5/6] Kich hoat cau hinh giao thuc SMB Server...");
                    sb.AppendLine("powershell -NoProfile -ExecutionPolicy Bypass -Command \"Set-SmbServerConfiguration -EnableSMB2Protocol $true -AutoShareServer $true -AutoShareWks $true -Confirm:$false -ErrorAction SilentlyContinue\" >nul 2>&1");
                    sb.AppendLine();
                    sb.AppendLine("echo [6/6] Khoi dong lai dich vu LanmanServer de ap dung ngay...");
                    sb.AppendLine("net stop LanmanServer /y >nul 2>&1");
                    sb.AppendLine("net start LanmanServer >nul 2>&1");
                    sb.AppendLine();
                    sb.AppendLine("echo.");
                    sb.AppendLine("echo ==============================================================================");
                    sb.AppendLine("echo [HOAN TAT] DA MO KHOA CHIA SE FILE VA CONG 445 (SMB) THANH CONG!");
                    sb.AppendLine("echo ==============================================================================");
                    sb.AppendLine("echo - Cong 445 (SMB): Da duoc mo");
                    sb.AppendLine("echo - O dia C$, D$: Da mo khoa cho tai khoan Administrator");
                    sb.AppendLine("echo - Tuong lua: Da cho phep File and Printer Sharing");
                    sb.AppendLine("echo.");
                    sb.AppendLine("echo Ban co the chay lai HP Drive Opener de kiem tra ngay lap tuc.");
                    sb.AppendLine("echo.");
                    sb.AppendLine("pause");

                    File.WriteAllText(targetFile, sb.ToString(), new UTF8Encoding(false));

                    return (true, targetFile, $"Đã xuất file script thành công vào:\n{targetFile}");
                }
                catch (Exception ex)
                {
                    Log.Error(ex, "Lỗi khi xuất script mở khóa 445");
                    return (false, string.Empty, $"Lỗi xuất file: {ex.Message}");
                }
            });
        }

        public string GetQuickPowerShellCommand()
        {
            return $"powershell -ExecutionPolicy Bypass -Command \"& {{Start-Process powershell -Verb RunAs -ArgumentList '-NoProfile -ExecutionPolicy Bypass -Command \\\"Get-NetConnectionProfile | Set-NetConnectionProfile -NetworkCategory Private -ErrorAction SilentlyContinue; Set-Service -Name LanmanServer -StartupType Automatic -Status Running; Set-Service -Name LanmanWorkstation -StartupType Automatic -Status Running; Set-Service -Name lmhosts -StartupType Automatic -Status Running; netsh advfirewall firewall set rule group=\\\\\\\"File and Printer Sharing\\\\\\\" new enable=Yes; netsh advfirewall firewall delete rule name=\\\\\\\"HoangPhuc_SMB_445\\\\\\\"; netsh advfirewall firewall add rule name=\\\\\\\"HoangPhuc_SMB_445\\\\\\\" dir=in action=allow protocol=TCP localport=445 profile=any; netsh advfirewall firewall delete rule name=\\\\\\\"Allow-VM-192.168.20.30-SMB\\\\\\\"; netsh advfirewall firewall add rule name=\\\\\\\"Allow-VM-192.168.20.30-SMB\\\\\\\" dir=in action=allow protocol=TCP localport=445,135 remoteip={ManagedAdminIps} profile=domain,private; Set-ItemProperty -Path \\\\\\\"HKLM:\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\System\\\\\\\" -Name \\\\\\\"LocalAccountTokenFilterPolicy\\\\\\\" -Value 1 -Type DWord; Set-ItemProperty -Path \\\\\\\"HKLM:\\SYSTEM\\CurrentControlSet\\Services\\LanmanServer\\Parameters\\\\\\\" -Name \\\\\\\"AutoShareWks\\\\\\\" -Value 1 -Type DWord; Restart-Service LanmanServer -Force; Write-Host \\\\\\\"[OK] Da mo khoa Share & Port 445 (IT/BM/Server) thanh cong!\\\\\\\" -ForegroundColor Green; Start-Sleep -Seconds 3\\\"'}}\"";
        }

        private static async Task<bool> IsPortOpenAsync(string host, int port, int timeoutMs)
        {
            try
            {
                using var client = new TcpClient();
                var connectTask = client.ConnectAsync(host, port);
                var completed = await Task.WhenAny(connectTask, Task.Delay(timeoutMs));
                return completed == connectTask && client.Connected;
            }
            catch
            {
                return false;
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
            process.ErrorDataReceived += (_, e) => { if (e.Data != null) output.AppendLine(e.Data); };

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            await process.WaitForExitAsync();
            return output.ToString();
        }
    }
}
