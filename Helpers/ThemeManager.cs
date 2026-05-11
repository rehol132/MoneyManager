using System;
using System.Windows;

namespace MoneyManager.Helpers
{
    public static class ThemeManager
    {
        private static string _currentTheme = "Light";

        public static void ApplyTheme(string themeName)
        {
            string themePath = themeName == "Dark" ? "Themes/DarkTheme.xaml" : "Themes/LightTheme.xaml";
            var resourceDict = new ResourceDictionary { Source = new Uri(themePath, UriKind.Relative) };
            Application.Current.Resources.MergedDictionaries.Clear();
            Application.Current.Resources.MergedDictionaries.Add(resourceDict);
            _currentTheme = themeName;
        }

        public static string GetCurrentTheme()
        {
            return _currentTheme;
        }
    }
}