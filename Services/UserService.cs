using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using MoneyManager.Helpers;
using MoneyManager.Models;

namespace MoneyManager.Services
{
    public class UserService
    {
        private readonly string _connectionString;
        public UserService(string connectionString) { _connectionString = connectionString; }

        public bool RegisterUser(string username, string password, string email, string firstName = null, string lastName = null, string phone = null, DateTime? dateOfBirth = null)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();

                    string checkQuery = "SELECT COUNT(*) FROM USERS WHERE username = @username";
                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@username", username);
                        if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0) return false;
                    }

                    string hashedPassword = CryptoHelper.HashPassword(password);

                    // 🔥 ИСПРАВЛЕНО: password_hash вместо password
                    string insertQuery = @"INSERT INTO USERS 
    (username, password_hash, email, first_name, last_name, date_of_birth, phone, default_currency, created_at, theme_pref) 
    VALUES (@username, @password, @email, @firstName, @lastName, @dob, @phone, 'RUB', GETDATE(), 'Light')";

                    using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        cmd.Parameters.AddWithValue("@password", hashedPassword); // 🔥 Здесь password_hash в БД
                        cmd.Parameters.AddWithValue("@email", email ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@firstName", string.IsNullOrWhiteSpace(firstName) ? (object)DBNull.Value : firstName);
                        cmd.Parameters.AddWithValue("@lastName", string.IsNullOrWhiteSpace(lastName) ? (object)DBNull.Value : lastName);
                        cmd.Parameters.AddWithValue("@dob", dateOfBirth.HasValue ? (object)dateOfBirth.Value : DBNull.Value);
                        cmd.Parameters.AddWithValue("@phone", string.IsNullOrWhiteSpace(phone) ? (object)DBNull.Value : phone);
                        cmd.ExecuteNonQuery();
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        public int LoginUser(string username, string password)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string hashedPassword = CryptoHelper.HashPassword(password);

                    // 🔥 ИСПРАВЛЕНО: password_hash вместо password
                    string query = "SELECT id FROM USERS WHERE username = @username AND password_hash = @password";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@username", username);
                        cmd.Parameters.AddWithValue("@password", hashedPassword);
                        object result = cmd.ExecuteScalar();
                        return result != null ? Convert.ToInt32(result) : -1;
                    }
                }
            }
            catch { return -1; }
        }

        public User GetUserById(int userId)
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "SELECT * FROM USERS WHERE id = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", userId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return new User
                                {
                                    Id = userId,
                                    Username = reader["username"] != DBNull.Value ? reader["username"].ToString() : "",
                                    Email = reader["email"] != DBNull.Value ? reader["email"].ToString() : "",
                                    FirstName = reader["first_name"] != DBNull.Value ? reader["first_name"].ToString() : "",
                                    LastName = reader["last_name"] != DBNull.Value ? reader["last_name"].ToString() : "",
                                    Phone = reader["phone"] != DBNull.Value ? reader["phone"].ToString() : "",
                                    DateOfBirth = reader["date_of_birth"] != DBNull.Value ? Convert.ToDateTime(reader["date_of_birth"]) : (DateTime?)null,
                                    MonthlySalary = reader["monthly_salary"] != DBNull.Value ? Convert.ToDecimal(reader["monthly_salary"]) : 0,
                                    TargetSavings = reader["target_savings"] != DBNull.Value ? Convert.ToDecimal(reader["target_savings"]) : 0,
                                    AvatarPath = reader["avatar_path"] != DBNull.Value ? reader["avatar_path"].ToString() : "",
                                    ThemePref = reader["theme_pref"] != DBNull.Value ? reader["theme_pref"].ToString() : "Light"
                                };
                            }
                        }
                    }
                }
            }
            catch { }
            return null;
        }

        public void UpdateProfile(int userId, string username, string email, string firstName, string lastName, string phone, DateTime? dateOfBirth, decimal monthlySalary, decimal targetSavings)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = @"UPDATE USERS SET username=@u, email=@e, first_name=@fn, last_name=@ln, phone=@p, date_of_birth=@dob, monthly_salary=@sal, target_savings=@tar WHERE id=@id";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@u", username); cmd.Parameters.AddWithValue("@e", email);
                    cmd.Parameters.AddWithValue("@fn", string.IsNullOrWhiteSpace(firstName) ? (object)DBNull.Value : firstName);
                    cmd.Parameters.AddWithValue("@ln", string.IsNullOrWhiteSpace(lastName) ? (object)DBNull.Value : lastName);
                    cmd.Parameters.AddWithValue("@p", string.IsNullOrWhiteSpace(phone) ? (object)DBNull.Value : phone);
                    cmd.Parameters.AddWithValue("@dob", dateOfBirth.HasValue ? (object)dateOfBirth.Value : DBNull.Value);
                    cmd.Parameters.AddWithValue("@sal", monthlySalary); cmd.Parameters.AddWithValue("@tar", targetSavings);
                    cmd.Parameters.AddWithValue("@id", userId); cmd.ExecuteNonQuery();
                }
            }
        }

        public void UpdateTheme(int userId, string theme)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString)) { conn.Open(); new SqlCommand("UPDATE USERS SET theme_pref=@t WHERE id=@id", conn).WithParameters("@t", theme, "@id", userId).ExecuteNonQuery(); }
        }

        public void UpdateAvatar(int userId, string path)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString)) { conn.Open(); new SqlCommand("UPDATE USERS SET avatar_path=@p WHERE id=@id", conn).WithParameters("@p", string.IsNullOrWhiteSpace(path) ? (object)DBNull.Value : path, "@id", userId).ExecuteNonQuery(); }
        }

        public void DeleteUser(int userId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString)) { conn.Open(); new SqlCommand("DELETE FROM USERS WHERE id=@id", conn).WithParameters("@id", userId).ExecuteNonQuery(); }
        }
    }

    public static class SqlExtensions { public static SqlCommand WithParameters(this SqlCommand cmd, params object[] parameters) { for (int i = 0; i < parameters.Length; i += 2) cmd.Parameters.AddWithValue(parameters[i].ToString(), parameters[i + 1] ?? DBNull.Value); return cmd; } }
}