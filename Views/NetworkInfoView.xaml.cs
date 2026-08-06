using System.Windows.Controls;
using HoangPhucITToolkit.ViewModels;

namespace HoangPhucITToolkit.Views
{
    public partial class NetworkInfoView : UserControl
    {
        public NetworkInfoView()
        {
            InitializeComponent();
            Loaded += async (_, _) =>
            {
                if (DataContext is NetworkInfoViewModel vm)
                    await vm.LoadDataAsync();
            };
        }
    }
}
