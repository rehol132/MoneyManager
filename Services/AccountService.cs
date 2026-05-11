using System;
using System.Data;
using System.Data.SqlClient;

namespace MoneyManager.Services
{
    public class AccountService
    {
        private readonly string _connectionString;

        public AccountService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public DataTable GetAccounts(int userId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "SELECT * FROM ACCOUNTS WHERE user_id = @uid AND is_active = 1 ORDER BY created_at DESC";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", userId);
                    DataTable dt = new DataTable();
                    dt.Load(cmd.ExecuteReader());
                    return dt;
                }
            }
        }

        public int GetFirstAccountId(int userId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "SELECT TOP 1 id FROM ACCOUNTS WHERE user_id = @uid ORDER BY created_at";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", userId);
                    object result = cmd.ExecuteScalar();
                    return result != null ? Convert.ToInt32(result) : 0;
                }
            }
        }

        public DataRow GetAccountById(int accountId, int userId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "SELECT * FROM ACCOUNTS WHERE id = @id AND user_id = @uid";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@id", accountId);
                    cmd.Parameters.AddWithValue("@uid", userId);
                    DataTable dt = new DataTable();
                    dt.Load(cmd.ExecuteReader());
                    return dt.Rows.Count > 0 ? dt.Rows[0] : null;
                }
            }
        }

        public void CreateAccount(int userId, string name, string type, decimal initialBalance, string currencyCode = "RUB")
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = @"INSERT INTO ACCOUNTS (user_id, currency_code, name, type, initial_balance, current_balance, created_at) 
                                VALUES (@uid, @curr, @name, @type, @initial, @current, GETDATE())";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", userId);
                    cmd.Parameters.AddWithValue("@curr", currencyCode);
                    cmd.Parameters.AddWithValue("@name", name);
                    cmd.Parameters.AddWithValue("@type", type);
                    cmd.Parameters.AddWithValue("@initial", initialBalance);
                    cmd.Parameters.AddWithValue("@current", initialBalance);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void UpdateAccount(int accountId, string name, string type)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "UPDATE ACCOUNTS SET name = @name, type = @type WHERE id = @id";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@name", name);
                    cmd.Parameters.AddWithValue("@type", type);
                    cmd.Parameters.AddWithValue("@id", accountId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void UpdateAccountBalance(int accountId, decimal newBalance)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "UPDATE ACCOUNTS SET current_balance = @balance WHERE id = @id";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@balance", newBalance);
                    cmd.Parameters.AddWithValue("@id", accountId);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void DeleteAccount(int accountId, int userId)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "UPDATE ACCOUNTS SET is_active = 0 WHERE id = @id AND user_id = @uid";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@id", accountId);
                    cmd.Parameters.AddWithValue("@uid", userId);
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}