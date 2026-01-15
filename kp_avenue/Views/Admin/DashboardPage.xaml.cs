using System;
using System.Windows.Controls;
using System.Linq;
using kp_avenue.Models;
using System.Collections.ObjectModel;
using System.Windows;

namespace kp_avenue.Views
{
    public partial class DashboardPage : Page
    {
        public DashboardPage()
        {
            InitializeComponent();
            LoadStatistics(); // Загружаем статистику при открытии страницы
            LoadRecentAppointments(); // Загружаем последние записи
        }

        // Загрузка всей статистики на дашборд
        private void LoadStatistics()
        {
            try
            {
                // Загружаем и отображаем основные показатели
                txtTotalServices.Text = GetTotalServicesCount().ToString(); // Всего услуг
                txtTotalClients.Text = GetTotalClientsCount().ToString(); // Всего клиентов
                txtMonthlyRevenue.Text = $"{GetMonthlyRevenue():N0} руб."; // Выручка за месяц
                txtActiveAppointments.Text = GetActiveAppointmentsCount().ToString(); // Активные записи
            }
            catch (Exception ex)
            {
                // Обработка ошибок при загрузке статистики
                Console.WriteLine($"Ошибка при загрузке статистики: {ex.Message}");
                txtTotalServices.Text = "0";
                txtTotalClients.Text = "0";
                txtActiveAppointments.Text = "0";
                txtMonthlyRevenue.Text = "0 руб.";
            }
        }

        // Расчет общего количества услуг
        private int GetTotalServicesCount()
        {
            try
            {
                var services = App.DatabaseService.GetAllServices();
                return services.Count;
            }
            catch
            {
                return 0; // В случае ошибки возвращаем 0
            }
        }

        // Расчет общего количества клиентов
        private int GetTotalClientsCount()
        {
            try
            {
                var clients = App.DatabaseService.GetAllClients();
                return clients.Count;
            }
            catch
            {
                return 0; // В случае ошибки возвращаем 0
            }
        }

        // Расчет количества активных записей (на сегодня и будущие даты)
        private int GetActiveAppointmentsCount()
        {
            try
            {
                var allAppointments = App.DatabaseService.GetAllAppointments();
                return allAppointments.Count(a => a.дата_записи >= DateTime.Today);
            }
            catch
            {
                return 0; // В случае ошибки возвращаем 0
            }
        }

        // Расчет выручки за текущий месяц
        private decimal GetMonthlyRevenue()
        {
            try
            {
                var allAppointments = App.DatabaseService.GetAllAppointments();
                var allServices = App.DatabaseService.GetAllServices();

                // Фильтруем записи за текущий месяц
                var currentMonthAppointments = allAppointments
                    .Where(a => a.дата_записи.Year == DateTime.Now.Year &&
                                a.дата_записи.Month == DateTime.Now.Month)
                    .ToList();

                decimal total = 0;
                foreach (var appointment in currentMonthAppointments)
                {
                    var service = allServices.FirstOrDefault(s => s.id_услуги == appointment.id_услуги);
                    if (service != null)
                    {
                        total += service.цена; // Суммируем цены услуг
                    }
                }

                return total;
            }
            catch
            {
                return 0; // В случае ошибки возвращаем 0
            }
        }

        // Загрузка последних записей для таблицы
        private void LoadRecentAppointments()
        {
            try
            {
                // Загружаем все записи и берем последние 5
                var allAppointments = App.DatabaseService.GetAllAppointments();
                var recentAppointments = allAppointments
                    .OrderByDescending(a => a.дата_записи) // Сначала новые записи
                    .ThenByDescending(a => a.время_записи)
                    .Take(5) // Берем только 5 последних
                    .ToList();

                // Загружаем дополнительные данные для отображения
                var clients = App.DatabaseService.GetAllClients();
                var services = App.DatabaseService.GetAllServices();
                var employees = App.DatabaseService.GetAllEmployees();

                // Создаем анонимные объекты для удобного отображения в DataGrid
                var displayData = recentAppointments.Select(a =>
                {
                    var client = clients.FirstOrDefault(c => c.id_клиента == a.id_клиента);
                    var service = services.FirstOrDefault(s => s.id_услуги == a.id_услуги);
                    var employee = employees.FirstOrDefault(e => e.id_сотрудника == a.id_сотрудника);

                    // Определяем статус записи по дате
                    string статус;
                    if (a.дата_записи < DateTime.Today)
                        статус = "Выполнена"; // Прошлая запись
                    else if (a.дата_записи == DateTime.Today)
                        статус = "Сегодня"; // Запись на сегодня
                    else
                        статус = "Запланирована"; // Будущая запись

                    // Возвращаем объект для отображения
                    return new
                    {
                        ДатаВремя = $"{a.дата_записи:dd.MM.yyyy} {a.время_записи:hh\\:mm}",
                        Клиент = client != null ? $"{client.фамилия} {client.имя}" : "Неизвестно",
                        Услуга = service?.название_услуги ?? "Неизвестно",
                        Сотрудник = employee != null ? $"{employee.фамилия} {employee.имя}" : "Не назначен",
                        Статус = статус
                    };
                }).ToList();

                // Привязываем данные к DataGrid
                dgRecentAppointments.ItemsSource = displayData;
            }
            catch (Exception ex)
            {
                // Логируем ошибку, но не показываем пользователю чтобы не портить интерфейс
                Console.WriteLine($"Ошибка при загрузке последних записей: {ex.Message}");
            }
        }

        // Обработчик кнопки обновления данных
        private void BtnRefresh_Click(object sender, RoutedEventArgs e)
        {
            LoadStatistics(); // Перезагружаем статистику
            LoadRecentAppointments(); // Перезагружаем последние записи
            MessageBox.Show("Статистика обновлена", "Обновлено",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}