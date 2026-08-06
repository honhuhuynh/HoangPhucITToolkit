using System.Windows.Controls;

namespace HoangPhucITToolkit.Views
{
    public partial class OptimizeView : UserControl
    {
        public OptimizeView()
        {
            InitializeComponent();
        }

        private void DataGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (sender is System.Windows.Controls.DataGrid dg && dg.SelectedItem is Models.FolderUsageModel folder)
            {
                if (DataContext is ViewModels.OptimizeViewModel vm)
                {
                    if (vm.DrillDownCommand.CanExecute())
                    {
                        vm.DrillDownCommand.Execute();
                    }
                }
            }
        }

        private void DataGrid_PreviewMouseRightButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            System.Windows.DependencyObject dep = (System.Windows.DependencyObject)e.OriginalSource;
            while (dep != null && !(dep is System.Windows.Controls.DataGridRow))
            {
                dep = System.Windows.Media.VisualTreeHelper.GetParent(dep);
            }
            if (dep is System.Windows.Controls.DataGridRow row)
            {
                if (sender is System.Windows.Controls.DataGrid dataGrid)
                {
                    dataGrid.SelectedItem = row.DataContext;
                }
            }
        }
    }
}
