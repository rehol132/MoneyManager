using System;
using System.Text.RegularExpressions;
using System.Windows;
using MoneyManager.Helpers;
using MoneyManager.Services;

namespace MoneyManager.Views
{
    public partial class RegisterWindow : Window
    {
        private readonly UserService _userService;

        public RegisterWindow()
        {
            InitializeComponent();
            _userService = new UserService(DatabaseHelper.GetConnectionString());
        }

        private void BtnRegister_Click(object sender, RoutedEventArgs e)
        {
            string username = TxtUsername.Text.Trim();
            string email = TxtEmail.Text.Trim();
            string password = TxtPassword.Password;
            string confirm = TxtConfirmPassword.Password;
            string firstName = TxtFirstName.Text.Trim();
            string lastName = TxtLastName.Text.Trim();
            DateTime? dob = DpDateOfBirth.SelectedDate;
            string phone = TxtPhone.Text.Trim();

            // Валидация
            if (string.IsNullOrWhiteSpace(username)) { CustomMessageBox.Show("Введите логин", "Ошибка"); return; }
            if (string.IsNullOrWhiteSpace(email)) { CustomMessageBox.Show("Введите email", "Ошибка"); return; }
            if (!IsValidEmail(email)) { CustomMessageBox.Show("Введите корректный email", "Ошибка"); return; }
            if (string.IsNullOrWhiteSpace(password)) { CustomMessageBox.Show("Введите пароль", "Ошибка"); return; }
            if (password != confirm) { CustomMessageBox.Show("Пароли не совпадают", "Ошибка"); return; }
            if (password.Length < 6) { CustomMessageBox.Show("Пароль должен содержать минимум 6 символов", "Ошибка"); return; }
            if (string.IsNullOrWhiteSpace(firstName)) { CustomMessageBox.Show("Введите имя", "Ошибка"); return; }

            if (_userService.RegisterUser(username, password, email, firstName, lastName, phone, dob))
            {
                CustomMessageBox.Show("✅ Регистрация успешна!\n\nТеперь вы можете войти.", "Успех");
                new LoginWindow().Show();
                Close();
            }
            else
            {
                CustomMessageBox.Show("❌ Пользователь с таким логином или email уже существует", "Ошибка");
            }
        }

        private bool IsValidEmail(string email)
        {
            try
            {
                return Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.\w+$");
            }
            catch
            {
                return false;
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            if (CustomMessageBox.Show("Вы действительно хотите отменить регистрацию?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                new LoginWindow().Show();
                Close();
            }
        }
    }
}