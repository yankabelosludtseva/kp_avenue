using System.Windows;
using System.Windows.Controls;
using kp_avenue.Views.User;

namespace kp_avenue
{
    public partial class UserMainWindow : Window
    {
        public UserMainWindow()
        {
            InitializeComponent();
            SetupUI(); // Настройка интерфейса при запуске окна
        }

        // Настройка пользовательского интерфейса
        private void SetupUI()
        {
            UserNameText.Text = "Клиент"; // Отображаем приветствие
            CurrentDateText.Text = System.DateTime.Now.ToString("dd.MM.yyyy"); // Текущая дата

            ShowMyAppointmentsPage(); // По умолчанию показываем страницу с записями
        }

        // Обработчики кликов по пунктам меню (левая панель навигации)
        private void ShowMyAppointments_Click(object sender, RoutedEventArgs e)
        {
            ShowMyAppointmentsPage(); // Показать страницу "Мои записи"
        }

        private void ShowNewAppointment_Click(object sender, RoutedEventArgs e)
        {
            ShowNewAppointmentPage(); // Показать страницу "Новая запись"
        }

        private void ShowMyProfile_Click(object sender, RoutedEventArgs e)
        {
            ShowMyProfilePage(); // Показать страницу "Мой профиль"
        }

        // Методы навигации между страницами приложения

        // Показать страницу с текущими записями клиента
        private void ShowMyAppointmentsPage()
        {
            PageTitleText.Text = "Мои записи"; // Обновляем заголовок страницы
            MainFrame.Navigate(new MyAppointmentsPage()); // Загружаем страницу записей
        }

        // Показать страницу для создания новой записи
        private void ShowNewAppointmentPage()
        {
            PageTitleText.Text = "Новая запись"; // Обновляем заголовок
            MainFrame.Navigate(new NewAppointmentPage()); // Загружаем страницу новой записи
        }

        // Показать страницу профиля клиента
        private void ShowMyProfilePage()
        {
            PageTitleText.Text = "Мой профиль"; // Обновляем заголовок
            MainFrame.Navigate(new MyProfilePage()); // Загружаем страницу профиля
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
                // Возвращаемся на окно входа
                var loginWindow = new LoginWindow();
                loginWindow.Show(); // Показываем окно входа
                this.Close(); // Закрываем текущее окно клиента
            }
        }
    }
}