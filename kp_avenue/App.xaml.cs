using System;
using System.Windows;
using kp_avenue.Services;

namespace kp_avenue
{
    public partial class App : Application
    {
        public static DatabaseService DatabaseService { get; private set; }
        public static AuthService AuthService { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            // Инициализируем сервисы
            string connectionString = "Server=localhost;Port=3306;Database=beauty_salon_AVENUE;uid=root;pwd=;";
            DatabaseService = new DatabaseService(connectionString);
            AuthService = new AuthService();

            // Показываем окно входа
            var loginWindow = new LoginWindow();
        }
    }
}