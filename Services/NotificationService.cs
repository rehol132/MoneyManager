using System;
using System.Data;
using System.Data.SqlClient;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using MoneyManager.Models;

namespace MoneyManager.Services
{
    public class NotificationService
    {
        private readonly string _connectionString;

        public NotificationService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public UserNotification GetSettings(int userId)
        {
            var settings = new UserNotification { UserId = userId };
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "SELECT * FROM USER_NOTIFICATIONS WHERE user_id = @uid";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@uid", userId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                settings.IsEnabled = Convert.ToBoolean(reader["is_enabled"]);
                                settings.SmtpServer = reader["smtp_server"].ToString();
                                settings.SmtpPort = Convert.ToInt32(reader["smtp_port"]);
                                settings.SmtpUser = reader["smtp_user"].ToString();
                                settings.SmtpPass = reader["smtp_pass"].ToString();
                                settings.SmtpFrom = reader["smtp_from"].ToString();
                                settings.RecipientEmail = reader["recipient_email"].ToString();
                                settings.IsSslEnabled = Convert.ToBoolean(reader["is_ssl_enabled"]);
                            }
                        }
                    }
                }
            }
            catch { }
            return settings;
        }

        public void SaveSettings(UserNotification settings)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string checkQuery = "SELECT COUNT(*) FROM USER_NOTIFICATIONS WHERE user_id = @uid";
                using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                {
                    checkCmd.Parameters.AddWithValue("@uid", settings.UserId);
                    int count = Convert.ToInt32(checkCmd.ExecuteScalar());

                    string query = count > 0
                        ? "UPDATE USER_NOTIFICATIONS SET is_enabled=@en, smtp_server=@srv, smtp_port=@port, smtp_user=@usr, smtp_pass=@pass, smtp_from=@from, recipient_email=@rec, is_ssl_enabled=@ssl WHERE user_id=@uid"
                        : "INSERT INTO USER_NOTIFICATIONS (user_id, is_enabled, smtp_server, smtp_port, smtp_user, smtp_pass, smtp_from, recipient_email, is_ssl_enabled) VALUES (@uid, @en, @srv, @port, @usr, @pass, @from, @rec, @ssl)";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@uid", settings.UserId);
                        cmd.Parameters.AddWithValue("@en", settings.IsEnabled);
                        cmd.Parameters.AddWithValue("@srv", settings.SmtpServer);
                        cmd.Parameters.AddWithValue("@port", settings.SmtpPort);
                        cmd.Parameters.AddWithValue("@usr", settings.SmtpUser ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@pass", settings.SmtpPass ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@from", settings.SmtpFrom ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@rec", settings.RecipientEmail ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@ssl", settings.IsSslEnabled);
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        public async Task<bool> SendEmailAsync(UserNotification settings, string subject, string body)
        {
            if (!settings.IsEnabled || string.IsNullOrWhiteSpace(settings.SmtpServer)) return false;

            try
            {
                using (var client = new SmtpClient(settings.SmtpServer, settings.SmtpPort))
                {
                    client.EnableSsl = settings.IsSslEnabled;
                    if (!string.IsNullOrWhiteSpace(settings.SmtpUser))
                        client.Credentials = new NetworkCredential(settings.SmtpUser, settings.SmtpPass);

                    var mail = new MailMessage
                    {
                        From = new MailAddress(settings.SmtpFrom ?? settings.SmtpUser, "Money Manager"),
                        Subject = subject,
                        Body = body,
                        IsBodyHtml = true
                    };
                    mail.To.Add(settings.RecipientEmail);
                    await client.SendMailAsync(mail);
                    return true;
                }
            }
            catch { return false; }
        }
    }
}