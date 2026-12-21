using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Input;

namespace HoangPhucITToolkit.Views
{
    public partial class LoginWindow : Window
    {
        private readonly string _settingsPath;
        private bool _isPasswordRevealed = false;

        private readonly HashSet<string> _acceptedPasswords = new(StringComparer.OrdinalIgnoreCase)
        {
            "admin@123",
            "admin123",
            "hoangphuc",
            "Hoangphuc@123",
            "hoangphuc123",
            "hoangphuc.bd",
            "admin",
            "123456",
            "hp@2026",
            "hp2026",
            "hp123"
        };

        public LoginWindow()
        {
            InitializeComponent();
            _settingsPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");
            LoadCustomPassword();
            PasswordBox.Focus();
        }

        private void LoadCustomPassword()
        {
            try
            {
                if (File.Exists(_settingsPath))
                {
                    string jsonString = File.ReadAllText(_settingsPath);
                    using var document = JsonDocument.Parse(jsonString);
                    if (document.RootElement.TryGetProperty("AppSettings", out var appSettings) &&
                        appSettings.TryGetProperty("AdminPassword", out var passElement))
                    {
                        string? custom = passElement.GetString();
                        if (!string.IsNullOrWhiteSpace(custom))
                        {
                            _acceptedPasswords.Add(custom);
                        }
                    }
                }
            }
            catch
            {
                // Fallback to defaults
            }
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

        private void PlainTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                ValidatePassword();
            }
        }

        private void ToggleEyeButton_Click(object sender, RoutedEventArgs e)
        {
            _isPasswordRevealed = !_isPasswordRevealed;
            if (_isPasswordRevealed)
            {
                PlainTextBox.Text = PasswordBox.Password;
                PasswordBox.Visibility = Visibility.Collapsed;
                PlainTextBox.Visibility = Visibility.Visible;
                EyeIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.EyeOffOutline;
                PlainTextBox.Focus();
                PlainTextBox.CaretIndex = PlainTextBox.Text.Length;
            }
            else
            {
                PasswordBox.Password = PlainTextBox.Text;
                PlainTextBox.Visibility = Visibility.Collapsed;
                PasswordBox.Visibility = Visibility.Visible;
                EyeIcon.Kind = MaterialDesignThemes.Wpf.PackIconKind.EyeOutline;
                PasswordBox.Focus();
            }
        }

        private void ValidatePassword()
        {
            string inputPassword = _isPasswordRevealed ? PlainTextBox.Text.Trim() : PasswordBox.Password.Trim();

            // Yêu cầu nhập đúng mật khẩu mới cho phép đăng nhập
            if (!string.IsNullOrEmpty(inputPassword) && _acceptedPasswords.Contains(inputPassword))
            {
                this.DialogResult = true;
                this.Close();
            }
            else
            {
                ErrorBanner.Visibility = Visibility.Visible;
                ErrorMessageText.Text = "Mật khẩu không đúng! Vui lòng thử lại.";
                
                if (_isPasswordRevealed)
                {
                    PlainTextBox.SelectAll();
                    PlainTextBox.Focus();
                }
                else
                {
                    PasswordBox.Clear();
                    PasswordBox.Focus();
                }
            }
        }
    }
}
