namespace HoangPhucITToolkit.Models
{
    public class SpeedtestResultModel
    {
        public double Ping { get; set; }
        public double Jitter { get; set; }
        public double DownloadSpeedMbps { get; set; }
        public double UploadSpeedMbps { get; set; }
        public double PacketLoss { get; set; }
        public string ServerName { get; set; } = string.Empty;
        public string Isp { get; set; } = string.Empty;
        public string ResultUrl { get; set; } = string.Empty;
        
        public string ErrorMessage { get; set; } = string.Empty;
        public bool IsSuccess { get; set; }
    }
}
