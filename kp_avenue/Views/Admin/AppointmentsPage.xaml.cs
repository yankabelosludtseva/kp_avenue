using System;
using System.Windows;
using System.Windows.Controls;
using System.Linq;
using kp_avenue.Models;
using System.Collections.ObjectModel;
using System.Windows.Data;
using System.ComponentModel;
using System.Collections.Generic;

namespace kp_avenue.Views
{
    public partial class AppointmentsPage : Page
    {
        // Коллекции для хранения данных
        private ObservableCollection<AppointmentViewModel> _appointments; // Записи
        private ObservableCollection<Client> _clients; // Клиенты
        private ObservableCollection<Service> _services; // Услуги
        private ObservableCollection<Employee> _employees; // Сотрудники

        // ViewModel для отображения записей в DataGrid
        public class AppointmentViewModel : INotifyPropertyChanged
        {
            private int _id_записи;
            private int _порядковый_номер;

            public int id_записи
            {
                get => _id_записи;
                set
                {
                    if (_id_записи != value)
                    {
                        _id_записи = value;
                        OnPropertyChanged(nameof(id_записи));
                    }
                }
            }

            // Порядковый номер для отображения в таблице
            public int порядковый_номер
            {
                get => _порядковый_номер;
                set
                {
                    if (_порядковый_номер != value)
                    {
                        _порядковый_номер = value;
                        OnPropertyChanged(nameof(порядковый_номер));
                    }
                }
            }

            // Основные свойства записи
            public DateTime дата_записи { get; set; }
            public TimeSpan время_записи { get; set; }
            public int id_клиента { get; set; }
            public int id_услуги { get; set; }
            public int id_сотрудника { get; set; }

            // Отображаемые поля (вычисляемые)
            public string КлиентФИО { get; set; }
            public string УслугаНазвание { get; set; }
            public string СотрудникФИО { get; set; }
            public decimal Цена { get; set; }

            public event PropertyChangedEventHandler PropertyChanged;

            protected virtual void OnPropertyChanged(string propertyName)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }

        public AppointmentsPage()
        {
            InitializeComponent();
            LoadData();
        }

