using System.Configuration;

namespace MoneyManager.Helpers
{
    public static class DatabaseHelper
    {
        public static string GetConnectionString()
        {
            return ConfigurationManager.ConnectionStrings["MoneyManagerDB"].ConnectionString;
        }
    }
}