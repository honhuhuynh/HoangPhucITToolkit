using HoangPhucITToolkit.ViewModels;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace HoangPhucITToolkit.Views
{
    public partial class KeyboardTesterView : UserControl
    {
        public KeyboardTesterView()
        {
            InitializeComponent();

            this.Loaded += (s, e) =>
            {
                this.Focusable = true;
                this.Focus();
                Keyboard.Focus(this);
            };

            this.PreviewKeyDown += OnPreviewKeyDown;
            this.PreviewKeyUp += OnPreviewKeyUp;
            this.MouseDown += (s, e) =>
            {
                this.Focus();
                Keyboard.Focus(this);
            };
        }

        private void OnPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (DataContext is KeyboardTesterViewModel vm)
            {
                Key key = e.Key == Key.System ? e.SystemKey : (e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key);
                vm.HandleKeyDown(key);
                
                // Allow Alt+F4 to still close window if needed, otherwise capture all keys
                if (!(key == Key.F4 && (Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt))
                {
                    e.Handled = true;
                }
            }
        }

        private void OnPreviewKeyUp(object sender, KeyEventArgs e)
        {
            if (DataContext is KeyboardTesterViewModel vm)
            {
                Key key = e.Key == Key.System ? e.SystemKey : (e.Key == Key.ImeProcessed ? e.ImeProcessedKey : e.Key);
                vm.HandleKeyUp(key);
                e.Handled = true;
            }
        }
    }
}

