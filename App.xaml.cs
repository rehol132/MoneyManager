using System.Windows;
using MoneyManager.Helpers;

namespace MoneyManager
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            ThemeManager.ApplyTheme("Light");
        }
    }
}