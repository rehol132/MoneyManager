using System;
using System.Data;
using System.Data.SqlClient;

namespace MoneyManager.Services
{
    public class TransactionService
    {
        private readonly string _connectionString;

        public TransactionService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public void AddTransaction(int userId, int accountId, int categoryId, string type, decimal amount, DateTime date, string description, string currencyCode)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                SqlTransaction transaction = conn.BeginTransaction();

                try
                {
                    string insertQuery = @"INSERT INTO TRANSACTIONS 
                        (user_id, account_id, category_id, type, amount, date, description, currency_code, created_at) 
                        VALUES (@uid, @aid, @cid, @type, @amount, @date, @desc, @curr, GETDATE())";

                    using (SqlCommand cmd = new SqlCommand(insertQuery, conn, transaction))
                    {
                        cmd.Parameters.AddWithValue("@uid", userId);
                        cmd.Parameters.AddWithValue("@aid", accountId);
                        cmd.Parameters.AddWithValue("@cid", categoryId);
                        cmd.Parameters.AddWithValue("@type", type);
                        cmd.Parameters.AddWithValue("@amount", amount);
                        cmd.Parameters.AddWithValue("@date", date);
                        cmd.Parameters.AddWithValue("@desc", string.IsNullOrWhiteSpace(description) ? (object)DBNull.Value : description);
                        cmd.Parameters.AddWithValue("@curr", currencyCode);
                        cmd.ExecuteNonQuery();
                    }

                    decimal balanceChange = type == "Income" ? amount : -amount;
                    string updateBalanceQuery = @"UPDATE ACCOUNTS SET current_balance = current_balance + @change WHERE id = @aid";

                    using (SqlCommand cmd = new SqlCommand(updateBalanceQuery, conn, transaction))
                    {
                        cmd.Parameters.AddWithValue("@change", balanceChange);
                        cmd.Parameters.AddWithValue("@aid", accountId);
                        int rows = cmd.ExecuteNonQuery();
                        if (rows == 0) throw new Exception("Не удалось обновить баланс счета");
                    }

                    transaction.Commit();
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    throw new Exception("Ошибка при добавлении транзакции: " + ex.Message);
                }
            }
        }

        public decimal GetTotalAmount(int userId, string type, DateTime? fromDate, DateTime? toDate)
        {
            decimal total = 0;
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "SELECT ISNULL(SUM(amount), 0) FROM TRANSACTIONS WHERE user_id = @uid AND type = @type";
                if (fromDate.HasValue) query += " AND CAST(date AS DATE) >= CAST(@fromDate AS DATE)";
                if (toDate.HasValue) query += " AND CAST(date AS DATE) <= CAST(@toDate AS DATE)";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", userId);
                    cmd.Parameters.AddWithValue("@type", type);
                    if (fromDate.HasValue) cmd.Parameters.AddWithValue("@fromDate", fromDate.Value);
                    if (toDate.HasValue) cmd.Parameters.AddWithValue("@toDate", toDate.Value);
                    total = Convert.ToDecimal(cmd.ExecuteScalar());
                }
            }

            return total;

        }
            public DataRow GetTransactionById(int id)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "SELECT t.*, c.name as category_name FROM TRANSACTIONS t JOIN CATEGORIES c ON t.category_id = c.id WHERE t.id = @id";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@id", id);
                    DataTable dt = new DataTable();
                    dt.Load(cmd.ExecuteReader());
                    return dt.Rows.Count > 0 ? dt.Rows[0] : null;
                }
            }
        }

        public void UpdateTransaction(int id, int categoryId, decimal amount, DateTime date, string description)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                SqlTransaction tran = conn.BeginTransaction();
                try
                {
                    // 1. Получаем старые данные
                    string getOld = "SELECT amount, type, account_id FROM TRANSACTIONS WHERE id = @id";
                    decimal oldAmount = 0; string type = ""; int accountId = 0;
                    using (SqlCommand cmd = new SqlCommand(getOld, conn, tran))
                    {
                        cmd.Parameters.AddWithValue("@id", id);
                        using (SqlDataReader r = cmd.ExecuteReader())
                        {
                            if (r.Read()) { oldAmount = r.GetDecimal(0); type = r.GetString(1); accountId = r.GetInt32(2); }
                        }
                    }

                    // 2. Обновляем запись
                    string upd = "UPDATE TRANSACTIONS SET category_id=@cid, amount=@amt, date=@dt, description=@desc WHERE id=@id";
                    using (SqlCommand cmd = new SqlCommand(upd, conn, tran))
                    {
                        cmd.Parameters.AddWithValue("@cid", categoryId);
                        cmd.Parameters.AddWithValue("@amt", amount);
                        cmd.Parameters.AddWithValue("@dt", date);
                        cmd.Parameters.AddWithValue("@desc", (object)description ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@id", id);
                        cmd.ExecuteNonQuery();
                    }

                    // 3. Корректируем баланс счета
                    decimal oldChange = type == "Income" ? oldAmount : -oldAmount;
                    decimal newChange = type == "Income" ? amount : -amount;
                    decimal diff = newChange - oldChange;

                    string adj = "UPDATE ACCOUNTS SET current_balance = current_balance + @diff WHERE id = @aid";
                    using (SqlCommand cmd = new SqlCommand(adj, conn, tran))
                    {
                        cmd.Parameters.AddWithValue("@diff", diff);
                        cmd.Parameters.AddWithValue("@aid", accountId);
                        cmd.ExecuteNonQuery();
                    }

                    tran.Commit();
                }
                catch { tran.Rollback(); throw; }
            }
        }
    }
    }