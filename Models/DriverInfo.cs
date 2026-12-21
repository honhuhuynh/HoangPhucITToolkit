using System;

namespace HoangPhucITToolkit.Models
{
    public class ErrorDevice
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string HardwareId { get; set; } = string.Empty;
        public string DeviceId { get; set; } = string.Empty;
        public uint ErrorCode { get; set; }
        public string ErrorStatus { get; set; } = string.Empty;
    }

    public class OemDriver
    {
        public string PublishedName { get; set; } = string.Empty; // oemX.inf
        public string OriginalName { get; set; } = string.Empty;
        public string Provider { get; set; } = string.Empty;
        public string Class { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string Signer { get; set; } = string.Empty;
        
        public bool IsRecommendedToRemove { get; set; }
        public string RecommendationReason { get; set; } = string.Empty;
    }

    public class CrashHistoryEntry
    {
        public string TimeText { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int EventId { get; set; }
        public string Source { get; set; } = string.Empty;
        public string Summary { get; set; } = string.Empty;
        public string Severity { get; set; } = "Info"; // Critical | Warning | Info
    }

    public class CrashDiagnosisReport
    {
        public string DiagnosisSummary { get; set; } = string.Empty;
        public string RecommendedActions { get; set; } = string.Empty;
        public System.Collections.Generic.List<CrashHistoryEntry> Entries { get; set; } = new();
    }
}
