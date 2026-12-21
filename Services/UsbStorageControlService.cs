using Microsoft.Win32;
using HoangPhucITToolkit.Services.Interfaces;
using System.Diagnostics;
using System.IO;
using System.Management;

namespace HoangPhucITToolkit.Services
{
    public class UsbStorageControlService : IUsbStorageControlService
    {
        private const string PolicyRootPath = @"SOFTWARE\Policies\Microsoft\Windows\RemovableStorageDevices";
        private const string RemovableDiskClassId = "{53f56307-b6bf-11d0-94f2-00a0c91efb8b}";
        private const string PolicyKeyPath = PolicyRootPath + "\\" + RemovableDiskClassId;
        private const string StateKeyPath = @"SOFTWARE\HoangPhucITToolkit\UsbStorageControl";
        private const string DeviceIdsValueName = "EnabledUsbStorageDeviceIds";

        public string GetUsbStorageStatus()
        {
            using var policyKey = Registry.LocalMachine.OpenSubKey(PolicyKeyPath);
            var readDenied = GetDword(policyKey, "Deny_Read") != 0;
            var writeDenied = GetDword(policyKey, "Deny_Write") != 0;

            if (readDenied && writeDenied)
                return "Đang chặn đọc và ghi USB lưu trữ. Policy cho thiết bị mới có hiệu lực sau khi khởi động lại Windows.";
            if (readDenied || writeDenied)
                return "Đang chặn một phần quyền truy cập USB lưu trữ.";
            return "USB lưu trữ đang được phép đọc và ghi.";
        }

        public Task<string> SetUsbStorageBlockedAsync(bool blocked)
        {
            return Task.Run(() => blocked ? BlockUsbStorage() : UnblockUsbStorage());
        }

        private static string BlockUsbStorage()
        {
            using var policyRoot = Registry.LocalMachine.OpenSubKey(PolicyRootPath, writable: true)
                ?? Registry.LocalMachine.CreateSubKey(PolicyRootPath, writable: true)
                ?? throw new InvalidOperationException("Không thể mở khóa policy lưu trữ rời.");
            using var policyKey = policyRoot.OpenSubKey(RemovableDiskClassId, writable: true)
                ?? policyRoot.CreateSubKey(RemovableDiskClassId, writable: true)
                ?? throw new InvalidOperationException("Không thể mở policy USB lưu trữ.");

            SaveOriginalPolicyIfNeeded(policyKey);
            policyKey.SetValue("Deny_Read", 1, RegistryValueKind.DWord);
            policyKey.SetValue("Deny_Write", 1, RegistryValueKind.DWord);
            policyKey.Flush();

            var enabledDeviceIds = GetEnabledUsbStorageDeviceIds();
            using var stateKey = Registry.LocalMachine.OpenSubKey(StateKeyPath, writable: true)
                ?? throw new InvalidOperationException("Không thể đọc trạng thái sao lưu policy USB.");
            var previouslyEnabledIds = stateKey.GetValue(DeviceIdsValueName) as string[] ?? Array.Empty<string>();
            var deviceIdsToRestore = previouslyEnabledIds
                .Concat(enabledDeviceIds)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();
            stateKey.SetValue(DeviceIdsValueName, deviceIdsToRestore, RegistryValueKind.MultiString);
            stateKey.Flush();

            foreach (var deviceId in enabledDeviceIds)
                RunPnPUtil("/disable-device", deviceId);

            return enabledDeviceIds.Length == 0
                ? "Đã đặt policy chặn USB lưu trữ. Không phát hiện ổ USB đang kết nối; policy cho thiết bị mới có hiệu lực sau khi khởi động lại Windows."
                : $"Đã vô hiệu hóa {enabledDeviceIds.Length} ổ USB lưu trữ đang kết nối. Policy cho thiết bị mới có hiệu lực sau khi khởi động lại Windows.";
        }

        private static string UnblockUsbStorage()
        {
            using var stateKey = Registry.LocalMachine.OpenSubKey(StateKeyPath, writable: true);
            if (stateKey == null)
                return "Không có cấu hình chặn do ứng dụng tạo để khôi phục; không thay đổi policy hiện tại.";

            using var policyKey = Registry.LocalMachine.OpenSubKey(PolicyKeyPath, writable: true);
            if (policyKey != null)
            {
                RestoreValue(policyKey, stateKey, "Deny_Read", "OriginalReadExists", "OriginalReadValue");
                RestoreValue(policyKey, stateKey, "Deny_Write", "OriginalWriteExists", "OriginalWriteValue");
                policyKey.Flush();
            }

            var deviceIds = stateKey.GetValue(DeviceIdsValueName) as string[] ?? Array.Empty<string>();
            foreach (var deviceId in deviceIds)
                RunPnPUtil("/enable-device", deviceId);

            stateKey.Close();
            Registry.LocalMachine.DeleteSubKeyTree(StateKeyPath);
            return deviceIds.Length == 0
                ? "Đã khôi phục policy USB lưu trữ ban đầu."
                : $"Đã khôi phục policy và bật lại {deviceIds.Length} ổ USB lưu trữ đã bị vô hiệu hóa.";
        }

