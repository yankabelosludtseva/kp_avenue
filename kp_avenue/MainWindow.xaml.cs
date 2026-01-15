using System.Windows;
using System.Windows.Controls;
using kp_avenue.Views;

namespace kp_avenue
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            SetupUI(); // Настройка пользовательского интерфейса при запуске
        }

        // Настройка интерфейса окна
        private void SetupUI()
        {
            // Проверяем, что пользователь авторизован
            if (App.AuthService != null && App.AuthService.CurrentUser != null)
            {
                // Отображаем информацию о пользователе
                UserNameText.Text = App.AuthService.CurrentUser.Login;
                UserRoleText.Text = $"Роль: {App.AuthService.CurrentUser.Role}";

                // Настраиваем меню в зависимости от роли пользователя
                ConfigureMenuByRole();
            }
            else
            {
                // Если пользователь не авторизован, возвращаем на окно входа
                MessageBox.Show("Ошибка авторизации. Пожалуйста, войдите снова.",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                App.AuthService.Logout(); // Выходим из системы

                // Показываем окно входа и закрываем текущее
                var loginWindow = new LoginWindow();
                loginWindow.Show();
                this.Close();
                return;
            }

            // По умолчанию показываем дашборд
            ShowDashboard();
        }

        // Конфигурация меню в зависимости от роли пользователя
        private void ConfigureMenuByRole()
        {
            if (App.AuthService == null || App.AuthService.CurrentUser == null)
                return;

            string role = App.AuthService.CurrentUser.Role.ToUpper();

            // Здесь можно настроить видимость элементов меню
            // Например, скрыть некоторые пункты для определенных ролей
            // В текущей реализации все доступно только админам
        }

        // Обработчики кликов по пунктам меню
        private void ShowDashboard_Click(object sender, RoutedEventArgs e) => ShowDashboard();
        private void ShowServices_Click(object sender, RoutedEventArgs e) => ShowServices();
        private void ShowClients_Click(object sender, RoutedEventArgs e) => ShowClients();
        private void ShowAppointments_Click(object sender, RoutedEventArgs e) => ShowAppointments();
        private void ShowEmployees_Click(object sender, RoutedEventArgs e) => ShowEmployees();

        // Отображение страницы статистики (Dashboard)
        private void ShowDashboard()
        {
            if (!CheckAccess("Dashboard")) // Проверяем доступ
                return;

            PageTitleText.Text = "Статистика"; // Устанавливаем заголовок страницы
            MainFrame.Navigate(new DashboardPage()); // Загружаем страницу статистики
        }

        // Отображение страницы управления услугами
        private void ShowServices()
        {
            if (!CheckAccess("Services"))
                return;

            PageTitleText.Text = "Управление услугами";
            MainFrame.Navigate(new ServicesPage()); // Загружаем страницу услуг
        }

        // Отображение страницы клиентов
        private void ShowClients()
        {
            if (!CheckAccess("Clients"))
                return;

            PageTitleText.Text = "Клиенты";
            MainFrame.Navigate(new ClientsPage()); // Загружаем страницу клиентов
        }

        // Отображение страницы записей
        private void ShowAppointments()
        {
            if (!CheckAccess("Appointments"))
                return;

            PageTitleText.Text = "Записи на услугу";
            MainFrame.Navigate(new AppointmentsPage()); // Загружаем страницу записей
        }

        // Отображение страницы сотрудников
        private void ShowEmployees()
        {
            if (!CheckAccess("Employees"))
                return;

            PageTitleText.Text = "Сотрудники";
            MainFrame.Navigate(new EmployeesPage()); // Загружаем страницу сотрудников
        }

        // Проверка прав доступа к определенному разделу
        private bool CheckAccess(string section)
        {
            // Проверяем, что сервис авторизации и пользователь существуют
            if (App.AuthService == null || App.AuthService.CurrentUser == null)
                return false;

            string role = App.AuthService.CurrentUser.Role.ToUpper();

            // Маппинг прав доступа в зависимости от роли
            // В данном случае все разделы доступны только админам
            switch (section.ToUpper())
            {
                case "DASHBOARD":
                    return role == "ADMIN"; // Доступно только админам

                case "SERVICES":
                    return role == "ADMIN"; // Доступно только админам

                case "CLIENTS":
                    return role == "ADMIN"; // Доступно только админам

                case "APPOINTMENTS":
                    return role == "ADMIN"; // Доступно только админам

                case "EMPLOYEES":
                    return role == "ADMIN"; // Доступно только админам

                default:
                    return false; // По умолчанию доступ запрещен
            }
        }

        // Обработчик выхода из системы
        private void Logout_Click(object sender, RoutedEventArgs e)
        {
            // Запрашиваем подтверждение выхода
            var result = MessageBox.Show("Вы уверены, что хотите выйти?",
                "Выход из системы",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                App.AuthService.Logout(); // Выполняем выход

                // Открываем окно входа и закрываем текущее
                var loginWindow = new LoginWindow();
                loginWindow.Show();
                this.Close();
            }
        }
    }
}