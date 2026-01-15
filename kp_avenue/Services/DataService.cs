using System;
using System.Collections.Generic;
using System.Data;
using MySql.Data.MySqlClient;
using kp_avenue.Models;
using System.Collections.ObjectModel;
using System.Windows;
using System.Linq;

namespace kp_avenue.Services
{
    public class DatabaseService
    {
        private string connectionString;  // Строка для подключения к БД

        // Конструкторы для создания сервиса
        public DatabaseService()
        {
            // Стандартное подключение к локальной БД
            connectionString = "Server=localhost;Port=3306;Database=beauty_salon_AVENUE;uid=root;pwd=;";
        }

        public DatabaseService(string connectionString)
        {
            // Можно передать свою строку подключения
            this.connectionString = connectionString;
        }

        // Метод для создания подключения к MySQL
        private MySqlConnection GetConnection()
        {
            return new MySqlConnection(connectionString);
        }

        #region Методы для работы с записями (Zapisi)

        // Получаем все записи из таблицы Zapisi
        public List<Appointment> GetAllAppointments()
        {
            var appointments = new List<Appointment>();
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    // Сортируем по дате и времени - сначала новые записи
                    string query = "SELECT * FROM Zapisi ORDER BY data_zapisi DESC, vremya_zapisi DESC";

                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            // Создаем объект Appointment из данных БД
                            appointments.Add(new Appointment
                            {
                                id_записи = Convert.ToInt32(reader["id_zapisi"]),
                                дата_записи = Convert.ToDateTime(reader["data_zapisi"]),
                                время_записи = TimeSpan.Parse(reader["vremya_zapisi"].ToString()),
                                id_клиента = Convert.ToInt32(reader["id_klienta"]),
                                id_услуги = Convert.ToInt32(reader["id_uslugi"]),
                                // id_сотрудника может быть NULL, поэтому проверяем
                                id_сотрудника = reader["id_sotrudnika"] != DBNull.Value ?
                                                Convert.ToInt32(reader["id_sotrudnika"]) : 0
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // Логируем ошибку и показываем пользователю
                Console.WriteLine($"Ошибка при загрузке записей: {ex.Message}");
                MessageBox.Show($"Ошибка БД: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return appointments;
        }

        // Добавляем новую запись
        public bool AddAppointment(Appointment appointment)
        {
            try
            {
                using (var connection = new MySqlConnection(connectionString))
                {
                    connection.Open();
                    string query = @"
                INSERT INTO Zapisi (data_zapisi, vremya_zapisi, id_klienta, id_uslugi, id_sotrudnika)
                VALUES (@data_zapisi, @vremya_zapisi, @id_klienta, @id_uslugi, @id_sotrudnika)";

                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        // Защита от SQL-инъекций через параметры
                        cmd.Parameters.AddWithValue("@data_zapisi", appointment.дата_записи);
                        cmd.Parameters.AddWithValue("@vremya_zapisi", appointment.время_записи);
                        cmd.Parameters.AddWithValue("@id_klienta", appointment.id_клиента);
                        cmd.Parameters.AddWithValue("@id_uslugi", appointment.id_услуги);
                        cmd.Parameters.AddWithValue("@id_sotrudnika", appointment.id_сотрудника);

                        int result = cmd.ExecuteNonQuery();
                        return result > 0;  // True если добавлена хотя бы одна строка
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении записи: {ex.Message}");
                return false;
            }
        }

        // Обновляем существующую запись
        public bool UpdateAppointment(Appointment appointment)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    string query = "UPDATE Zapisi SET data_zapisi = @дата, vremya_zapisi = @время, " +
                                   "id_klienta = @клиент, id_uslugi = @услуга, id_sotrudnika = @сотрудник " +
                                   "WHERE id_zapisi = @id";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", appointment.id_записи);
                        cmd.Parameters.AddWithValue("@дата", appointment.дата_записи);
                        cmd.Parameters.AddWithValue("@время", appointment.время_записи);
                        cmd.Parameters.AddWithValue("@клиент", appointment.id_клиента);
                        cmd.Parameters.AddWithValue("@услуга", appointment.id_услуги);
                        cmd.Parameters.AddWithValue("@сотрудник", appointment.id_сотрудника);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при обновлении записи: {ex.Message}");
                MessageBox.Show($"Ошибка при обновлении записи: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        // Удаляем запись по ID
        public bool DeleteAppointment(int appointmentId)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    string query = "DELETE FROM Zapisi WHERE id_zapisi = @id";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", appointmentId);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при удалении записи: {ex.Message}");
                MessageBox.Show($"Ошибка при удалении записи: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        #endregion

        #region Методы для работы с услугами (Uslugi)

        // Получаем все услуги из БД
        public List<Service> GetAllServices()
        {
            var services = new List<Service>();
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    // Сортируем по алфавиту
                    string query = "SELECT * FROM Uslugi ORDER BY nazvanie_uslugi";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            services.Add(new Service
                            {
                                id_услуги = Convert.ToInt32(reader["id_uslugi"]),
                                название_услуги = reader["nazvanie_uslugi"].ToString(),
                                // Если описание NULL, используем пустую строку
                                описание = reader["opisanie"]?.ToString() ?? "",
                                длительность = Convert.ToInt32(reader["dlitelnost"]),
                                цена = Convert.ToDecimal(reader["cena"])
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при загрузке услуг: {ex.Message}");
                MessageBox.Show($"Ошибка при загрузке услуг: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return services;
        }

        // Для привязки данных в WPF используем ObservableCollection
        public ObservableCollection<Service> GetServicesObservable()
        {
            return new ObservableCollection<Service>(GetAllServices());
        }

        // Добавляем новую услугу
        public bool AddService(Service service)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    string query = "INSERT INTO Uslugi (nazvanie_uslugi, opisanie, dlitelnost, cena) " +
                                   "VALUES (@название, @описание, @длительность, @цена)";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@название", service.название_услуги);
                        cmd.Parameters.AddWithValue("@описание", service.описание ?? "");
                        cmd.Parameters.AddWithValue("@длительность", service.длительность);
                        cmd.Parameters.AddWithValue("@цена", service.цена);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при добавлении услуги: {ex.Message}");
                MessageBox.Show($"Ошибка при добавлении услуги: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        // Обновляем услугу
        public bool UpdateService(Service service)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    string query = "UPDATE Uslugi SET nazvanie_uslugi = @название, opisanie = @описание, " +
                                   "dlitelnost = @длительность, cena = @цена WHERE id_uslugi = @id";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", service.id_услуги);
                        cmd.Parameters.AddWithValue("@название", service.название_услуги);
                        cmd.Parameters.AddWithValue("@описание", service.описание ?? "");
                        cmd.Parameters.AddWithValue("@длительность", service.длительность);
                        cmd.Parameters.AddWithValue("@цена", service.цена);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при обновлении услуги: {ex.Message}");
                MessageBox.Show($"Ошибка при обновлении услуги: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        // Удаляем услугу по ID
        public bool DeleteService(int serviceId)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    string query = "DELETE FROM Uslugi WHERE id_uslugi = @id";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", serviceId);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при удалении услуги: {ex.Message}");
                MessageBox.Show($"Ошибка при удалении услуги: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        #endregion

        #region Методы для работы с сотрудниками (Sotrudniki)

        // Получаем всех сотрудников
        public List<Employee> GetAllEmployees()
        {
            var employees = new List<Employee>();
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    // Сортируем по фамилии и имени
                    string query = "SELECT * FROM Sotrudniki ORDER BY familiya, imya";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            employees.Add(new Employee
                            {
                                id_сотрудника = Convert.ToInt32(reader["id_sotrudnika"]),
                                фамилия = reader["familiya"].ToString(),
                                имя = reader["imya"].ToString(),
                                // Отчество, телефон и email могут быть NULL
                                отчество = reader["otchestvo"]?.ToString() ?? "",
                                должность = reader["dolzhnost"].ToString(),
                                телефон = reader["telefon"]?.ToString() ?? "",
                                email = reader["email"]?.ToString() ?? ""
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при загрузке сотрудников: {ex.Message}");
                MessageBox.Show($"Ошибка при загрузке сотрудников: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return employees;
        }

        // ObservableCollection для привязки к интерфейсу WPF
        public ObservableCollection<Employee> GetEmployeesObservable()
        {
            return new ObservableCollection<Employee>(GetAllEmployees());
        }

        // Добавляем нового сотрудника
        public bool AddEmployee(Employee employee)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    string query = "INSERT INTO Sotrudniki (familiya, imya, otchestvo, dolzhnost, telefon, email) " +
                                   "VALUES (@фамилия, @имя, @отчество, @должность, @телефон, @email)";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@фамилия", employee.фамилия);
                        cmd.Parameters.AddWithValue("@имя", employee.имя);
                        cmd.Parameters.AddWithValue("@отчество", employee.отчество ?? "");
                        cmd.Parameters.AddWithValue("@должность", employee.должность);
                        cmd.Parameters.AddWithValue("@телефон", employee.телефон);
                        cmd.Parameters.AddWithValue("@email", employee.email ?? "");
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при добавлении сотрудника: {ex.Message}");
                MessageBox.Show($"Ошибка при добавлении сотрудника: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        // Обновляем данные сотрудника
        public bool UpdateEmployee(Employee employee)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    string query = "UPDATE Sotrudniki SET familiya = @фамилия, imya = @имя, otchestvo = @отчество, " +
                                   "dolzhnost = @должность, telefon = @телефон, email = @email " +
                                   "WHERE id_sotrudnika = @id";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", employee.id_сотрудника);
                        cmd.Parameters.AddWithValue("@фамилия", employee.фамилия);
                        cmd.Parameters.AddWithValue("@имя", employee.имя);
                        cmd.Parameters.AddWithValue("@отчество", employee.отчество ?? "");
                        cmd.Parameters.AddWithValue("@должность", employee.должность);
                        cmd.Parameters.AddWithValue("@телефон", employee.телефон);
                        cmd.Parameters.AddWithValue("@email", employee.email ?? "");
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при обновлении сотрудника: {ex.Message}");
                MessageBox.Show($"Ошибка при обновлении сотрудника: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        // Удаляем сотрудника
        public bool DeleteEmployee(int employeeId)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    string query = "DELETE FROM Sotrudniki WHERE id_sotrudnika = @id";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", employeeId);
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при удалении сотрудника: {ex.Message}");
                MessageBox.Show($"Ошибка при удалении сотрудника: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        #endregion

        #region Методы для работы с клиентами (Klienty)

        // Получаем всех клиентов
        public List<Client> GetAllClients()
        {
            var clients = new List<Client>();
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    // Сортируем по фамилии и имени
                    string query = "SELECT * FROM Klienty ORDER BY familiya, imya";
                    using (var cmd = new MySqlCommand(query, connection))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            clients.Add(new Client
                            {
                                id_клиента = Convert.ToInt32(reader["id_klienta"]),
                                фамилия = reader["familiya"].ToString(),
                                имя = reader["imya"].ToString(),
                                отчество = reader["otchestvo"]?.ToString() ?? "",
                                телефон = reader["telefon"]?.ToString() ?? "",
                                email = reader["email"]?.ToString() ?? ""
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при загрузке клиентов: {ex.Message}");
                MessageBox.Show($"Ошибка при загрузке клиентов: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
            return clients;
        }

        // Для привязки в WPF
        public ObservableCollection<Client> GetClientsObservable()
        {
            return new ObservableCollection<Client>(GetAllClients());
        }

        // Добавляем нового клиента
        public bool AddClient(Client client)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    string query = "INSERT INTO Klienty (familiya, imya, otchestvo, telefon, email) " +
                                   "VALUES (@фамилия, @имя, @отчество, @телефон, @email)";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@фамилия", client.фамилия);
                        cmd.Parameters.AddWithValue("@имя", client.имя);
                        cmd.Parameters.AddWithValue("@отчество", client.отчество ?? "");
                        cmd.Parameters.AddWithValue("@телефон", client.телефон);
                        cmd.Parameters.AddWithValue("@email", client.email ?? "");
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при добавлении клиента: {ex.Message}");
                MessageBox.Show($"Ошибка при добавлении клиента: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        // Обновляем данные клиента
        public bool UpdateClient(Client client)
        {
            try
            {
                using (var connection = GetConnection())
                {
                    connection.Open();
                    string query = "UPDATE Klienty SET familiya = @фамилия, imya = @имя, " +
                                   "otchestvo = @отчество, telefon = @телефон, email = @email " +
                                   "WHERE id_klienta = @id";
                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@id", client.id_клиента);
                        cmd.Parameters.AddWithValue("@фамилия", client.фамилия);
                        cmd.Parameters.AddWithValue("@имя", client.имя);
                        cmd.Parameters.AddWithValue("@отчество", client.отчество ?? "");
                        cmd.Parameters.AddWithValue("@телефон", client.телефон);
                        cmd.Parameters.AddWithValue("@email", client.email ?? "");
                        return cmd.ExecuteNonQuery() > 0;
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Ошибка при обновлении клиента: {ex.Message}");
                MessageBox.Show($"Ошибка при обновлении клиента: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        #endregion
    }
}