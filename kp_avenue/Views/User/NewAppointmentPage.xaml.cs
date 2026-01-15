using System;
using System.Windows;
using System.Windows.Controls;
using System.Linq;
using System.Collections.ObjectModel;
using kp_avenue.Models;
using System.Windows.Media;
using System.Collections.Generic;

namespace kp_avenue.Views.User
{
    public partial class NewAppointmentPage : Page
    {
        // Коллекции данных
        private ObservableCollection<Service> _services; // Все услуги салона
        private ObservableCollection<Employee> _allEmployees; // Все сотрудники
        private ObservableCollection<Employee> _filteredEmployees; // Отфильтрованные сотрудники (по услуге)

        private TimeSpan? _selectedTime = null; // Выбранное время
        private Button _lastSelectedTimeButton = null; // Последняя нажатая кнопка времени

        // Рабочее время салона (константы)
        private readonly TimeSpan _startWorkTime = new TimeSpan(10, 0, 0); // Начало работы: 10:00
        private readonly TimeSpan _endWorkTime = new TimeSpan(17, 0, 0);   // Конец работы: 17:00
        private readonly TimeSpan _timeInterval = new TimeSpan(0, 30, 0); // Интервал между записями: 30 минут

        public NewAppointmentPage()
        {
            InitializeComponent();
            LoadData(); // Загружаем начальные данные

            // Устанавливаем сегодняшнюю дату по умолчанию
            dpAppointmentDate.SelectedDate = DateTime.Today;

            // Блокируем выбор времени пока не выбран мастер
            timeButtonsPanel.IsEnabled = false;
        }

        // Загрузка начальных данных
        private void LoadData()
        {
            _services = App.DatabaseService.GetServicesObservable();
            _allEmployees = App.DatabaseService.GetEmployeesObservable();
            _filteredEmployees = new ObservableCollection<Employee>();

            // Заполняем список услуг
            cmbServices.Items.Clear();
            foreach (var service in _services)
            {
                // Формат: "Название - Цена руб. (Длительность мин)"
                cmbServices.Items.Add($"{service.название_услуги} - {service.цена} руб. ({service.длительность} мин)");
            }

            // Изначально список сотрудников неактивен
            cmbEmployees.IsEnabled = false;
        }

        // Генерация кнопок времени на основе выбранных параметров
        private void GenerateTimeButtons(DateTime selectedDate, int employeeId, int serviceId)
        {
            timeButtonsPanel.Children.Clear();
            timeButtonsPanel.IsEnabled = true;

            // Получаем длительность выбранной услуги (по умолчанию 60 минут)
            var serviceDuration = _services.FirstOrDefault(s => s.id_услуги == serviceId)?.длительность ?? 60;
            var durationTimeSpan = TimeSpan.FromMinutes(serviceDuration);

            // Получаем занятое время для мастера на выбранную дату
            var busyTimes = GetBusyTimesForEmployee(selectedDate, employeeId);
            var currentTime = DateTime.Now.TimeOfDay;
            var isToday = selectedDate.Date == DateTime.Today.Date;

            // Генерируем временные слоты с интервалом _timeInterval
            for (TimeSpan time = _startWorkTime; time <= _endWorkTime; time = time.Add(_timeInterval))
            {
                // Проверяем, доступен ли этот временной слот
                bool isTimeSlotAvailable = IsTimeSlotAvailable(time, durationTimeSpan, busyTimes);

                // Создаем кнопку времени
                Button timeButton = new Button
                {
                    Content = time.ToString(@"hh\:mm"), // Формат 00:00
                    Tag = time, // Сохраняем время в Tag
                    Style = (Style)FindResource("TimeButtonStyle"),
                    IsEnabled = isTimeSlotAvailable
                };

                // Настройка внешнего вида кнопки в зависимости от доступности
                if (isToday && time < currentTime)
                {
                    // Прошедшее время сегодня
                    timeButton.IsEnabled = false;
                    timeButton.Background = Brushes.LightGray;
                    timeButton.Foreground = Brushes.Gray;
                    timeButton.ToolTip = "Это время уже прошло";
                }
                else if (!isTimeSlotAvailable)
                {
                    // Занятое время
                    timeButton.Background = Brushes.LightCoral;
                    timeButton.Foreground = Brushes.DarkRed;
                    timeButton.ToolTip = "Это время занято";
                }
                else
                {
                    // Свободное время
                    timeButton.Background = (SolidColorBrush)FindResource("TimeButtonBackground");
                    timeButton.Foreground = (SolidColorBrush)FindResource("TimeButtonForeground");
                    timeButton.ToolTip = "Свободное время";
                }

                // Подключаем обработчик клика
                timeButton.Click += TimeButton_Click;
                timeButtonsPanel.Children.Add(timeButton);
            }

            // Сбрасываем выбранное время
            ResetSelectedTime();
        }

