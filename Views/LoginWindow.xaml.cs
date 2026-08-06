using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;

namespace HoangPhucITToolkit.Views
{
    public partial class LoginWindow : Window
    {
        private readonly string _settingsPath;

        public LoginWindow()
        {
            InitializeComponent();
            _settingsPath = Path.Combine(System.AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
            PasswordBox.Focus();
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            ValidatePassword();
        }

        private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                ValidatePassword();
            }
        }

        private void ValidatePassword()
        {
            string inputPassword = PasswordBox.Password;
            string correctPassword = GetPasswordFromSettings();

            if (inputPassword == correctPassword)
            {
                this.DialogResult = true;
                this.Close();
            }
            else
            {
                ErrorMessageText.Text = "Mật khẩu không đúng. Vui lòng thử lại!";
                ErrorMessageText.Visibility = Visibility.Visible;
                PasswordBox.Clear();
                PasswordBox.Focus();
            }
        }

        private string GetPasswordFromSettings()
        {
            try
            {
                if (File.Exists(_settingsPath))
                {
                    string jsonString = File.ReadAllText(_settingsPath);
                    using (JsonDocument document = JsonDocument.Parse(jsonString))
                    {
                        if (document.RootElement.TryGetProperty("AppSettings", out JsonElement appSettingsElement))
                        {
                            if (appSettingsElement.TryGetProperty("AdminPassword", out JsonElement passwordElement))
                            {
                                return passwordElement.GetString() ?? "admin@123";
                            }
                        }
                    }
                }
            }
            catch
            {
                // Ignore parsing errors and fallback to default
            }
            
            return "admin@123"; // Default fallback
        }
    }
}
