using System.Windows;
using HoangPhucITToolkit.ViewModels;

namespace HoangPhucITToolkit.Views
{
    public partial class SmbShareUnlockWindow : Window
    {
        public SmbShareUnlockWindow(SmbShareUnlockViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }

        private void RemotePasswordBox_PasswordChanged(object sender, RoutedEventArgs e)
        {
            if (DataContext is SmbShareUnlockViewModel vm)
            {
                vm.RemotePassword = RemotePasswordBox.Password;
                if (!string.IsNullOrEmpty(RemotePasswordBox.Password))
                {
                    vm.UseCurrentCredentials = false;
                }
            }
        }
    }
}
