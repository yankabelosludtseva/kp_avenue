using System;
using System.Windows;
using System.Windows.Controls;
using System.Collections.ObjectModel;
using System.Linq;
using kp_avenue.Models;
using System.Collections.Generic;

namespace kp_avenue.Views.User
{
    public partial class MyAppointmentsPage : Page
    {
        // Класс для отображения записей в таблице
        public class AppointmentDisplay
        {
            public int Id { get; set; } // ID записи
            public string Date { get; set; } // Дата в формате строки
            public string Time { get; set; } // Время в формате строки
            public string Service { get; set; } // Название услуги
            public string Master { get; set; } // ФИО мастера
            public decimal Price { get; set; } // Цена услуги
        }

        private ObservableCollection<AppointmentDisplay> _appointments; // Коллекция для отображения
        private int _currentUserId; // ID текущего пользователя (клиента)

        public MyAppointmentsPage()
        {
            InitializeComponent();
            // Получаем ID клиента из текущей авторизации
            _currentUserId = App.AuthService.CurrentUser?.ClientId ?? 1;
            LoadAppointments(); // Загружаем записи при открытии страницы
        }

        // Основной метод загрузки записей
        private void LoadAppointments()
        {
            try
            {
                _appointments = new ObservableCollection<AppointmentDisplay>();
                var loadedAppointments = LoadAppointmentsFromDatabase();

                // Добавляем загруженные записи в коллекцию
                foreach (var appointment in loadedAppointments)
                {
                    _appointments.Add(appointment);
                }

                // Привязываем коллекцию к DataGrid
                dgMyAppointments.ItemsSource = _appointments;
            }
            catch (Exception ex)
            {
                // Обработка ошибок при загрузке
                MessageBox.Show($"Ошибка при загрузке записей: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Загрузка записей из базы данных
        private List<AppointmentDisplay> LoadAppointmentsFromDatabase()
        {
            var result = new List<AppointmentDisplay>();

            try
            {
                // Загружаем все записи из БД и фильтруем по текущему пользователю
                var clientAppointments = App.DatabaseService.GetAllAppointments()
                    .Where(a => a.id_клиента == _currentUserId) // Только записи текущего клиента
                    .OrderByDescending(a => a.дата_записи) // Сначала новые записи
                    .ThenByDescending(a => a.время_записи)
                    .ToList();

                // Если у клиента есть записи
                if (clientAppointments.Any())
                {
                    // Загружаем дополнительные данные для отображения
                    var services = App.DatabaseService.GetAllServices();
                    var employees = App.DatabaseService.GetAllEmployees();

                    // Преобразуем записи в формат для отображения
                    foreach (var appointment in clientAppointments)
                    {
                        var service = services.FirstOrDefault(s => s.id_услуги == appointment.id_услуги);
                        var employee = employees.FirstOrDefault(e => e.id_сотрудника == appointment.id_сотрудника);

                        result.Add(new AppointmentDisplay
                        {
                            Id = appointment.id_записи, // ID записи из БД
                            Date = appointment.дата_записи.ToString("dd.MM.yyyy"), // Форматированная дата
                            Time = appointment.время_записи.ToString(@"hh\:mm"), // Форматированное время
                            Service = service?.название_услуги ?? "Неизвестно", // Название услуги или заглушка
                            Master = employee != null ? $"{employee.фамилия} {employee.имя}" : "Не назначен", // Мастер или заглушка
                            Price = service?.цена ?? 0 // Цена услуги или 0
                        });
                    }
                }
                else
                {
                    // Если записей нет, показываем информационное сообщение
                    MessageBox.Show("У вас пока нет записей",
                        "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception ex)
            {
                // Логируем и показываем ошибку загрузки
                Console.WriteLine($"Ошибка при загрузке записей: {ex.Message}");
                MessageBox.Show($"Ошибка загрузки данных: {ex.Message}",
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return result; // Возвращаем список записей (пустой или заполненный)
        }
    }
}