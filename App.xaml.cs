using System.IO;
using System.Windows;
using HoangPhucITToolkit.Services;
using HoangPhucITToolkit.Services.Interfaces;
using HoangPhucITToolkit.Views;
using Prism.DryIoc;
using Prism.Ioc;
using Prism.Navigation.Regions;
using Serilog;

namespace HoangPhucITToolkit
{
    public partial class App : PrismApplication
    {
        protected override void OnInitialized()
        {
            var loginWindow = new LoginWindow();
            bool? result = loginWindow.ShowDialog();

            if (result == true)
            {
                base.OnInitialized();
                
                // Set default view after shell is initialized
                var regionManager = Container.Resolve<IRegionManager>();
                regionManager.RequestNavigate("ContentRegion", "SystemInfoView");
                
                // Update SelectedNavigationItem so sidebar highlights correctly
                if (MainWindow.DataContext is ViewModels.MainWindowViewModel vm)
                {
                    vm.SelectedNavigationItem = System.Linq.Enumerable.FirstOrDefault(vm.NavigationItems, n => n.ViewName == "SystemInfoView");
                }
            }
            else
            {
                Current.Shutdown();
            }
        }

        protected override void OnStartup(StartupEventArgs e)
        {
            var appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HoangPhucITToolkit");
            if (!Directory.Exists(appData))
                Directory.CreateDirectory(appData);

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.File(Path.Combine(appData, "Logs", "log-.txt"), rollingInterval: RollingInterval.Day)
                .CreateLogger();

            Log.Information("HoangPhucITToolkit started.");
            
            this.DispatcherUnhandledException += (s, args) => 
            {
                File.AppendAllText(@"C:\Users\HP\Desktop\TEST antigravity\crash.log", $"[UI Crash] {args.Exception}\n");
                args.Handled = true;
            };

            TaskScheduler.UnobservedTaskException += (s, args) =>
            {
                File.AppendAllText(@"C:\Users\HP\Desktop\TEST antigravity\crash.log", $"[Task Crash] {args.Exception}\n");
                args.SetObserved();
            };

            base.OnStartup(e);
        }

        protected override Window CreateShell()
        {
            return Container.Resolve<MainWindow>();
        }

        protected override void RegisterTypes(IContainerRegistry containerRegistry)
        {
            // Services
            containerRegistry.RegisterSingleton<ISystemInfoService, SystemInfoService>();
            containerRegistry.RegisterSingleton<ILicenseService, LicenseService>();
            containerRegistry.RegisterSingleton<INetworkService, NetworkService>();
            containerRegistry.RegisterSingleton<IAdminToolsService, AdminToolsService>();
            containerRegistry.RegisterSingleton<ICrackAnalyzerService, CrackAnalyzerService>();
            containerRegistry.RegisterSingleton<IOptimizeService, OptimizeService>();
            containerRegistry.RegisterSingleton<IDriverService, DriverService>();

            // Navigation Views
            containerRegistry.RegisterForNavigation<SystemInfoView>();
            containerRegistry.RegisterForNavigation<LicenseCheckerView>();
            containerRegistry.RegisterForNavigation<NetworkInfoView>();
            containerRegistry.RegisterForNavigation<NetworkMonitorView>();
            containerRegistry.RegisterForNavigation<AdminToolsView>();
            containerRegistry.RegisterForNavigation<OptimizeView>();
            containerRegistry.RegisterForNavigation<VpnRoutingView>();
            containerRegistry.RegisterForNavigation<SoftwareStoreView>();
            containerRegistry.RegisterForNavigation<DriverManagementView>();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Log.Information("HoangPhucITToolkit exited.");
            Log.CloseAndFlush();
            base.OnExit(e);
        }
    }
}