        // Проверка доступности временного слота
        private bool IsTimeSlotAvailable(TimeSpan startTime, TimeSpan duration, List<BusyTimeSlot> busyTimes)
        {
            // Вычисляем время окончания процедуры
            TimeSpan endTime = startTime.Add(duration);

            // Проверяем, не выходит ли за пределы рабочего дня
            if (endTime > _endWorkTime)
                return false;

            // Проверяем, не пересекается ли с занятым временем
            foreach (var busySlot in busyTimes)
            {
                // Если начало нашей записи попадает в занятый интервал
                if (startTime >= busySlot.StartTime && startTime < busySlot.EndTime)
                    return false;

                // Если окончание нашей записи попадает в занятый интервал
                if (endTime > busySlot.StartTime && endTime <= busySlot.EndTime)
                    return false;

                // Если наша запись полностью содержит занятый интервал
                if (startTime <= busySlot.StartTime && endTime >= busySlot.EndTime)
                    return false;
            }

            return true; // Время доступно
        }

        // Получение занятого времени для сотрудника на определенную дату
        private List<BusyTimeSlot> GetBusyTimesForEmployee(DateTime date, int employeeId)
        {
            var busyTimes = new List<BusyTimeSlot>();

            try
            {
                // Загружаем записи мастера на выбранную дату
                var appointments = App.DatabaseService.GetAllAppointments()
                    .Where(a => a.id_сотрудника == employeeId &&
                               a.дата_записи.Date == date.Date)
                    .ToList();

                // Для каждой записи вычисляем интервал занятости
                foreach (var appointment in appointments)
                {
                    // Получаем длительность услуги для этой записи
                    var service = _services.FirstOrDefault(s => s.id_услуги == appointment.id_услуги);
                    var duration = service?.длительность ?? 60;

                    var endTime = appointment.время_записи.Add(TimeSpan.FromMinutes(duration));

                    busyTimes.Add(new BusyTimeSlot
                    {
                        StartTime = appointment.время_записи,
                        EndTime = endTime
                    });
                }

                // Добавляем стандартные перерывы мастера (например, обед)
                AddEmployeeBreaks(busyTimes);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке занятого времени: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            return busyTimes.OrderBy(t => t.StartTime).ToList();
        }

        // Добавление перерывов сотрудника (обед и т.д.)
        private void AddEmployeeBreaks(List<BusyTimeSlot> busyTimes)
        {
            // Обеденный перерыв с 13:00 до 14:00
            busyTimes.Add(new BusyTimeSlot
            {
                StartTime = new TimeSpan(13, 0, 0),
                EndTime = new TimeSpan(14, 0, 0)
            });
        }

        // Вспомогательный класс для хранения занятых интервалов времени
        private class BusyTimeSlot
        {
            public TimeSpan StartTime { get; set; } // Начало интервала
            public TimeSpan EndTime { get; set; }   // Конец интервала
        }

        // Обработчик клика по кнопке времени
        private void TimeButton_Click(object sender, RoutedEventArgs e)
        {
            if (sender is Button button && button.Tag is TimeSpan time && button.IsEnabled)
            {
                // Снимаем выделение с предыдущей кнопки
                if (_lastSelectedTimeButton != null)
                {
                    _lastSelectedTimeButton.Background = (SolidColorBrush)FindResource("TimeButtonBackground");
                    _lastSelectedTimeButton.Foreground = (SolidColorBrush)FindResource("TimeButtonForeground");
                }

                // Выделяем новую кнопку
                button.Background = (SolidColorBrush)FindResource("SelectedTimeButtonBackground");
                button.Foreground = Brushes.Black;

                // Сохраняем выбранное время
                _selectedTime = time;
                _lastSelectedTimeButton = button;

                // Обновляем отображение выбранного времени
                txtSelectedTime.Text = $"Выбрано: {time.ToString(@"hh\:mm")}";
                UpdateDateTime();
            }
        }

        // Обработчик изменения выбранной услуги
        private void CmbServices_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbServices.SelectedIndex >= 0 && cmbServices.SelectedIndex < _services.Count)
            {
                var selectedService = _services[cmbServices.SelectedIndex];

                // Обновляем информацию об услуге
                runServiceName.Text = selectedService.название_услуги;
                runPrice.Text = selectedService.цена.ToString();
                txtServiceDescription.Text = selectedService.описание;

                // Фильтруем сотрудников по выбранной услуге
                FilterEmployeesByService(selectedService.id_услуги);

                // Сбрасываем выбранного сотрудника
                cmbEmployees.SelectedIndex = -1;
                runEmployeeName.Text = "Не выбран";
                txtEmployeeSpecialization.Text = "";

                // Сбрасываем время
                ResetTimeSelection();

                UpdateDateTime();
            }
            else
            {
                // Сбрасываем все, если услуга не выбрана
                cmbEmployees.Items.Clear();
                runServiceName.Text = "Не выбрана";
                runPrice.Text = "0";
                txtServiceDescription.Text = "";
                cmbEmployees.IsEnabled = false;

                ResetTimeSelection();
            }
        }

