using System.Windows;
using System.Windows.Controls;
using System.Linq;
using kp_avenue.Models;

namespace kp_avenue.Views.User
{
    public partial class MyProfilePage : Page
    {
        private Client _currentClient; // Текущий клиент, чей профиль редактируется

        public MyProfilePage()
        {
            InitializeComponent();
            LoadClientData(); // Загружаем данные клиента при открытии страницы
        }

        // Загрузка данных клиента из базы данных
        private void LoadClientData()
        {
            // Проверяем, есть ли у текущего пользователя ClientId
            if (App.AuthService.CurrentUser?.ClientId.HasValue == true)
            {
                int clientId = App.AuthService.CurrentUser.ClientId.Value;
                var clients = App.DatabaseService.GetAllClients();

                // Находим клиента по ID
                _currentClient = clients.FirstOrDefault(c => c.id_клиента == clientId);

                // Если клиент найден, заполняем поля формы
                if (_currentClient != null)
                {
                    txtLastName.Text = _currentClient.фамилия;
                    txtFirstName.Text = _currentClient.имя;
                    txtMiddleName.Text = _currentClient.отчество;
                    txtPhone.Text = _currentClient.телефон;
                    txtEmail.Text = _currentClient.email;
                }
                else
                {
                    // Если клиент не найден, показываем сообщение
                    MessageBox.Show("Данные клиента не найдены",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
                }
            }
            else
            {
                // Если у пользователя нет ClientId (например, администратор)
                MessageBox.Show("Невозможно загрузить профиль клиента",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Обработчик кнопки сохранения изменений
        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Валидация обязательных полей
            if (string.IsNullOrWhiteSpace(txtLastName.Text) ||
                string.IsNullOrWhiteSpace(txtFirstName.Text))
            {
                MessageBox.Show("Заполните обязательные поля: Фамилия и Имя",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Проверка телефона
            if (!IsValidPhone(txtPhone.Text))
            {
                MessageBox.Show("Введите телефон в формате: +7(XXX)XXX-XX-XX",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Проверка email (если он введен)
            if (!string.IsNullOrWhiteSpace(txtEmail.Text) && !IsValidEmail(txtEmail.Text))
            {
                MessageBox.Show("Введите корректный email",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Обновляем данные клиента, если он был найден
            if (_currentClient != null)
            {
                // Записываем данные из полей формы в объект клиента
                _currentClient.фамилия = txtLastName.Text.Trim();
                _currentClient.имя = txtFirstName.Text.Trim();
                _currentClient.отчество = txtMiddleName.Text.Trim();
                _currentClient.телефон = txtPhone.Text.Trim();
                _currentClient.email = txtEmail.Text.Trim();

                // Сохраняем изменения в базе данных
                if (App.DatabaseService.UpdateClient(_currentClient))
                {
                    MessageBox.Show("Данные успешно сохранены!",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                else
                {
                    MessageBox.Show("Ошибка при сохранении данных",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Проверка корректности номера телефона
        private bool IsValidPhone(string phone)
        {
            // Простая валидация: 
            // - телефон не должен быть пустым
            // - должен начинаться с +7 (российский номер)
            // - должен быть достаточно длинным
            return !string.IsNullOrWhiteSpace(phone) &&
                   phone.StartsWith("+7") &&
                   phone.Length >= 11; // Минимальная длина для российского номера
        }

        // Проверка корректности email адреса
        private bool IsValidEmail(string email)
        {
            try
            {
                // Используем встроенный класс MailAddress для проверки email
                var addr = new System.Net.Mail.MailAddress(email);
                return addr.Address == email; // Проверяем, что email соответствует формату
            }
            catch
            {
                // Если возникла ошибка при создании MailAddress, email некорректен
                return false;
            }
        }
    }
}