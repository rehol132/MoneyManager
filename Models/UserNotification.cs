namespace MoneyManager.Models
{
    public class UserNotification
    {
        public int UserId { get; set; }
        public bool IsEnabled { get; set; }
        public string SmtpServer { get; set; }
        public int SmtpPort { get; set; }
        public string SmtpUser { get; set; }
        public string SmtpPass { get; set; }
        public string SmtpFrom { get; set; }
        public string RecipientEmail { get; set; }
        public bool IsSslEnabled { get; set; }
    }
}