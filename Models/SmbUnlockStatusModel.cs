namespace HoangPhucITToolkit.Models
{
    public class SmbUnlockStatusModel
    {
        public bool IsPort445Open { get; set; }
        public string LanmanServerStatus { get; set; } = "Chưa rõ";
        public string LanmanServerStartType { get; set; } = "Chưa rõ";
        public bool IsFirewallRuleEnabled { get; set; }
        public bool IsNetworkPrivate { get; set; }
        public string NetworkCategoryName { get; set; } = "Chưa rõ";
        public bool IsLocalAccountTokenFilterPolicyEnabled { get; set; }
        public bool IsAutoShareWksEnabled { get; set; }
        public string Summary { get; set; } = string.Empty;
    }

    public class RemoteSmbTestResult
    {
        public string TargetHost { get; set; } = string.Empty;
        public string ResolvedIp { get; set; } = string.Empty;
        public bool PingSuccess { get; set; }
        public long PingRoundtripMs { get; set; }
        public bool Port445Open { get; set; }
        public bool Port135Open { get; set; }
        public bool Port5985Open { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
