using kp_avenue.Models;
using MySql.Data.MySqlClient;
using System;
using System.Linq;
using System.Windows;

namespace kp_avenue.Services
{
    public class AuthService
    {
        private string _connectionString;
        public User CurrentUser { get; private set; }

        public AuthService()
        {
            _connectionString = "Server=localhost;Port=3306;Database=beauty_salon_AVENUE;uid=root;pwd=;";
        }

        public bool Login(string login, string password)
        {
            try
            {
                using (var connection = new MySqlConnection(_connectionString))
                {
                    connection.Open();

                    string query = @"
                    SELECT u.*, k.id_klienta 
                    FROM Users u 
                    LEFT JOIN Klienty k ON u.ClientId = k.id_klienta 
                    WHERE u.Login = @login 
                    AND u.Password = @password;";

                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@login", login);
                        cmd.Parameters.AddWithValue("@password", password);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {

                                CurrentUser = new User
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    Login = reader["Login"].ToString(),
                                    PasswordHash = reader["Password"].ToString(),
                                    Role = reader["Role"].ToString(),
                                    ClientId = reader["id_klienta"] != DBNull.Value ?
                                               Convert.ToInt32(reader["id_klienta"]) : (int?)null
                                };
                                return true;
                            }
                            else
                            {
                                MessageBox.Show("Пользователь не найден. Проверьте логин и пароль.",
                                              "Ошибка",
                                              MessageBoxButton.OK,
                                              MessageBoxImage.Warning);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при входе:\n{ex.Message}\n\n{ex.StackTrace}",
                              "Ошибка подключения",
                              MessageBoxButton.OK,
                              MessageBoxImage.Error);
                return false;
            }

            return false;
        }

        public void Logout()
        {
            CurrentUser = null;
        }

        public bool IsAdmin()
        {
            return CurrentUser?.Role == "Admin";
        }

        public bool IsUser()
        {
            return CurrentUser?.Role == "User";
        }
    }
}