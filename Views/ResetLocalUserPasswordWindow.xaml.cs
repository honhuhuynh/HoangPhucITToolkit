using System.Windows;

namespace HoangPhucITToolkit.Views
{
    public partial class ResetLocalUserPasswordWindow : Window
    {
        public string NewPassword { get; private set; } = string.Empty;

        public string ConsumeNewPassword()
        {
            var password = NewPassword;
            NewPassword = string.Empty;
            return password;
        }

        public ResetLocalUserPasswordWindow(string accountName)
        {
            InitializeComponent();
            AccountText.Text = $"Tài khoản local: {accountName}";
            NewPasswordBox.ToolTip = "Nhập mật khẩu mới";
            ConfirmPasswordBox.ToolTip = "Nhập lại mật khẩu mới";
            NewPasswordBox.Focus();
        }

        private void ResetButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(NewPasswordBox.Password))
            {
                ValidationText.Text = "Mật khẩu mới không được để trống.";
                NewPasswordBox.Focus();
                return;
            }

            if (!string.Equals(NewPasswordBox.Password, ConfirmPasswordBox.Password, StringComparison.Ordinal))
            {
                ValidationText.Text = "Hai lần nhập mật khẩu không khớp.";
                ConfirmPasswordBox.Clear();
                ConfirmPasswordBox.Focus();
                return;
            }

            NewPassword = NewPasswordBox.Password;
            NewPasswordBox.Clear();
            ConfirmPasswordBox.Clear();
            DialogResult = true;
        }
    }
}