        // Сброс выбора времени
        private void ResetTimeSelection()
        {
            timeButtonsPanel.Children.Clear();
            timeButtonsPanel.IsEnabled = false;
            _selectedTime = null;
            txtSelectedTime.Text = "Выберите мастера и дату для отображения времени";

            // Снимаем выделение с кнопки
            if (_lastSelectedTimeButton != null)
            {
                _lastSelectedTimeButton.Background = (SolidColorBrush)FindResource("TimeButtonBackground");
                _lastSelectedTimeButton.Foreground = (SolidColorBrush)FindResource("TimeButtonForeground");
                _lastSelectedTimeButton = null;
            }
        }

        // Фильтрация сотрудников по услуге
        private void FilterEmployeesByService(int serviceId)
        {
            _filteredEmployees.Clear();
            cmbEmployees.Items.Clear();

            List<int> allowedEmployeeIds = new List<int>();

            // Логика распределения услуг по сотрудникам
            if (serviceId >= 1 && serviceId <= 6) // Услуги 1-6
            {
                allowedEmployeeIds.AddRange(new[] { 1, 2, 3, 4 });
            }
            else if (serviceId >= 7 && serviceId <= 9) // Услуги 7-9
            {
                allowedEmployeeIds.AddRange(new[] { 5, 6 });
            }
            else if (serviceId == 10) // Услуга 10
            {
                allowedEmployeeIds.AddRange(new[] { 8, 11 });
            }
            else if (serviceId == 11) // Услуга 11
            {
                allowedEmployeeIds.Add(7);
            }
            else // Другие услуги (по умолчанию)
            {
                allowedEmployeeIds.AddRange(new[] { 1, 2, 3, 4 });
            }

            // Исключаем администраторов
            var nonAdminEmployees = _allEmployees
                .Where(e => allowedEmployeeIds.Contains(e.id_сотрудника) &&
                           e.должность?.ToLower() != "администратор" &&
                           e.должность?.ToLower() != "админ")
                .ToList();

            // Если нет не-администраторов, показываем всех
            if (!nonAdminEmployees.Any())
            {
                nonAdminEmployees = _allEmployees
                    .Where(e => allowedEmployeeIds.Contains(e.id_сотрудника))
                    .ToList();
            }

            // Добавляем сотрудников в список
            foreach (var employee in nonAdminEmployees)
            {
                _filteredEmployees.Add(employee);
                cmbEmployees.Items.Add($"{employee.ФИО} ({employee.должность})");
            }

            cmbEmployees.IsEnabled = _filteredEmployees.Any();

            // Если нет доступных мастеров
            if (!_filteredEmployees.Any())
            {
                MessageBox.Show($"Для услуги '{_services.First(s => s.id_услуги == serviceId).название_услуги}' нет доступных мастеров. Обратитесь к администратору.",
                    "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        // Обработчик изменения выбранного сотрудника
        private void CmbEmployees_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbEmployees.SelectedIndex >= 0 && cmbEmployees.SelectedIndex < _filteredEmployees.Count)
            {
                var employee = _filteredEmployees[cmbEmployees.SelectedIndex];
                runEmployeeName.Text = employee.ФИО;
                txtEmployeeSpecialization.Text = $"Должность: {employee.должность}";

                // Если выбраны дата и услуга, генерируем доступное время
                if (dpAppointmentDate.SelectedDate.HasValue &&
                    cmbServices.SelectedIndex >= 0)
                {
                    var serviceId = _services[cmbServices.SelectedIndex].id_услуги;
                    GenerateTimeButtons(dpAppointmentDate.SelectedDate.Value,
                                      employee.id_сотрудника, serviceId);
                }

                UpdateDateTime();
            }
            else
            {
                ResetTimeSelection();
            }
        }

        // Обработчик изменения даты
        private void DpAppointmentDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            // Если выбран мастер и услуга, генерируем время
            if (cmbEmployees.SelectedIndex >= 0 &&
                cmbServices.SelectedIndex >= 0 &&
                dpAppointmentDate.SelectedDate.HasValue)
            {
                var employee = _filteredEmployees[cmbEmployees.SelectedIndex];
                var serviceId = _services[cmbServices.SelectedIndex].id_услуги;
                GenerateTimeButtons(dpAppointmentDate.SelectedDate.Value,
                                  employee.id_сотрудника, serviceId);
            }
            else
            {
                ResetTimeSelection();
            }

            UpdateDateTime();
        }

