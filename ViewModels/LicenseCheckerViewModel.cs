using HoangPhucITToolkit.Models;
using HoangPhucITToolkit.Services.Interfaces;
using Prism.Commands;
using Prism.Mvvm;
using System.Windows;

namespace HoangPhucITToolkit.ViewModels
{
    public class LicenseCheckerViewModel : BindableBase
    {
        private readonly ILicenseService _licenseService;
        private readonly ICrackAnalyzerService _crackAnalyzerService;

        private bool _isLoading;
        public bool IsLoading { get => _isLoading; set => SetProperty(ref _isLoading, value); }

        private string _lastScanTime = "Chưa quét";
        public string LastScanTime { get => _lastScanTime; set => SetProperty(ref _lastScanTime, value); }

        private LicenseInfoModel _licenseInfo = new();
        public LicenseInfoModel LicenseInfo { get => _licenseInfo; set => SetProperty(ref _licenseInfo, value); }

        private string _statusBadgeColor = "#9E9E9E";
        public string StatusBadgeColor { get => _statusBadgeColor; set => SetProperty(ref _statusBadgeColor, value); }

        private string _statusBadgeText = "Chưa kiểm tra";
        public string StatusBadgeText { get => _statusBadgeText; set => SetProperty(ref _statusBadgeText, value); }

        private System.Collections.ObjectModel.ObservableCollection<CrackCheckResultModel> _crackCheckResults = new();
        public System.Collections.ObjectModel.ObservableCollection<CrackCheckResultModel> CrackCheckResults
        {
            get => _crackCheckResults;
            set => SetProperty(ref _crackCheckResults, value);
        }

        private bool _hasCrack = false;
        public bool HasCrack { get => _hasCrack; set => SetProperty(ref _hasCrack, value); }
        
        private string _crackResultText = string.Empty;
        public string CrackResultText { get => _crackResultText; set => SetProperty(ref _crackResultText, value); }

        public DelegateCommand RefreshCommand { get; }
        public DelegateCommand CopyCommand { get; }
        public DelegateCommand AnalyzeCrackCommand { get; }

        public LicenseCheckerViewModel(ILicenseService licenseService, ICrackAnalyzerService crackAnalyzerService)
        {
            _licenseService = licenseService;
            _crackAnalyzerService = crackAnalyzerService;
            RefreshCommand = new DelegateCommand(async () => await LoadDataAsync());
            CopyCommand = new DelegateCommand(CopyToClipboard);
            AnalyzeCrackCommand = new DelegateCommand(async () => await AnalyzeCrackAsync());
        }

        public async Task LoadDataAsync()
        {
            IsLoading = true;
            try
            {
                LicenseInfo = await _licenseService.GetLicenseInfoAsync();
                LastScanTime = DateTime.Now.ToString("HH:mm:ss dd/MM/yyyy");
                UpdateBadge(LicenseInfo.Status);
                // Also trigger crack analysis
                await AnalyzeCrackAsync();
            }
            finally
            {
                IsLoading = false;
            }
        }

        private async Task AnalyzeCrackAsync()
        {
            IsLoading = true;
            try
            {
                var results = await _crackAnalyzerService.AnalyzeSystemAsync();
                CrackCheckResults.Clear();
                foreach (var r in results)
                {
                    CrackCheckResults.Add(r);
                }
                
                HasCrack = results.Any(r => !r.IsClean);
                if (HasCrack)
                {
                    CrackResultText = "=> CẢNH BÁO: PHÁT HIỆN MÁY ĐANG DÙNG CRACK (KMS / SCRIPT ONLINE). Bản quyền này sẽ bị từ chối hoặc máy có khả năng đang kết nối đến các máy chủ không an toàn.";
                }
                else
                {
                    CrackResultText = "=> KẾT LUẬN: MÁY SẠCH. KHÔNG PHÁT HIỆN DẤU VẾT BẺ KHÓA.";
                }
            }
            finally
            {
                IsLoading = false;
            }
        }

        private void UpdateBadge(LicenseStatus status)
        {
            switch (status)
            {
                case LicenseStatus.Licensed:
                    StatusBadgeColor = "#4CAF50";
                    StatusBadgeText = "✅ Chính hãng";
                    break;
                case LicenseStatus.NeedsReview:
                    StatusBadgeColor = "#FF9800";
                    StatusBadgeText = "⚠ Cần kiểm tra thêm";
                    break;
                case LicenseStatus.Suspicious:
                    StatusBadgeColor = "#F44336";
                    StatusBadgeText = "❌ Nghi ngờ không hợp lệ";
                    break;
                default:
                    StatusBadgeColor = "#9E9E9E";
                    StatusBadgeText = "❓ Không xác định";
                    break;
            }
        }

        private void CopyToClipboard()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("=== KIỂM TRA BẢN QUYỀN WINDOWS - Hoàng Phúc IT Toolkit ===");
            sb.AppendLine($"Sản phẩm: {LicenseInfo.ProductName}");
            sb.AppendLine($"Edition: {LicenseInfo.EditionId}");
            sb.AppendLine($"Trạng thái: {LicenseInfo.ActivationStatus}");
            sb.AppendLine($"Loại License: {LicenseInfo.LicenseType}");
            sb.AppendLine($"Partial Key: ...{LicenseInfo.PartialProductKey}");
            sb.AppendLine($"Hết hạn: {LicenseInfo.ExpirationDate}");
            if (!string.IsNullOrEmpty(LicenseInfo.WarningMessage))
                sb.AppendLine($"Cảnh báo: {LicenseInfo.WarningMessage}");
            sb.AppendLine($"\nThời gian quét: {LastScanTime}");
            Clipboard.SetText(sb.ToString());
        }
    }
}
