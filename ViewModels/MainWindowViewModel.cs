using Prism.Commands;
using Prism.Mvvm;
using Prism.Navigation.Regions;
using System.Collections.ObjectModel;

namespace HoangPhucITToolkit.ViewModels
{
    public class NavigationItem
    {
        public string Title { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string ViewName { get; set; } = string.Empty;
    }

    public class MainWindowViewModel : BindableBase
    {
        private readonly IRegionManager _regionManager;
        private string _title = "Hoàng Phúc IT Toolkit";
        public string Title
        {
            get { return _title; }
            set { SetProperty(ref _title, value); }
        }

        public ObservableCollection<NavigationItem> NavigationItems { get; }

        private NavigationItem? _selectedNavigationItem;
        public NavigationItem? SelectedNavigationItem
        {
            get { return _selectedNavigationItem; }
            set
            {
                if (SetProperty(ref _selectedNavigationItem, value) && value != null)
                {
                    _regionManager.RequestNavigate("ContentRegion", value.ViewName);
                }
            }
        }

        public MainWindowViewModel(IRegionManager regionManager)
        {
            _regionManager = regionManager;
            NavigationItems = new ObservableCollection<NavigationItem>
            {
                new NavigationItem { Title = "Thông tin máy", Icon = "Monitor", ViewName = "SystemInfoView" },
                new NavigationItem { Title = "Bản quyền Windows", Icon = "MicrosoftWindows", ViewName = "LicenseCheckerView" },
                new NavigationItem { Title = "Mạng / IP", Icon = "Network", ViewName = "NetworkInfoView" },
                new NavigationItem { Title = "Giám sát Mạng", Icon = "ChartTimelineVariant", ViewName = "NetworkMonitorView" },
                new NavigationItem { Title = "Định tuyến VPN", Icon = "RouterWireless", ViewName = "VpnRoutingView" },
                new NavigationItem { Title = "Sao lưu & Phục hồi", Icon = "BackupRestore", ViewName = "BackupRestoreView" },
                new NavigationItem { Title = "Công cụ Quản trị", Icon = "BriefcaseOutline", ViewName = "AdminToolsView" },
                new NavigationItem { Title = "Kiểm tra Bàn phím", Icon = "KeyboardOutline", ViewName = "KeyboardTesterView" },
                new NavigationItem { Title = "Dọn dẹp & Tối ưu", Icon = "Broom", ViewName = "OptimizeView" },
                new NavigationItem { Title = "Quản lý Driver", Icon = "Memory", ViewName = "DriverManagementView" },
                new NavigationItem { Title = "Chợ Ứng dụng", Icon = "Store", ViewName = "SoftwareStoreView" }
            };
        }
    }
}
