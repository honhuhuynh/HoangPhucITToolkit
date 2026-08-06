using System.Windows.Controls;
using HoangPhucITToolkit.ViewModels;

namespace HoangPhucITToolkit.Views
{
    public partial class LicenseCheckerView : UserControl
    {
        public LicenseCheckerView()
        {
            InitializeComponent();
            Loaded += async (_, _) =>
            {
                if (DataContext is LicenseCheckerViewModel vm)
                    await vm.LoadDataAsync();
            };
        }
    }
}