        // Обновление отображения выбранной даты и времени
        private void UpdateDateTime()
        {
            if (dpAppointmentDate.SelectedDate.HasValue && _selectedTime.HasValue)
            {
                var date = dpAppointmentDate.SelectedDate.Value;
                runDateTime.Text = $"{date:dd.MM.yyyy} {_selectedTime.Value.ToString(@"hh\:mm")}";
            }
            else
            {
                runDateTime.Text = "Не выбрано";
            }
        }

        // Обработчик создания записи
        private void BtnCreateAppointment_Click(object sender, RoutedEventArgs e)
        {
            // Валидация выбора услуги
            if (cmbServices.SelectedItem == null)
            {
                MessageBox.Show("Выберите услугу", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Валидация выбора мастера
            if (cmbEmployees.SelectedItem == null)
            {
                MessageBox.Show("Выберите мастера", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Валидация выбора времени
            if (!_selectedTime.HasValue)
            {
                MessageBox.Show("Выберите время", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Валидация выбора даты
            if (!dpAppointmentDate.SelectedDate.HasValue)
            {
                MessageBox.Show("Выберите дату", "Внимание", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Проверка: нельзя записаться на прошедшее время сегодня
            if (dpAppointmentDate.SelectedDate.Value.Date == DateTime.Today.Date &&
                _selectedTime.Value < DateTime.Now.TimeOfDay)
            {
                MessageBox.Show("Вы не можете записаться на прошедшее время",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Получаем выбранные данные
            var selectedService = _services[cmbServices.SelectedIndex];
            var selectedEmployee = _filteredEmployees[cmbEmployees.SelectedIndex];
            var selectedDate = dpAppointmentDate.SelectedDate.Value;

            // Создаем новую запись
            var newAppointment = new Appointment
            {
                дата_записи = selectedDate,
                время_записи = _selectedTime.Value,
                id_клиента = App.AuthService.CurrentUser?.ClientId ?? 1, // ID текущего клиента
                id_услуги = selectedService.id_услуги,
                id_сотрудника = selectedEmployee.id_сотрудника
            };

            try
            {
                // Сохраняем запись в БД
                if (App.DatabaseService.AddAppointment(newAppointment))
                {
                    // Показываем подтверждение с деталями
                    MessageBox.Show($"Запись создана успешно!\n\n" +
                                  $"Дата: {newAppointment.дата_записи:dd.MM.yyyy}\n" +
                                  $"Время: {newAppointment.время_записи:hh\\:mm}\n" +
                                  $"Услуга: {selectedService.название_услуги}\n" +
                                  $"Мастер: {selectedEmployee.ФИО}\n" +
                                  $"Длительность: {selectedService.длительность} мин",
                        "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                    ResetForm(); // Сбрасываем форму
                }
                else
                {
                    MessageBox.Show("Ошибка при создании записи.",
                        "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при создании записи: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Сброс формы к начальному состоянию
        private void ResetForm()
        {
            cmbServices.SelectedIndex = -1;
            cmbEmployees.SelectedIndex = -1;
            dpAppointmentDate.SelectedDate = DateTime.Today;

            // Сбрасываем выделение времени
            if (_lastSelectedTimeButton != null)
            {
                _lastSelectedTimeButton.Background = (SolidColorBrush)FindResource("TimeButtonBackground");
                _lastSelectedTimeButton.Foreground = (SolidColorBrush)FindResource("TimeButtonForeground");
                _lastSelectedTimeButton = null;
            }

            _selectedTime = null;
            txtSelectedTime.Text = "Выберите мастера и дату для отображения времени";
            txtComment.Text = "";

            // Сбрасываем информацию
            runServiceName.Text = "Не выбрана";
            runEmployeeName.Text = "Не выбран";
            runDateTime.Text = "Не выбрано";
            runPrice.Text = "0";
            txtServiceDescription.Text = "";
            txtEmployeeSpecialization.Text = "";

            // Очищаем и блокируем список сотрудников
            cmbEmployees.Items.Clear();
            cmbEmployees.IsEnabled = false;

            // Очищаем панель времени
            timeButtonsPanel.Children.Clear();
            timeButtonsPanel.IsEnabled = false;
        }

        // Сброс выбранного времени
        private void ResetSelectedTime()
        {
            _selectedTime = null;
            if (_lastSelectedTimeButton != null)
            {
                _lastSelectedTimeButton.Background = (SolidColorBrush)FindResource("TimeButtonBackground");
                _lastSelectedTimeButton.Foreground = (SolidColorBrush)FindResource("TimeButtonForeground");
                _lastSelectedTimeButton = null;
            }
            txtSelectedTime.Text = "Выберите время";
        }
    }
}