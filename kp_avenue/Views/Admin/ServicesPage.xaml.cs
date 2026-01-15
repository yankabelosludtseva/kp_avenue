using System;
using System.Windows;
using System.Windows.Controls;
using kp_avenue.Models;
using System.Windows.Data;
using System.ComponentModel;
using System.Linq;
using System.Collections.ObjectModel;

namespace kp_avenue.Views
{
    public partial class ServicesPage : Page
    {
        private ObservableCollection<Service> _services; // Коллекция услуг

        public ServicesPage()
        {
            InitializeComponent();
            LoadServices(); // Загружаем услуги при открытии страницы
        }

        // Загрузка услуг из базы данных
        private void LoadServices()
        {
            _services = new ObservableCollection<Service>(App.DatabaseService.GetServicesObservable());
            // Сортировка по ID для единообразного отображения
            _services = new ObservableCollection<Service>(_services.OrderBy(s => s.id_услуги));
            dgServices.ItemsSource = _services; // Привязываем к DataGrid
        }

        // Обработчик кнопки добавления новой услуги
        private void BtnAddService_Click(object sender, RoutedEventArgs e)
        {
            // Создаем новую услугу с начальными значениями
            var newService = new Service
            {
                id_услуги = GetNextAvailableId(), // Получаем следующий доступный ID
                название_услуги = "",
                описание = "",
                длительность = 60, // 60 минут по умолчанию
                цена = 1000.00m // 1000 рублей по умолчанию
            };

            // Открываем окно редактирования
            var editWindow = new ServiceEditWindow(newService, isNew: true);
            if (editWindow.ShowDialog() == true)
            {
                // Добавляем новую услугу в коллекцию
                _services.Add(newService);
                // Обновляем отображение в DataGrid
                dgServices.Items.Refresh();
            }
        }

        // Метод для получения следующего доступного ID услуги
        private int GetNextAvailableId()
        {
            // Находим максимальный ID среди существующих услуг
            var maxId = _services.Any() ? _services.Max(s => s.id_услуги) : 0;

            // Проверяем наличие пропущенных ID (например, после удаления записей)
            for (int i = 1; i <= maxId + 1; i++)
            {
                if (!_services.Any(s => s.id_услуги == i))
                {
                    return i; // Возвращаем первый свободный ID
                }
            }

            return maxId + 1; // Если нет пропусков, возвращаем следующий ID
        }

