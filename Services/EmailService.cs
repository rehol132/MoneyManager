using System;
using System.Configuration;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using System.Windows;

namespace MoneyManager.Services
{
    public class EmailService
    {
        private readonly string _smtpServer;
        private readonly int _smtpPort;
        private readonly string _smtpUser;
        private readonly string _smtpPass;
        private readonly string _fromEmail;
        private readonly string _fromName;
        private readonly bool _enableSsl;

        public EmailService()
        {
            _smtpServer = Properties.Settings.Default.SmtpServer ?? "smtp.gmail.com";
            _smtpPort = int.Parse(Properties.Settings.Default.SmtpPort ?? "587");
            _smtpUser = Properties.Settings.Default.SmtpFrom;
            _smtpPass = Properties.Settings.Default.SmtpPass;
            _fromEmail = Properties.Settings.Default.SmtpFrom;
            _fromName = "Money Manager";
            _enableSsl = Properties.Settings.Default.SmtpEnableSsl != "false";
        }

        /// <summary>
        /// Отправка письма
        /// </summary>
        public async Task<bool> SendEmailAsync(string toEmail, string subject, string body)
        {
            if (string.IsNullOrWhiteSpace(_smtpUser) || string.IsNullOrWhiteSpace(_smtpPass))
            {
                MessageBox.Show("SMTP не настроен! Проверьте App.config", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return false;
            }

            try
            {
                using (var client = new SmtpClient(_smtpServer, _smtpPort))
                {
                    client.EnableSsl = _enableSsl;
                    client.Credentials = new NetworkCredential(_smtpUser, _smtpPass);
                    client.DeliveryMethod = SmtpDeliveryMethod.Network;
                    client.UseDefaultCredentials = false;

                    var mail = new MailMessage
                    {
                        From = new MailAddress(_fromEmail, _fromName),
                        Subject = subject,
                        Body = body,
                        IsBodyHtml = true
                    };
                    mail.To.Add(toEmail);

                    await client.SendMailAsync(mail);
                    return true;
                }
            }
            catch (SmtpException smtpEx)
            {
                MessageBox.Show($"Ошибка SMTP: {smtpEx.Message}\n\nПроверьте настройки в App.config",
                    "Ошибка отправки", MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка: {ex.Message}", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Error);
                return false;
            }
        }

        /// <summary>
        /// Письмо о регистрации
        /// </summary>
        public async Task<bool> SendRegistrationEmailAsync(string toEmail, string username, string userFirstName)
        {
            string subject = "✅ Регистрация в Money Manager прошла успешно!";

            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); 
                   color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
        .content {{ background: #f8f9fa; padding: 30px; border-radius: 0 0 10px 10px; }}
        .info-box {{ background: white; padding: 20px; border-radius: 8px; margin: 20px 0; 
                     border-left: 4px solid #667eea; }}
        .button {{ display: inline-block; padding: 12px 30px; background: #667eea; 
                   color: white; text-decoration: none; border-radius: 5px; margin: 20px 0; }}
        .footer {{ text-align: center; color: #999; font-size: 12px; margin-top: 30px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>🎉 Добро пожаловать!</h1>
        </div>
        <div class='content'>
            <p>Здравствуйте, <b>{userFirstName}</b>!</p>
            
            <p>Ваша регистрация в <b>Money Manager</b> прошла успешно. Теперь вы можете управлять своими финансами удобно и просто.</p>
            
            <div class='info-box'>
                <h3>📋 Ваши данные для входа:</h3>
                <p><b>Логин:</b> {username}</p>
                <p><b>Email:</b> {toEmail}</p>
            </div>
            
            <p style='text-align: center;'>
                <a href='#' class='button'>Перейти в приложение</a>
            </p>
            
            <p><b>Что дальше?</b></p>
            <ul>
                <li>✅ Создайте свой первый счёт</li>
                <li>✅ Добавьте категории расходов</li>
                <li>✅ Начните отслеживать финансы</li>
            </ul>
            
            <div class='footer'>
                <p>Это письмо отправлено автоматически. Не отвечайте на него.</p>
                <p>© 2024 Money Manager. Все права защищены.</p>
            </div>
        </div>
    </div>
</body>
</html>";

            return await SendEmailAsync(toEmail, subject, body);
        }

        /// <summary>
        /// Письмо о входе в систему
        /// </summary>
        public async Task<bool> SendLoginEmailAsync(string toEmail, string username, string userFirstName)
        {
            string subject = "🔔 Вход в Money Manager";

            string body = $@"
<!DOCTYPE html>
<html>
<head>
    <style>
        body {{ font-family: Arial, sans-serif; line-height: 1.6; color: #333; }}
        .container {{ max-width: 600px; margin: 0 auto; padding: 20px; }}
        .header {{ background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); 
                   color: white; padding: 30px; text-align: center; border-radius: 10px 10px 0 0; }}
        .content {{ background: #f8f9fa; padding: 30px; border-radius: 0 0 10px 10px; }}
        .alert-box {{ background: #fff3cd; padding: 15px; border-radius: 8px; margin: 20px 0; 
                     border-left: 4px solid #ffc107; }}
        .info-box {{ background: white; padding: 20px; border-radius: 8px; margin: 20px 0; }}
        .footer {{ text-align: center; color: #999; font-size: 12px; margin-top: 30px; }}
    </style>
</head>
<body>
    <div class='container'>
        <div class='header'>
            <h1>🔔 Уведомление о входе</h1>
        </div>
        <div class='content'>
            <p>Здравствуйте, <b>{userFirstName}</b>!</p>
            
            <div class='alert-box'>
                <p><b>⚠️ В ваш аккаунт только что вошли!</b></p>
            </div>
            
            <div class='info-box'>
                <h3>📋 Детали входа:</h3>
                <p><b>Логин:</b> {username}</p>
                <p><b>Время:</b> {DateTime.Now:dd.MM.yyyy HH:mm}</p>
                <p><b>IP-адрес:</b> {GetLocalIP()}</p>
            </div>
            
            <p><b>Это были не вы?</b></p>
            <ul>
                <li>🔒 Срочно смените пароль</li>
                <li>📞 Свяжитесь с поддержкой</li>
                <li>🔍 Проверьте историю входов</li>
            </ul>
            
            <p style='text-align: center; margin-top: 30px;'>
                <a href='#' style='color: #667eea; text-decoration: none;'>🔐 Изменить пароль</a>
            </p>
            
            <div class='footer'>
                <p>Если это были вы, просто проигнорируйте это письмо.</p>
                <p>© 2024 Money Manager. Все права защищены.</p>
            </div>
        </div>
    </div>
</body>
</html>";

            return await SendEmailAsync(toEmail, subject, body);
        }

        private string GetLocalIP()
        {
            try
            {
                using (var client = new System.Net.WebClient())
                {
                    return client.DownloadString("https://api.ipify.org");
                }
            }
            catch
            {
                return "Локальная сеть";
            }
        }
    }
}