        // Основной метод загрузки данных
        private void LoadData()
        {
            try
            {
                // Загружаем данные из БД через сервис
                _clients = App.DatabaseService.GetClientsObservable();
                _services = App.DatabaseService.GetServicesObservable();
                _employees = App.DatabaseService.GetEmployeesObservable();

                // Загружаем записи и отображаем их
                LoadAppointmentsFromDb();
                LoadAppointments();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Загрузка записей из базы данных
        private void LoadAppointmentsFromDb()
        {
            var dbAppointments = App.DatabaseService.GetAllAppointments();
            _appointments = new ObservableCollection<AppointmentViewModel>();

            // Сортируем записи по дате (новые сверху)
            var sortedAppointments = dbAppointments
                .OrderByDescending(a => a.дата_записи)
                .ThenByDescending(a => a.время_записи)
                .ToList();

            // Создаем ViewModel для каждой записи
            int порядковыйНомер = 1;
            foreach (var app in sortedAppointments)
            {
                // Находим связанные данные для отображения
                var client = _clients.FirstOrDefault(c => c.id_клиента == app.id_клиента);
                var service = _services.FirstOrDefault(s => s.id_услуги == app.id_услуги);
                var employee = _employees.FirstOrDefault(e => e.id_сотрудника == app.id_сотрудника);

                _appointments.Add(new AppointmentViewModel
                {
                    id_записи = app.id_записи, // Реальный ID из БД
                    порядковый_номер = порядковыйНомер++, // Последовательный номер для отображения
                    дата_записи = app.дата_записи,
                    время_записи = app.время_записи,
                    id_клиента = app.id_клиента,
                    id_услуги = app.id_услуги,
                    id_сотрудника = app.id_сотрудника,
                    КлиентФИО = client != null ? $"{client.фамилия} {client.имя}" : "Неизвестно",
                    УслугаНазвание = service?.название_услуги ?? "Неизвестно",
                    СотрудникФИО = employee != null ? $"{employee.фамилия} {employee.имя}" : "Не назначен",
                    Цена = service?.цена ?? 0
                });
            }
        }

        // Привязка данных к DataGrid
        private void LoadAppointments()
        {
            dgAppointments.ItemsSource = _appointments;
        }

        // Обработчик кнопки добавления записи
        private void BtnAddAppointment_Click(object sender, RoutedEventArgs e)
        {
            // Проверяем, есть ли данные для создания записи
            if (!_clients.Any() || !_services.Any() || !_employees.Any())
            {
                MessageBox.Show("Для создания записи необходимы клиенты, услуги и сотрудники",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Генерируем временный ID (реальный ID будет создан в БД)
            int nextId = _appointments.Any() ? _appointments.Max(a => a.id_записи) + 1 : 1;

            // Создаем новую запись с начальными значениями
            var newAppointment = new AppointmentViewModel
            {
                id_записи = nextId,
                дата_записи = DateTime.Today.AddDays(1), // Завтрашняя дата по умолчанию
                время_записи = new TimeSpan(10, 0, 0), // 10:00 по умолчанию
                id_клиента = _clients.First().id_клиента,
                id_услуги = _services.First().id_услуги,
                id_сотрудника = _employees.First().id_сотрудника
            };

            // Открываем окно редактирования
            var editWindow = new AppointmentEditWindow(newAppointment, _clients, _services, _employees, isNew: true);
            if (editWindow.ShowDialog() == true)
            {
                // Конвертируем ViewModel в модель для БД
                var appointmentToSave = new Appointment
                {
                    дата_записи = newAppointment.дата_записи,
                    время_записи = newAppointment.время_записи,
                    id_клиента = newAppointment.id_клиента,
                    id_услуги = newAppointment.id_услуги,
                    id_сотрудника = newAppointment.id_сотрудника
                };

                // Сохраняем в БД
                if (App.DatabaseService.AddAppointment(appointmentToSave))
                {
                    MessageBox.Show("Запись добавлена в базу данных",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    LoadData(); // Перезагружаем данные
                }
                else
                {
                    MessageBox.Show("Ошибка при добавлении записи",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        // Обработчик кнопки редактирования записи
        private void BtnEditAppointment_Click(object sender, RoutedEventArgs e)
        {
            if (dgAppointments.SelectedItem is AppointmentViewModel selectedAppointment)
            {
                // Открываем окно редактирования
                var editWindow = new AppointmentEditWindow(selectedAppointment, _clients, _services, _employees, isNew: false);
                if (editWindow.ShowDialog() == true)
                {
                    // Обновляем запись в БД
                    var appointmentToUpdate = new Appointment
                    {
                        id_записи = selectedAppointment.id_записи,
                        дата_записи = selectedAppointment.дата_записи,
                        время_записи = selectedAppointment.время_записи,
                        id_клиента = selectedAppointment.id_клиента,
                        id_услуги = selectedAppointment.id_услуги,
                        id_сотрудника = selectedAppointment.id_сотрудника
                    };

                    if (App.DatabaseService.UpdateAppointment(appointmentToUpdate))
                    {
                        MessageBox.Show("Запись изменена",
                            "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadData(); // Перезагружаем данные
                    }
                    else
                    {
                        MessageBox.Show("Ошибка при изменении записи",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите запись для редактирования",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Обработчик кнопки удаления записи
        private void BtnDeleteAppointment_Click(object sender, RoutedEventArgs e)
        {
            if (dgAppointments.SelectedItem is AppointmentViewModel selectedAppointment)
            {
                // Запрос подтверждения удаления
                var result = MessageBox.Show($"Удалить запись на {selectedAppointment.дата_записи:dd.MM.yyyy} " +
                                            $"{selectedAppointment.время_записи:hh\\:mm}?",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    // Удаляем из БД по реальному ID
                    if (App.DatabaseService.DeleteAppointment(selectedAppointment.id_записи))
                    {
                        // Перезагружаем данные
                        LoadData();

                        MessageBox.Show("Запись удалена",
                            "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                    }
                    else
                    {
                        MessageBox.Show("Ошибка при удалении записи",
                            "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите запись для удаления",
                    "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        // Обработчик кнопки применения фильтра по датам
        private void BtnApplyFilter_Click(object sender, RoutedEventArgs e)
        {
            if (dpStartDate.SelectedDate.HasValue && dpEndDate.SelectedDate.HasValue)
            {
                var startDate = dpStartDate.SelectedDate.Value;
                var endDate = dpEndDate.SelectedDate.Value;

                // Проверяем корректность диапазона дат
                if (startDate > endDate)
                {
                    MessageBox.Show("Дата начала не может быть позже даты окончания",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                // Фильтруем записи по дате
                var filtered = _appointments
                    .Where(a => a.дата_записи.Date >= startDate.Date && a.дата_записи.Date <= endDate.Date)
                    .OrderBy(a => a.id_записи) // Сортируем по ID
                    .ToList();

                dgAppointments.ItemsSource = filtered;

                MessageBox.Show($"Найдено {filtered.Count} записей за период с {startDate:dd.MM.yyyy} по {endDate:dd.MM.yyyy}",
                    "Фильтр применен", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            else
            {
                MessageBox.Show("Выберите даты начала и окончания для фильтрации",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Обработчик кнопки сброса фильтра
        private void BtnResetFilter_Click(object sender, RoutedEventArgs e)
        {
            dpStartDate.SelectedDate = DateTime.Today;
            dpEndDate.SelectedDate = DateTime.Today;
            dgAppointments.ItemsSource = _appointments; // Показываем все записи
        }

        // Обработчик кнопки обновления данных
        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadData();
        }

        // Обработчик изменения выбора в DataGrid
        private void DgAppointments_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Активируем/деактивируем кнопки в зависимости от выбора
            bool hasSelection = dgAppointments.SelectedItem != null;
            btnEditAppointment.IsEnabled = hasSelection;
            btnDeleteAppointment.IsEnabled = hasSelection;
        }

        // Класс окна редактирования записи
        public class AppointmentEditWindow : Window, INotifyPropertyChanged
        {
            private AppointmentsPage.AppointmentViewModel _appointment;
            private ObservableCollection<Client> _clients;
            private ObservableCollection<Service> _services;
            private ObservableCollection<Employee> _employees;
            private bool _isNew;

            public event PropertyChangedEventHandler PropertyChanged;

            // Свойства с уведомлениями об изменении для привязки данных
            public DateTime ДатаЗаписи
            {
                get => _appointment.дата_записи;
                set
                {
                    if (_appointment.дата_записи != value)
                    {
                        _appointment.дата_записи = value;
                        OnPropertyChanged(nameof(ДатаЗаписи));
                    }
                }
            }

            public TimeSpan ВремяЗаписи
            {
                get => _appointment.время_записи;
                set
                {
                    if (_appointment.время_записи != value)
                    {
                        _appointment.время_записи = value;
                        OnPropertyChanged(nameof(ВремяЗаписи));
                    }
                }
            }

            public int ВыбранныйКлиентId
            {
                get => _appointment.id_клиента;
                set
                {
                    if (_appointment.id_клиента != value)
                    {
                        _appointment.id_клиента = value;
                        OnPropertyChanged(nameof(ВыбранныйКлиентId));
                    }
                }
            }

            public int ВыбраннаяУслугаId
            {
                get => _appointment.id_услуги;
                set
                {
                    if (_appointment.id_услуги != value)
                    {
                        _appointment.id_услуги = value;
                        OnPropertyChanged(nameof(ВыбраннаяУслугаId));
                    }
                }
            }

            public int ВыбранныйСотрудникId
            {
                get => _appointment.id_сотрудника;
                set
                {
                    if (_appointment.id_сотрудника != value)
                    {
                        _appointment.id_сотрудника = value;
                        OnPropertyChanged(nameof(ВыбранныйСотрудникId));
                    }
                }
            }

            // Конструктор окна редактирования
            public AppointmentEditWindow(AppointmentsPage.AppointmentViewModel appointment,
                                       ObservableCollection<Client> clients,
                                       ObservableCollection<Service> services,
                                       ObservableCollection<Employee> employees,
                                       bool isNew)
            {
                _appointment = appointment;
                _clients = clients;
                _services = services;
                _employees = employees;
                _isNew = isNew;

                // Настройка окна
                Width = 450;
                Height = 500;
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
                Title = _isNew ? "Добавить запись" : "Редактировать запись";

                // Создание интерфейса
                var mainStackPanel = new StackPanel
                {
                    Margin = new Thickness(20),
                };

                // Элементы управления для даты, времени, клиента, услуги и сотрудника
                // ... (код создания элементов управления)

                Content = mainStackPanel;
                DataContext = this;
            }

            // Обработчик сохранения
            private void BtnSave_Click(object sender, RoutedEventArgs e)
            {
                // Валидация данных
                if (ВыбранныйКлиентId <= 0)
                {
                    MessageBox.Show("Выберите клиента", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (ВыбраннаяУслугаId <= 0)
                {
                    MessageBox.Show("Выберите услугу", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                if (ВыбранныйСотрудникId <= 0)
                {
                    MessageBox.Show("Выберите сотрудника", "Ошибка",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                DialogResult = true;
                Close();
            }

            protected virtual void OnPropertyChanged(string propertyName)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
}