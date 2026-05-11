using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using System.Text;
using iTextSharp.text;
using iTextSharp.text.pdf;

namespace MoneyManager.Services
{
    public class ReportService
    {
        private readonly string _connectionString;

        public ReportService(string connectionString)
        {
            _connectionString = connectionString;
        }

        public void ExportToExcel(int userId, string filePath, DateTime? fromDate = null, DateTime? toDate = null)
        {
            using (var writer = new StreamWriter(filePath, false, new UTF8Encoding(true)))
            {
                writer.WriteLine("Дата;Категория;Описание;Тип;Сумма;Счёт");

                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    // 🔥 ИСПРАВЛЕНО: добавлены алиасы t, c, a
                    string query = @"SELECT t.date, c.name as category_name, t.description, t.type, t.amount, a.name as account_name 
                                     FROM TRANSACTIONS t
                                     LEFT JOIN CATEGORIES c ON t.category_id = c.id
                                     LEFT JOIN ACCOUNTS a ON t.account_id = a.id
                                     WHERE t.user_id = @uid";

                    if (fromDate.HasValue) query += " AND t.date >= @from";
                    if (toDate.HasValue) query += " AND t.date <= @to";
                    query += " ORDER BY t.date DESC";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@uid", userId);
                        if (fromDate.HasValue) cmd.Parameters.AddWithValue("@from", fromDate.Value);
                        if (toDate.HasValue) cmd.Parameters.AddWithValue("@to", toDate.Value);

                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string date = Convert.ToDateTime(reader["date"]).ToString("dd.MM.yyyy");
                                string category = reader["category_name"] != DBNull.Value ? reader["category_name"].ToString() : "";
                                string desc = reader["description"] != DBNull.Value ? reader["description"].ToString() : "";
                                string type = reader["type"].ToString() == "Income" ? "Доход" : "Расход";
                                decimal amount = Convert.ToDecimal(reader["amount"]);
                                string account = reader["account_name"] != DBNull.Value ? reader["account_name"].ToString() : "";

                                writer.WriteLine($"{date};{category};{desc};{type};{amount};{account}");
                            }
                        }
                    }
                }
            }
        }

        public void ExportToPdf(int userId, string userName, string filePath, DateTime? fromDate = null, DateTime? toDate = null)
        {
            Document document = new Document(PageSize.A4.Rotate(), 25, 25, 40, 30);
            PdfWriter.GetInstance(document, new FileStream(filePath, FileMode.Create));
            document.Open();

            BaseFont bfArial = BaseFont.CreateFont(@"C:\Windows\Fonts\arial.ttf", BaseFont.IDENTITY_H, BaseFont.EMBEDDED);
            Font titleFont = new Font(bfArial, 24, Font.BOLD);
            Font headerFont = new Font(bfArial, 10, Font.BOLD);
            Font normalFont = new Font(bfArial, 9, Font.NORMAL);

            document.Add(new Paragraph("Money Manager", titleFont) { Alignment = Element.ALIGN_CENTER, SpacingAfter = 5 });
            document.Add(new Paragraph("ФИНАНСОВЫЙ ОТЧЁТ", new Font(bfArial, 14, Font.BOLD)) { Alignment = Element.ALIGN_CENTER, SpacingAfter = 5 });
            document.Add(new Paragraph($"Пользователь: {userName}", normalFont) { Alignment = Element.ALIGN_CENTER, SpacingAfter = 15 });

            PdfPTable table = new PdfPTable(6);
            table.WidthPercentage = 100;
            table.SetWidths(new float[] { 15, 20, 30, 15, 15, 20 });

            string[] headers = { "Дата", "Категория", "Описание", "Тип", "Сумма", "Счёт" };
            foreach (string h in headers)
            {
                PdfPCell cell = new PdfPCell(new Phrase(h, headerFont)) { BackgroundColor = new BaseColor(102, 126, 234), HorizontalAlignment = Element.ALIGN_CENTER, Padding = 6 };
                table.AddCell(cell);
            }

            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                // 🔥 ИСПРАВЛЕНО: добавлены алиасы t, c, a
                string query = @"SELECT t.date, c.name as category_name, t.description, t.type, t.amount, a.name as account_name 
                                 FROM TRANSACTIONS t
                                 LEFT JOIN CATEGORIES c ON t.category_id = c.id
                                 LEFT JOIN ACCOUNTS a ON t.account_id = a.id
                                 WHERE t.user_id = @uid";

                if (fromDate.HasValue) query += " AND t.date >= @from";
                if (toDate.HasValue) query += " AND t.date <= @to";
                query += " ORDER BY t.date DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", userId);
                    if (fromDate.HasValue) cmd.Parameters.AddWithValue("@from", fromDate.Value);
                    if (toDate.HasValue) cmd.Parameters.AddWithValue("@to", toDate.Value);

                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string date = Convert.ToDateTime(reader["date"]).ToString("dd.MM.yyyy");
                            string typeRu = reader["type"].ToString() == "Income" ? "Доход" : "Расход";

                            table.AddCell(new PdfPCell(new Phrase(date, normalFont)) { Padding = 4 });
                            table.AddCell(new PdfPCell(new Phrase(reader["category_name"] != DBNull.Value ? reader["category_name"].ToString() : "", normalFont)) { Padding = 4 });
                            table.AddCell(new PdfPCell(new Phrase(reader["description"] != DBNull.Value ? reader["description"].ToString() : "", normalFont)) { Padding = 4 });
                            table.AddCell(new PdfPCell(new Phrase(typeRu, normalFont)) { Padding = 4 });
                            table.AddCell(new PdfPCell(new Phrase($"{reader["amount"]:N2} ₽", normalFont)) { HorizontalAlignment = Element.ALIGN_RIGHT, Padding = 4 });
                            table.AddCell(new PdfPCell(new Phrase(reader["account_name"] != DBNull.Value ? reader["account_name"].ToString() : "", normalFont)) { Padding = 4 });
                        }
                    }
                }
            }
            document.Add(table);
            document.Close();
        }
    }
}