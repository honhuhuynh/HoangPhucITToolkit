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
            
            string crashLogPath = Path.Combine(appData, "Logs", "crash.log");

            this.DispatcherUnhandledException += (s, args) => 
            {
                try { File.AppendAllText(crashLogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [UI Crash] {args.Exception}\n"); } catch { }
                Log.Error(args.Exception, "UI Unhandled Exception");
                MessageBox.Show($"Đã xảy ra lỗi: {args.Exception.Message}", "Lỗi", MessageBoxButton.OK, MessageBoxImage.Error);
                args.Handled = true;
            };

            TaskScheduler.UnobservedTaskException += (s, args) =>
            {
                try { File.AppendAllText(crashLogPath, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [Task Crash] {args.Exception}\n"); } catch { }
                Log.Error(args.Exception, "Task Unobserved Exception");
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
            containerRegistry.RegisterSingleton<IUsbStorageControlService, UsbStorageControlService>();
            containerRegistry.RegisterSingleton<IPreviewFixService, PreviewFixService>();
            containerRegistry.RegisterSingleton<ICopyCutService, CopyCutService>();
            containerRegistry.RegisterSingleton<ICrackAnalyzerService, CrackAnalyzerService>();
            containerRegistry.RegisterSingleton<IOptimizeService, OptimizeService>();
            containerRegistry.RegisterSingleton<IDriverService, DriverService>();
            containerRegistry.RegisterSingleton<IKeyboardTesterService, KeyboardTesterService>();
            containerRegistry.RegisterSingleton<ISmbShareUnlockService, SmbShareUnlockService>();
            containerRegistry.RegisterSingleton<IBackupRestoreService, BackupRestoreService>();
            containerRegistry.Register<ViewModels.SmbShareUnlockViewModel>();
            containerRegistry.Register<Views.SmbShareUnlockWindow>();

            // Navigation Views
            containerRegistry.RegisterForNavigation<SystemInfoView>();
            containerRegistry.RegisterForNavigation<LicenseCheckerView>();
            containerRegistry.RegisterForNavigation<NetworkInfoView>();
            containerRegistry.RegisterForNavigation<NetworkMonitorView>();
            containerRegistry.RegisterForNavigation<AdminToolsView>();
            containerRegistry.RegisterForNavigation<KeyboardTesterView>();
            containerRegistry.RegisterForNavigation<OptimizeView>();
            containerRegistry.RegisterForNavigation<VpnRoutingView>();
            containerRegistry.RegisterForNavigation<SoftwareStoreView>();
            containerRegistry.RegisterForNavigation<DriverManagementView>();
            containerRegistry.RegisterForNavigation<BackupRestoreView>();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            Log.Information("HoangPhucITToolkit exited.");
            Log.CloseAndFlush();
            base.OnExit(e);
        }
    }
}

