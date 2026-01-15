using System.Windows;
using kp_avenue.Services;
using MySql.Data.MySqlClient;

namespace kp_avenue
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
            txtLogin.Focus(); // Устанавливаем фокус на поле логина при открытии окна

            // Для тестирования - предзаполняем поля (в продакшн версии это нужно убрать!)
            txtLogin.Text = "admin";
            txtPassword.Password = "admin";
        }

        // Обработчик кнопки "Войти"
        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            // Валидация: проверяем, что поля не пустые
            if (string.IsNullOrWhiteSpace(txtLogin.Text) ||
                string.IsNullOrWhiteSpace(txtPassword.Password))
            {
                MessageBox.Show("Введите логин и пароль", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return; // Прерываем выполнение, если поля пустые
            }

            // Пытаемся выполнить аутентификацию через AuthService
            if (App.AuthService.Login(txtLogin.Text, txtPassword.Password))
            {
                // Если вход успешен, проверяем роль пользователя
                if (App.AuthService.IsAdmin())
                {
                    // Для администратора открываем главное окно администратора
                    var mainWindow = new MainWindow();
                    mainWindow.Show(); // Показываем главное окно
                }
                else
                {
                    // Для обычного пользователя открываем окно пользователя
                    var userWindow = new UserMainWindow();
                    userWindow.Show(); // Показываем окно пользователя
                }

                this.Close(); // Закрываем окно входа
            }
            else
            {
                // Если вход не удался, показываем сообщение об ошибке
                MessageBox.Show("Неверный логин или пароль", "Ошибка входа",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}