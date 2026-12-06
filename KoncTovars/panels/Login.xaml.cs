using KoncTovars.Models;
using Microsoft.EntityFrameworkCore;
using System.Windows;

namespace KoncTovars.panels
{
    /// <summary>
    /// Окно авторизации: вход по логину и паролю из БД или режим гостя.
    /// </summary>
    public partial class Login : Window
    {
        public Login()
        {
            InitializeComponent();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            var login = LoginBox.Text.Trim();
            var password = PasswordBox.Password;

            if (login.Length == 0 || password.Length == 0)
            {
                MessageBox.Show("Введите логин и пароль.", "Ошибка входа",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            using var db = new AppDbContext();

            var user = db.AppUsers
                .Include(u => u.Role)
                .FirstOrDefault(u => u.Login == login && u.Password == password && u.IsActive);

            if (user == null)
            {
                MessageBox.Show("Неверный логин или пароль.", "Ошибка входа",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            new Towars(user).Show();
            Close();
        }

        private void Guest_Click(object sender, RoutedEventArgs e)
        {
            new Towars(null).Show();
            Close();
        }
    }
}