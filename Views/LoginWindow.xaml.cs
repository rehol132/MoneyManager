using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using MoneyManager.Helpers;
using MoneyManager.Services;

namespace MoneyManager.Views
{
    public partial class LoginWindow : Window
    {
        private readonly UserService _userService;

        public LoginWindow()
        {
            InitializeComponent();
            _userService = new UserService(DatabaseHelper.GetConnectionString());

            // Устанавливаем текущую тему
            string currentTheme = ThemeManager.GetCurrentTheme();
            ThemeToggle.IsChecked = (currentTheme == "Dark");
        }

        private void ThemeToggle_Checked(object sender, RoutedEventArgs e)
        {
            ThemeManager.ApplyTheme("Dark");
            this.Background = (System.Windows.Media.Brush)FindResource("WindowBackgroundBrush");
        }

        private void ThemeToggle_Unchecked(object sender, RoutedEventArgs e)
        {
            ThemeManager.ApplyTheme("Light");
            this.Background = (System.Windows.Media.Brush)FindResource("WindowBackgroundBrush");
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TxtUsername.Text)) { LblMessage.Text = "⚠️ Введите логин"; return; }
            if (string.IsNullOrWhiteSpace(TxtPassword.Password)) { LblMessage.Text = "⚠️ Введите пароль"; return; }

            int userId = _userService.LoginUser(TxtUsername.Text, TxtPassword.Password);
            if (userId != -1)
            {
                new MainWindow(userId).Show();
                Close();
            }
            else LblMessage.Text = "❌ Неверный логин или пароль";
        }

        private void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            new RegisterWindow().Show();
            Close();
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter) BtnLogin_Click(sender, e);
        }
    }
}