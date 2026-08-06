using System.Windows.Controls;
using HoangPhucITToolkit.ViewModels;

namespace HoangPhucITToolkit.Views
{
    public partial class SystemInfoView : UserControl
    {
        public SystemInfoView()
        {
            InitializeComponent();
            Loaded += async (_, _) =>
            {
                if (DataContext is SystemInfoViewModel vm)
                    await vm.LoadDataAsync();
            };
        }
    }
}