        // Обработчик кнопки редактирования услуги
        private void BtnEditService_Click(object sender, RoutedEventArgs e)
        {
            if (dgServices.SelectedItem is Service selectedService)
            {
                // Создаём копию для безопасного редактирования
                var serviceCopy = new Service
                {
                    id_услуги = selectedService.id_услуги,
                    название_услуги = selectedService.название_услуги,
                    описание = selectedService.описание,
                    длительность = selectedService.длительность,
                    цена = selectedService.цена
                };

                // Открываем окно редактирования
                var editWindow = new ServiceEditWindow(serviceCopy, isNew: false);
                if (editWindow.ShowDialog() == true)
                {
                    // Находим и обновляем исходную услугу
                    var serviceToUpdate = _services.FirstOrDefault(s => s.id_услуги == selectedService.id_услуги);
                    if (serviceToUpdate != null)
                    {
                        // Копируем изменения из копии
                        serviceToUpdate.название_услуги = serviceCopy.название_услуги;
                        serviceToUpdate.описание = serviceCopy.описание;
                        serviceToUpdate.длительность = serviceCopy.длительность;
                        serviceToUpdate.цена = serviceCopy.цена;

                        // Сохраняем изменения в БД
                        if (App.DatabaseService.UpdateService(serviceToUpdate))
                        {
                            // Обновляем коллекцию
                            var index = _services.IndexOf(serviceToUpdate);
                            _services[index] = serviceToUpdate;

                            // Обновляем отображение в DataGrid
                            dgServices.Items.Refresh();

                            MessageBox.Show("Услуга успешно обновлена",
                                "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        }
                        else
                        {
                            MessageBox.Show("Ошибка при сохранении изменений",
                                "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                        }
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите услугу для редактирования",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Обработчик кнопки удаления услуги
        private void BtnDeleteService_Click(object sender, RoutedEventArgs e)
        {
            if (dgServices.SelectedItem is Service selectedService)
            {
                // Запрос подтверждения удаления
                var result = MessageBox.Show(
                    $"Удалить услугу '{selectedService.название_услуги}'?\nЭта операция необратима.",
                    "Подтверждение удаления",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (result == MessageBoxResult.Yes)
                {
                    // Удаляем из базы данных
                    if (App.DatabaseService.DeleteService(selectedService.id_услуги))
                    {
                        // Находим и удаляем из коллекции
                        var serviceToRemove = _services.FirstOrDefault(s => s.id_услуги == selectedService.id_услуги);
                        if (serviceToRemove != null)
                        {
                            _services.Remove(serviceToRemove);
                        }

                        MessageBox.Show("Услуга успешно удалена",
                            "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("Ошибка при удалении услуги. Возможно, услуга используется в записях.",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите услугу для удаления",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Класс окна редактирования/добавления услуги
        private class ServiceEditWindow : Window, INotifyPropertyChanged
        {
            private Service _service;
            private bool _isNew;

            public event PropertyChangedEventHandler PropertyChanged;

            // Свойства для привязки данных в интерфейсе
            public string НазваниеУслуги
            {
                get => _service.название_услуги;
                set
                {
                    if (_service.название_услуги != value)
                    {
                        _service.название_услуги = value;
                        OnPropertyChanged(nameof(НазваниеУслуги));
                    }
                }
            }

            public string Описание
            {
                get => _service.описание;
                set
                {
                    if (_service.описание != value)
                    {
                        _service.описание = value;
                        OnPropertyChanged(nameof(Описание));
                    }
                }
            }

            public int Длительность
            {
                get => _service.длительность;
                set
                {
                    if (_service.длительность != value)
                    {
                        _service.длительность = value;
                        OnPropertyChanged(nameof(Длительность));
                    }
                }
            }

            public decimal Цена
            {
                get => _service.цена;
                set
                {
                    if (_service.цена != value)
                    {
                        _service.цена = value;
                        OnPropertyChanged(nameof(Цена));
                    }
                }
            }

            // Конструктор окна редактирования
            public ServiceEditWindow(Service service, bool isNew)
            {
                _service = service;
                _isNew = isNew;

                // Настройка окна
                Width = 400;
                Height = 450;
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
                Title = _isNew ? "Добавить услугу" : "Редактировать услугу";

                // Создаем основной контейнер с сеткой
                var grid = new Grid();
                grid.Margin = new Thickness(20, 15, 20, 15);

                // Создаем строки для элементов управления
                // Каждое поле занимает 2 строки (label + textbox)
                // Всего: название(2) + описание(2) + длительность(2) + цена(2) + кнопки(1) = 9 строк
                for (int i = 0; i < 9; i++)
                {
                    grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                }

                int row = 0; // Текущая строка для размещения элементов

                // 1. Название услуги (обязательное поле)
                var lblName = new Label
                {
                    Content = "Название услуги:",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 3)
                };
                Grid.SetRow(lblName, row);

                var txtName = new TextBox
                {
                    Height = 30,
                    Margin = new Thickness(0, 0, 0, 10)
                };
                txtName.SetBinding(TextBox.TextProperty, new Binding("НазваниеУслуги")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                Grid.SetRow(txtName, row + 1);

                row += 2; // Переходим к следующей паре строк

                // 2. Описание услуги (многострочное поле)
                var lblDescription = new Label
                {
                    Content = "Описание:",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 3)
                };
                Grid.SetRow(lblDescription, row);

                var txtDescription = new TextBox
                {
                    Height = 80,
                    TextWrapping = TextWrapping.Wrap,
                    AcceptsReturn = true,
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Margin = new Thickness(0, 0, 0, 10)
                };
                txtDescription.SetBinding(TextBox.TextProperty, new Binding("Описание")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
                });
                Grid.SetRow(txtDescription, row + 1);

                row += 2; // Переходим к следующей паре строк

                // 3. Длительность услуги в минутах
                var lblDuration = new Label
                {
                    Content = "Длительность (минуты):",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 3)
                };
                Grid.SetRow(lblDuration, row);

                var txtDuration = new TextBox
                {
                    Height = 30,
                    Margin = new Thickness(0, 0, 0, 10)
                };
                txtDuration.SetBinding(TextBox.TextProperty, new Binding("Длительность")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                    StringFormat = "N0" // Формат без десятичных знаков
                });
                Grid.SetRow(txtDuration, row + 1);

                row += 2; // Переходим к следующей паре строк

                // 4. Цена услуги
                var lblPrice = new Label
                {
                    Content = "Цена (рубли):",
                    FontWeight = FontWeights.SemiBold,
                    Margin = new Thickness(0, 0, 0, 3)
                };
                Grid.SetRow(lblPrice, row);

                var txtPrice = new TextBox
                {
                    Height = 30,
                    Margin = new Thickness(0, 0, 0, 20) // Больше отступ перед кнопками
                };
                txtPrice.SetBinding(TextBox.TextProperty, new Binding("Цена")
                {
                    Source = this,
                    UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged,
                    StringFormat = "N2" // Формат с двумя десятичными знаками
                });
                Grid.SetRow(txtPrice, row + 1);

                row += 2; // Переходим к строке для кнопок

                // 5. Панель кнопок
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
                    Height = 35,
                    Margin = new Thickness(0, 0, 10, 0),
                    Background = System.Windows.Media.Brushes.Green,
                    Foreground = System.Windows.Media.Brushes.White,
                    FontWeight = FontWeights.SemiBold
                };
                btnSave.Click += BtnSave_Click; // Подключаем обработчик сохранения

                var btnCancel = new Button
                {
                    Content = "Отмена",
                    Width = 100,
                    Height = 35
                };
                btnCancel.Click += (s, e) => { DialogResult = false; Close(); };

                buttonPanel.Children.Add(btnSave);
                buttonPanel.Children.Add(btnCancel);
                Grid.SetRow(buttonPanel, row);

                // Добавляем все элементы в сетку
                grid.Children.Add(lblName);
                grid.Children.Add(txtName);
                grid.Children.Add(lblDescription);
                grid.Children.Add(txtDescription);
                grid.Children.Add(lblDuration);
                grid.Children.Add(txtDuration);
                grid.Children.Add(lblPrice);
                grid.Children.Add(txtPrice);
                grid.Children.Add(buttonPanel);

                // Устанавливаем содержимое окна и контекст данных
                Content = grid;
                DataContext = this;
            }

            // Обработчик кнопки сохранения
            private void BtnSave_Click(object sender, RoutedEventArgs e)
            {
                // Валидация введенных данных
                if (string.IsNullOrWhiteSpace(НазваниеУслуги))
                {
                    MessageBox.Show("Введите название услуги", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (Длительность <= 0)
                {
                    MessageBox.Show("Длительность должна быть больше 0", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (Цена <= 0)
                {
                    MessageBox.Show("Цена должна быть больше 0", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Сохранение в БД
                bool success;
                if (_isNew)
                {
                    success = App.DatabaseService.AddService(_service);
                }
                else
                {
                    success = App.DatabaseService.UpdateService(_service);
                }

                if (success)
                {
                    MessageBox.Show($"Услуга {(_isNew ? "добавлена" : "обновлена")}", "Успех",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    DialogResult = true;
                    Close();
                }
                else
                {
                    MessageBox.Show($"Ошибка при {(_isNew ? "добавлении" : "обновлении")} услуги", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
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