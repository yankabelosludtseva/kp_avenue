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
    public partial class EmployeesPage : Page
    {
        private ObservableCollection<Employee> _employees; // Коллекция сотрудников

        public EmployeesPage()
        {
            InitializeComponent();
            LoadEmployees(); // Загружаем сотрудников при открытии страницы
        }

        // Загрузка сотрудников из базы данных
        private void LoadEmployees()
        {
            _employees = App.DatabaseService.GetEmployeesObservable();
            // Сортировка по ID по умолчанию для единообразного отображения
            _employees = new ObservableCollection<Employee>(_employees.OrderBy(e => e.id_сотрудника));
            dgEmployees.ItemsSource = _employees; // Привязываем к DataGrid
        }

        // Добавление нового сотрудника
        private void BtnAddEmployee_Click(object sender, RoutedEventArgs e)
        {
            var newEmployee = new Employee
            {
                фамилия = "",
                имя = "",
                отчество = "",
                должность = "",
                телефон = "",
                email = ""
            };

            var editWindow = new EmployeeEditWindow(newEmployee, isNew: true);
            if (editWindow.ShowDialog() == true)
            {
                LoadEmployees(); // Обновляем список после добавления
            }
        }

        // Редактирование выбранного сотрудника
        private void BtnEditEmployee_Click(object sender, RoutedEventArgs e)
        {
            if (dgEmployees.SelectedItem is Employee selectedEmployee)
            {
                // Создаем копию для безопасного редактирования
                var employeeCopy = new Employee
                {
                    id_сотрудника = selectedEmployee.id_сотрудника,
                    фамилия = selectedEmployee.фамилия,
                    имя = selectedEmployee.имя,
                    отчество = selectedEmployee.отчество,
                    должность = selectedEmployee.должность,
                    телефон = selectedEmployee.телефон,
                    email = selectedEmployee.email
                };

                var editWindow = new EmployeeEditWindow(employeeCopy, isNew: false);
                if (editWindow.ShowDialog() == true)
                {
                    // Копируем изменения обратно в исходный объект
                    selectedEmployee.фамилия = employeeCopy.фамилия;
                    selectedEmployee.имя = employeeCopy.имя;
                    selectedEmployee.отчество = employeeCopy.отчество;
                    selectedEmployee.должность = employeeCopy.должность;
                    selectedEmployee.телефон = employeeCopy.телефон;
                    selectedEmployee.email = employeeCopy.email;

                    // Сохраняем изменения в БД
                    if (App.DatabaseService.UpdateEmployee(selectedEmployee))
                    {
                        LoadEmployees(); // Обновляем отображение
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
                MessageBox.Show("Выберите сотрудника для редактирования",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Удаление выбранного сотрудника
        private void BtnDeleteEmployee_Click(object sender, RoutedEventArgs e)
        {
            if (dgEmployees.SelectedItem is Employee selectedEmployee)
            {
                // Запрос подтверждения удаления
                var result = MessageBox.Show(
                    $"Удалить сотрудника '{selectedEmployee.фамилия} {selectedEmployee.имя}'?",
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    // Удаляем из БД и из коллекции
                    if (App.DatabaseService.DeleteEmployee(selectedEmployee.id_сотрудника))
                    {
                        _employees.Remove(selectedEmployee);
                        MessageBox.Show("Сотрудник удален",
                            "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("Ошибка при удалении сотрудника",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите сотрудника для удаления",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Окно редактирования/добавления сотрудника
        private class EmployeeEditWindow : Window, INotifyPropertyChanged
        {
            private Employee _employee;
            private bool _isNew;

            public event PropertyChangedEventHandler PropertyChanged;

            // Свойства для привязки данных в интерфейсе
            public string Фамилия
            {
                get => _employee.фамилия;
                set
                {
                    if (_employee.фамилия != value)
                    {
                        _employee.фамилия = value;
                        OnPropertyChanged(nameof(Фамилия));
                    }
                }
            }

            public string Имя
            {
                get => _employee.имя;
                set
                {
                    if (_employee.имя != value)
                    {
                        _employee.имя = value;
                        OnPropertyChanged(nameof(Имя));
                    }
                }
            }

            public string Отчество
            {
                get => _employee.отчество;
                set
                {
                    if (_employee.отчество != value)
                    {
                        _employee.отчество = value;
                        OnPropertyChanged(nameof(Отчество));
                    }
                }
            }

            public string Должность
            {
                get => _employee.должность;
                set
                {
                    if (_employee.должность != value)
                    {
                        _employee.должность = value;
                        OnPropertyChanged(nameof(Должность));
                    }
                }
            }

            public string Телефон
            {
                get => _employee.телефон;
                set
                {
                    if (_employee.телефон != value)
                    {
                        // Автоматически форматируем номер телефона
                        string formatted = FormatPhoneNumber(value);
                        _employee.телефон = formatted;
                        OnPropertyChanged(nameof(Телефон));
                    }
                }
            }

            public string Email
            {
                get => _employee.email;
                set
                {
                    if (_employee.email != value)
                    {
                        _employee.email = value;
                        OnPropertyChanged(nameof(Email));
                    }
                }
            }

            // Конструктор окна редактирования
            public EmployeeEditWindow(Employee employee, bool isNew)
            {
                _employee = employee;
                _isNew = isNew;

                // Настройка окна
                Width = 400;
                Height = 530;
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
                Title = _isNew ? "Добавить сотрудника" : "Редактировать сотрудника";

                // Создаем основной контейнер
                var mainStackPanel = new StackPanel
                {
                    Margin = new Thickness(20),
                };

                // Создаем элементы интерфейса для каждого поля:
                // Фамилия
                var lblFamiliya = new Label
                {
                    Content = "Фамилия:",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 2)
                };

                var txtFamiliya = new TextBox
                {
                    Height = 30,
                    Margin = new Thickness(0, 0, 0, 10)
                };
                txtFamiliya.SetBinding(TextBox.TextProperty, new Binding("Фамилия")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });

                // Имя
                var lblImya = new Label
                {
                    Content = "Имя:",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 2)
                };

                var txtImya = new TextBox
                {
                    Height = 30,
                    Margin = new Thickness(0, 0, 0, 10)
                };
                txtImya.SetBinding(TextBox.TextProperty, new Binding("Имя")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });

                // Отчество
                var lblOtchestvo = new Label
                {
                    Content = "Отчество:",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 2)
                };

                var txtOtchestvo = new TextBox
                {
                    Height = 30,
                    Margin = new Thickness(0, 0, 0, 10)
                };
                txtOtchestvo.SetBinding(TextBox.TextProperty, new Binding("Отчество")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });

                // Должность
                var lblDolzhnost = new Label
                {
                    Content = "Должность:",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 2)
                };

                var txtDolzhnost = new TextBox
                {
                    Height = 30,
                    Margin = new Thickness(0, 0, 0, 10)
                };
                txtDolzhnost.SetBinding(TextBox.TextProperty, new Binding("Должность")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });

                // Телефон
                var lblTelefon = new Label
                {
                    Content = "Телефон:",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 2)
                };

                var txtTelefon = new TextBox
                {
                    Height = 30,
                    Margin = new Thickness(0, 0, 0, 10)
                };
                txtTelefon.SetBinding(TextBox.TextProperty, new Binding("Телефон")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });

                // Email
                var lblEmail = new Label
                {
                    Content = "Email:",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 2)
                };

                var txtEmail = new TextBox
                {
                    Height = 30,
                    Margin = new Thickness(0, 0, 0, 20)
                };
                txtEmail.SetBinding(TextBox.TextProperty, new Binding("Email")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });

                // Кнопки сохранения и отмены
                var buttonPanel = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    HorizontalAlignment = HorizontalAlignment.Right
                };

                var btnSave = new Button
                {
                    Content = "Сохранить",
                    Width = 100,
                    Height = 35,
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
                    Height = 35
                };
                btnCancel.Click += (s, e) => { DialogResult = false; Close(); };

                buttonPanel.Children.Add(btnSave);
                buttonPanel.Children.Add(btnCancel);

                // Добавляем все элементы в StackPanel
                mainStackPanel.Children.Add(lblFamiliya);
                mainStackPanel.Children.Add(txtFamiliya);
                mainStackPanel.Children.Add(lblImya);
                mainStackPanel.Children.Add(txtImya);
                mainStackPanel.Children.Add(lblOtchestvo);
                mainStackPanel.Children.Add(txtOtchestvo);
                mainStackPanel.Children.Add(lblDolzhnost);
                mainStackPanel.Children.Add(txtDolzhnost);
                mainStackPanel.Children.Add(lblTelefon);
                mainStackPanel.Children.Add(txtTelefon);
                mainStackPanel.Children.Add(lblEmail);
                mainStackPanel.Children.Add(txtEmail);
                mainStackPanel.Children.Add(buttonPanel);

                Content = mainStackPanel;
                DataContext = this; // Устанавливаем DataContext для привязки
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

                if (string.IsNullOrWhiteSpace(Должность))
                {
                    MessageBox.Show("Введите должность", "Ошибка",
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

                // Проверка формата телефона
                if (!IsValidPhoneNumber(Телефон))
                {
                    MessageBox.Show("Введите корректный номер телефона.\nФормат: +7(XXX)XXX-XX-XX", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Проверка email
                if (string.IsNullOrWhiteSpace(Email))
                {
                    MessageBox.Show("Введите email", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Проверка формата email
                if (!IsValidEmail(Email))
                {
                    MessageBox.Show("Введите корректный email адрес", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Сохранение в БД
                bool success;
                if (_isNew)
                {
                    success = App.DatabaseService.AddEmployee(_employee);
                }
                else
                {
                    success = App.DatabaseService.UpdateEmployee(_employee);
                }

                if (success)
                {
                    MessageBox.Show($"Сотрудник {(_isNew ? "добавлен" : "обновлен")}", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show($"Ошибка при {(_isNew ? "добавлении" : "обновлении")} сотрудника", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }

            // Проверка корректности номера телефона
            private bool IsValidPhoneNumber(string phone)
            {
                if (string.IsNullOrWhiteSpace(phone))
                    return false;

                // Регулярное выражение для полного формата +7(000)000-00-00
                string fullPattern = @"^\+7\(\d{3}\)\d{3}-\d{2}-\d{2}$";

                // Если соответствует формату +7(XXX)XXX-XX-XX
                if (Regex.IsMatch(phone, fullPattern))
                    return true;

                // Извлекаем только цифры
                string digitsOnly = new string(phone.Where(char.IsDigit).ToArray());

                // Для России должно быть 11 цифр
                if (digitsOnly.Length != 11)
                    return false;

                // Российский номер должен начинаться с 7 или 8
                return digitsOnly.StartsWith("7") || digitsOnly.StartsWith("8");
            }

            // Форматирование номера телефона
            private string FormatPhoneNumber(string phone)
            {
                if (string.IsNullOrWhiteSpace(phone))
                    return "+7(   )   -  -  "; // Возвращаем шаблон для пустого поля

                // Убираем все символы кроме цифр
                string digitsOnly = new string(phone.Where(char.IsDigit).ToArray());

                // Если нет цифр, возвращаем шаблон
                if (string.IsNullOrEmpty(digitsOnly))
                    return "+7(   )   -  -  ";

                // Корректируем начало номера
                if (digitsOnly.StartsWith("8"))
                {
                    digitsOnly = "7" + digitsOnly.Substring(1); // Заменяем 8 на 7
                }
                else if (digitsOnly.Length == 10)
                {
                    digitsOnly = "7" + digitsOnly; // Добавляем код страны
                }

                // Ограничиваем 11 цифрами
                if (digitsOnly.Length > 11)
                {
                    digitsOnly = digitsOnly.Substring(0, 11);
                }

                // Форматируем в красивый вид с пробелами для отсутствующих цифр
                if (digitsOnly.Length >= 1 && digitsOnly.StartsWith("7"))
                {
                    // Берем цифры после кода страны или заполняем пробелами
                    string tenDigits = digitsOnly.Length > 1 ? digitsOnly.Substring(1) : "";
                    tenDigits = tenDigits.PadRight(10, ' '); // Дополняем до 10 символов пробелами

                    return $"+7({tenDigits.Substring(0, 3)}){tenDigits.Substring(3, 3)}-{tenDigits.Substring(6, 2)}-{tenDigits.Substring(8, 2)}";
                }

                return phone; // Возвращаем как есть, если не соответствует формату
            }

            // Проверка корректности email
            private bool IsValidEmail(string email)
            {
                try
                {
                    // Используем встроенную проверку MailAddress
                    var addr = new System.Net.Mail.MailAddress(email);
                    return addr.Address == email;
                }
                catch
                {
                    return false;
                }
            }

            // Уведомление об изменении свойства (для привязки данных)
            protected virtual void OnPropertyChanged(string propertyName)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}