        private static void SaveOriginalPolicyIfNeeded(RegistryKey policyKey)
        {
            using var existingState = Registry.LocalMachine.OpenSubKey(StateKeyPath);
            if (existingState != null)
                return;

            var originalRead = ReadDwordPolicy(policyKey, "Deny_Read");
            var originalWrite = ReadDwordPolicy(policyKey, "Deny_Write");
            using var stateKey = Registry.LocalMachine.CreateSubKey(StateKeyPath, writable: true)
                ?? throw new InvalidOperationException("Không thể lưu trạng thái policy USB ban đầu.");

            SaveOriginalValue(stateKey, "OriginalReadExists", "OriginalReadValue", originalRead);
            SaveOriginalValue(stateKey, "OriginalWriteExists", "OriginalWriteValue", originalWrite);
            stateKey.Flush();
        }

        private static int? ReadDwordPolicy(RegistryKey key, string valueName)
        {
            if (!key.GetValueNames().Contains(valueName, StringComparer.OrdinalIgnoreCase))
                return null;

            if (key.GetValueKind(valueName) != RegistryValueKind.DWord)
            {
                throw new InvalidOperationException(
                    $"Policy {valueName} có kiểu dữ liệu không được hỗ trợ; không thay đổi cấu hình.");
            }

            return (int?)key.GetValue(valueName);
        }

        private static void SaveOriginalValue(RegistryKey stateKey, string existsName, string valueName, int? value)
        {
            stateKey.SetValue(existsName, value.HasValue ? 1 : 0, RegistryValueKind.DWord);
            if (value.HasValue)
                stateKey.SetValue(valueName, value.Value, RegistryValueKind.DWord);
        }

        private static void RestoreValue(RegistryKey policyKey, RegistryKey stateKey, string policyName, string existsName, string valueName)
        {
            if (GetDword(stateKey, existsName) != 0)
                policyKey.SetValue(policyName, GetDword(stateKey, valueName), RegistryValueKind.DWord);
            else
                policyKey.DeleteValue(policyName, throwOnMissingValue: false);
        }

        private static int GetDword(RegistryKey? key, string valueName)
        {
            if (key == null || !key.GetValueNames().Contains(valueName, StringComparer.OrdinalIgnoreCase))
                return 0;

            if (key.GetValueKind(valueName) != RegistryValueKind.DWord)
                throw new InvalidOperationException($"Policy {valueName} không có kiểu DWORD hợp lệ.");

            return (int?)key.GetValue(valueName) ?? 0;
        }

        private static string[] GetEnabledUsbStorageDeviceIds()
        {
            var connectedUsbStorageIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var diskSearcher = new ManagementObjectSearcher(
                "SELECT PNPDeviceID FROM Win32_DiskDrive WHERE InterfaceType = 'USB'"))
            using (var disks = diskSearcher.Get())
            {
                foreach (ManagementObject disk in disks)
                {
                    if (disk["PNPDeviceID"] is string deviceId && !string.IsNullOrWhiteSpace(deviceId))
                        connectedUsbStorageIds.Add(deviceId);
                }
            }

            if (connectedUsbStorageIds.Count == 0)
                return Array.Empty<string>();

            var enabledIds = new List<string>();
            using var deviceSearcher = new ManagementObjectSearcher(
                "SELECT PNPDeviceID FROM Win32_PnPEntity WHERE ConfigManagerErrorCode = 0");
            using var devices = deviceSearcher.Get();
            foreach (ManagementObject device in devices)
            {
                if (device["PNPDeviceID"] is string deviceId && connectedUsbStorageIds.Contains(deviceId))
                    enabledIds.Add(deviceId);
            }

            return enabledIds.ToArray();
        }

        private static void RunPnPUtil(string operation, string deviceId)
        {
            var pnputilPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), "pnputil.exe");
            var startInfo = new ProcessStartInfo
            {
                FileName = pnputilPath,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            };
            startInfo.ArgumentList.Add(operation);
            startInfo.ArgumentList.Add(deviceId);

            using var process = Process.Start(startInfo)
                ?? throw new InvalidOperationException("Không thể khởi chạy pnputil.exe.");
            var outputTask = process.StandardOutput.ReadToEndAsync();
            var errorTask = process.StandardError.ReadToEndAsync();
            process.WaitForExit();
            Task.WaitAll(outputTask, errorTask);

            if (process.ExitCode != 0)
            {
                var details = string.Join(Environment.NewLine, outputTask.Result, errorTask.Result).Trim();
                throw new InvalidOperationException(
                    $"Không thể {operation} thiết bị '{deviceId}'. {details}");
            }
        }
    }
}
