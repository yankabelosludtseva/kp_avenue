using System;
using System.Windows;
using System.Windows.Controls;
using System.Linq;
using kp_avenue.Models;
using System.Collections.ObjectModel;
using System.Windows.Data;
using System.ComponentModel;
using System.Text.RegularExpressions;

namespace kp_avenue.Views
{
    public partial class ClientsPage : Page
    {
        private ObservableCollection<Client> _clients;

        public ClientsPage()
        {
            InitializeComponent();
            LoadClients();
        }

        // Загрузка клиентов из базы данных
        private void LoadClients()
        {
            try
            {
                _clients = App.DatabaseService.GetClientsObservable();
                // Сортировка по ID по умолчанию
                _clients = new ObservableCollection<Client>(_clients.OrderBy(c => c.id_клиента));
                dgClients.ItemsSource = _clients;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке клиентов: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Обработчик кнопки добавления нового клиента
        private void BtnAddClient_Click(object sender, RoutedEventArgs e)
        {
            var newClient = new Client
            {
                фамилия = "",
                имя = "",
                отчество = "",
                телефон = "",
                email = ""
            };

            var editWindow = new ClientEditWindow(newClient, isNew: true);
            if (editWindow.ShowDialog() == true)
            {
                LoadClients(); // Обновляем список после добавления
            }
        }

        // Обработчик кнопки редактирования клиента
        private void BtnEditClient_Click(object sender, RoutedEventArgs e)
        {
            if (dgClients.SelectedItem is Client selectedClient)
            {
                // Создаем копию для редактирования
                var clientCopy = new Client
                {
                    id_клиента = selectedClient.id_клиента,
                    фамилия = selectedClient.фамилия,
                    имя = selectedClient.имя,
                    отчество = selectedClient.отчество,
                    телефон = selectedClient.телефон,
                    email = selectedClient.email
                };

                var editWindow = new ClientEditWindow(clientCopy, isNew: false);
                if (editWindow.ShowDialog() == true)
                {
                    // Обновляем исходный объект
                    selectedClient.фамилия = clientCopy.фамилия;
                    selectedClient.имя = clientCopy.имя;
                    selectedClient.отчество = clientCopy.отчество;
                    selectedClient.телефон = clientCopy.телефон;
                    selectedClient.email = clientCopy.email;

                    if (App.DatabaseService.UpdateClient(selectedClient))
                    {
                        LoadClients(); // Обновляем отображение
                    }
                    else
                    {
                        MessageBox.Show("Ошибка при сохранении изменений",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите клиента для редактирования",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Обработчик кнопки просмотра истории записей клиента
        private void BtnViewHistory_Click(object sender, RoutedEventArgs e)
        {
            if (dgClients.SelectedItem is Client selectedClient)
            {
                // Получаем все записи
                var allAppointments = App.DatabaseService.GetAllAppointments();
                var clientAppointments = allAppointments
                    .Where(a => a.id_клиента == selectedClient.id_клиента)
                    .OrderByDescending(a => a.дата_записи)
                    .ThenByDescending(a => a.время_записи)
                    .ToList();

                if (clientAppointments.Any())
                {
                    string history = $"История записей клиента {selectedClient.фамилия} {selectedClient.имя}:\n\n";

                    var services = App.DatabaseService.GetAllServices();
                    var employees = App.DatabaseService.GetAllEmployees();

                    foreach (var app in clientAppointments)
                    {
                        var service = services.FirstOrDefault(s => s.id_услуги == app.id_услуги);
                        var employee = employees.FirstOrDefault(emp => emp.id_сотрудника == app.id_сотрудника);

                        history += $"{app.дата_записи:dd.MM.yyyy} {app.время_записи:hh\\:mm} - " +
                                  $"{service?.название_услуги ?? "Неизвестно"} - " +
                                  $"{employee?.фамилия} {employee?.имя ?? "Не назначен"}\n";
                    }

                    // Показываем историю в отдельном окне
                    var historyWindow = new Window
                    {
                        Title = "История записей",
                        Width = 600,
                        Height = 400,
                        WindowStartupLocation = WindowStartupLocation.CenterOwner,
                        Owner = Window.GetWindow(this)
                    };

                    var textBox = new TextBox
                    {
                        Text = history,
                        IsReadOnly = true,
                        TextWrapping = TextWrapping.Wrap,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                        Margin = new Thickness(10)
                    };

                    historyWindow.Content = textBox;
                    historyWindow.ShowDialog();
                }
                else
                {
                    MessageBox.Show($"У клиента {selectedClient.фамилия} {selectedClient.имя} нет записей",
                        "История записей", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            else
            {
                MessageBox.Show("Выберите клиента для просмотра истории",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Обработчик кнопки поиска клиентов
        private void BtnSearch_Click(object sender, RoutedEventArgs e)
        {
            string searchText = txtSearch.Text.ToLower();

            if (string.IsNullOrWhiteSpace(searchText))
            {
                dgClients.ItemsSource = _clients; // Показываем всех клиентов
            }
            else
            {
                // Фильтруем по всем полям
                var filtered = _clients.Where(c =>
                    c.фамилия.ToLower().Contains(searchText) ||
                    c.имя.ToLower().Contains(searchText) ||
                    (c.отчество ?? "").ToLower().Contains(searchText) ||
                    c.телефон.Contains(searchText) ||
                    (c.email ?? "").ToLower().Contains(searchText)).ToList();

                dgClients.ItemsSource = filtered;

                if (!filtered.Any())
                {
                    MessageBox.Show("Клиенты не найдены", "Результат поиска",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        // Обработчик нажатия Enter в поле поиска
        private void TxtSearch_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == System.Windows.Input.Key.Enter)
            {
                BtnSearch_Click(sender, e);
            }
        }

        // Обработчик кнопки обновления списка
        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            txtSearch.Text = ""; // Очищаем поле поиска
            LoadClients();
        }

        // Обработчик изменения выбора в DataGrid
        private void DgClients_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Активируем кнопки только если есть выбранный клиент
            bool hasSelection = dgClients.SelectedItem != null;
            btnEditClient.IsEnabled = hasSelection;
            btnViewHistory.IsEnabled = hasSelection;
        }

        // Класс окна редактирования клиента
        private class ClientEditWindow : Window, INotifyPropertyChanged
        {
            private Client _client;
            private bool _isNew;

            public event PropertyChangedEventHandler PropertyChanged;

            // Свойства для привязки данных
            public string Фамилия
            {
                get => _client.фамилия;
                set
                {
                    if (_client.фамилия != value)
                    {
                        _client.фамилия = value;
                        OnPropertyChanged(nameof(Фамилия));
                    }
                }
            }

            public string Имя
            {
                get => _client.имя;
                set
                {
                    if (_client.имя != value)
                    {
                        _client.имя = value;
                        OnPropertyChanged(nameof(Имя));
                    }
                }
            }

            public string Отчество
            {
                get => _client.отчество;
                set
                {
                    if (_client.отчество != value)
                    {
                        _client.отчество = value;
                        OnPropertyChanged(nameof(Отчество));
                    }
                }
            }

            public string Телефон
            {
                get => _client.телефон;
                set
                {
                    if (_client.телефон != value)
                    {
                        _client.телефон = FormatPhoneNumber(value);
                        OnPropertyChanged(nameof(Телефон));
                    }
                }
            }

            public string Email
            {
                get => _client.email;
                set
                {
                    if (_client.email != value)
                    {
                        _client.email = value;
                        OnPropertyChanged(nameof(Email));
                    }
                }
            }

            // Конструктор окна
            public ClientEditWindow(Client client, bool isNew)
            {
                _client = client;
                _isNew = isNew;

                // Настройка окна
                Width = 400;
                Height = 450;
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
                Title = _isNew ? "Добавить клиента" : "Редактировать клиента";
                ResizeMode = ResizeMode.NoResize;

                // Создаем основной контейнер
                var grid = new Grid();
                grid.Margin = new Thickness(15);

                // Создаем строки для элементов управления
                for (int i = 0; i < 11; i++)
                {
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                }

                // Фамилия
                var lblFamiliya = new Label
                {
                    Content = "Фамилия:*",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 2)
                };
                Grid.SetRow(lblFamiliya, 0);

                var txtFamiliya = new TextBox
                {
                    Height = 28,
                    Margin = new Thickness(0, 0, 0, 8),
                    MaxLength = 50
                };
                txtFamiliya.SetBinding(TextBox.TextProperty, new Binding("Фамилия")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                Grid.SetRow(txtFamiliya, 1);

                // Имя
                var lblImya = new Label
                {
                    Content = "Имя:*",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 2)
                };
                Grid.SetRow(lblImya, 2);

                var txtImya = new TextBox
                {
                    Height = 28,
                    Margin = new Thickness(0, 0, 0, 8),
                    MaxLength = 50
                };
                txtImya.SetBinding(TextBox.TextProperty, new Binding("Имя")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                Grid.SetRow(txtImya, 3);

                // Отчество
                var lblOtchestvo = new Label
                {
                    Content = "Отчество:",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 2)
                };
                Grid.SetRow(lblOtchestvo, 4);

                var txtOtchestvo = new TextBox
                {
                    Height = 28,
                    Margin = new Thickness(0, 0, 0, 8),
                    MaxLength = 50
                };
                txtOtchestvo.SetBinding(TextBox.TextProperty, new Binding("Отчество")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                Grid.SetRow(txtOtchestvo, 5);

                // Телефон
                var lblTelefon = new Label
                {
                    Content = "Телефон:*",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 2)
                };
                Grid.SetRow(lblTelefon, 6);

                var txtTelefon = new TextBox
                {
                    Height = 28,
                    Margin = new Thickness(0, 0, 0, 8),
                    MaxLength = 20
                };
                txtTelefon.SetBinding(TextBox.TextProperty, new Binding("Телефон")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                // Форматируем телефон при потере фокуса
                txtTelefon.LostFocus += (s, e) =>
                {
                    if (!string.IsNullOrWhiteSpace(txtTelefon.Text))
                    {
                        Телефон = txtTelefon.Text;
                    }
                };
                Grid.SetRow(txtTelefon, 7);

                // Email
                var lblEmail = new Label
                {
                    Content = "Email:",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 2)
                };
                Grid.SetRow(lblEmail, 8);

                var txtEmail = new TextBox
                {
                    Height = 28,
                    Margin = new Thickness(0, 0, 0, 15),
                    MaxLength = 100
                };
                txtEmail.SetBinding(TextBox.TextProperty, new Binding("Email")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                Grid.SetRow(txtEmail, 9);

                // Кнопки
                var buttonPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 10, 0, 0)
                };

                var btnSave = new Button
                {
                    Content = "Сохранить",
                    Width = 100,
                    Height = 32,
                    Margin = new Thickness(0, 0, 10, 0),
                    Background = System.Windows.Media.Brushes.Green,
                    Foreground = System.Windows.Media.Brushes.White,
                    FontWeight = FontWeights.SemiBold
                };
                btnSave.Click += BtnSave_Click;

                var btnCancel = new Button
                {
                    Content = "Отмена",
                    Width = 100,
                    Height = 32
                };
                btnCancel.Click += (s, e) =>
                {
                    DialogResult = false;
                    Close();
                };

                buttonPanel.Children.Add(btnSave);
                buttonPanel.Children.Add(btnCancel);
                Grid.SetRow(buttonPanel, 10);

                // Добавляем элементы в сетку
                grid.Children.Add(lblFamiliya);
                grid.Children.Add(txtFamiliya);
                grid.Children.Add(lblImya);
                grid.Children.Add(txtImya);
                grid.Children.Add(lblOtchestvo);
                grid.Children.Add(txtOtchestvo);
                grid.Children.Add(lblTelefon);
                grid.Children.Add(txtTelefon);
                grid.Children.Add(lblEmail);
                grid.Children.Add(txtEmail);
                grid.Children.Add(buttonPanel);

                Content = grid;
                DataContext = this;

                // Устанавливаем фокус на первое поле
                txtFamiliya.Focus();
            }

            // Обработчик кнопки сохранения
            private void BtnSave_Click(object sender, RoutedEventArgs e)
            {
                // Валидация обязательных полей
                if (string.IsNullOrWhiteSpace(Фамилия))
                {
                    MessageBox.Show("Введите фамилию", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (string.IsNullOrWhiteSpace(Имя))
                {
                    MessageBox.Show("Введите имя", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Проверка телефона
                if (string.IsNullOrWhiteSpace(Телефон))
                {
                    MessageBox.Show("Введите номер телефона", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (!IsValidPhoneNumber(Телефон))
                {
                    MessageBox.Show("Введите корректный номер телефона.\nПример: +7(999)123-45-67 или 89991234567",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Проверка email если введен
                if (!string.IsNullOrWhiteSpace(Email) && !IsValidEmail(Email))
                {
                    MessageBox.Show("Введите корректный email адрес", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Сохранение в БД
                bool success;
                if (_isNew)
                {
                    success = App.DatabaseService.AddClient(_client);
                }
                else
                {
                    success = App.DatabaseService.UpdateClient(_client);
                }

                if (success)
                {
                    MessageBox.Show($"Клиент {(_isNew ? "добавлен" : "обновлен")}", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show($"Ошибка при {(_isNew ? "добавлении" : "обновлении")} клиента", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }

            // Проверка корректности номера телефона
            private bool IsValidPhoneNumber(string phone)
            {
                if (string.IsNullOrWhiteSpace(phone))
                    return false;

                // Полный формат +7(000)000-00-00
                string fullPattern = @"^\+7\(\d{3}\)\d{3}-\d{2}-\d{2}$";
                if (Regex.IsMatch(phone, fullPattern))
                    return true;

                // Формат 8(000)000-00-00
                string altPattern = @"^8\(\d{3}\)\d{3}-\d{2}-\d{2}$";
                if (Regex.IsMatch(phone, altPattern))
                    return true;

                // Только цифры
                string digitsOnly = new string(phone.Where(char.IsDigit).ToArray());

                // Российский номер должен содержать 11 цифр
                if (digitsOnly.Length != 11)
                    return false;

                // Должен начинаться с 7 или 8
                return digitsOnly.StartsWith("7") || digitsOnly.StartsWith("8");
            }

            // Форматирование номера телефона
            private string FormatPhoneNumber(string phone)
            {
                if (string.IsNullOrWhiteSpace(phone))
                    return phone;

                // Удаляем все нецифровые символы
                string digitsOnly = new string(phone.Where(char.IsDigit).ToArray());

                if (string.IsNullOrEmpty(digitsOnly))
                    return phone;

                // Корректируем начало номера
                if (digitsOnly.StartsWith("8"))
                {
                    digitsOnly = "7" + digitsOnly.Substring(1);
                }
                else if (digitsOnly.Length == 10)
                {
                    digitsOnly = "7" + digitsOnly;
                }

                // Ограничиваем 11 цифрами
                if (digitsOnly.Length > 11)
                {
                    digitsOnly = digitsOnly.Substring(0, 11);
                }

                // Форматируем в красивый вид
                if (digitsOnly.Length == 11 && (digitsOnly.StartsWith("7") || digitsOnly.StartsWith("8")))
                {
                    return $"+7({digitsOnly.Substring(1, 3)}){digitsOnly.Substring(4, 3)}-{digitsOnly.Substring(7, 2)}-{digitsOnly.Substring(9, 2)}";
                }

                return phone;
            }

            // Проверка корректности email
            private bool IsValidEmail(string email)
            {
                try
                {
                    var addr = new System.Net.Mail.MailAddress(email);
                    return addr.Address == email.Trim();
                }
                catch
                {
                    return false;
                }
            }

            // Уведомление об изменении свойства
            protected virtual void OnPropertyChanged(string propertyName)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}