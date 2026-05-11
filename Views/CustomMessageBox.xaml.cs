using System.Windows;

namespace MoneyManager.Views
{
    public partial class CustomMessageBox : Window
    {
        private MessageBoxResult _result = MessageBoxResult.None;

        public CustomMessageBox(string message, string title, MessageBoxButton buttons)
        {
            InitializeComponent();
            Title = title;
            MessageText.Text = message;

            if (buttons == MessageBoxButton.OK)
            {
                BtnCancel.Visibility = Visibility.Collapsed;
            }
            else if (buttons == MessageBoxButton.YesNo)
            {
                BtnOk.Content = "Да";
                BtnCancel.Content = "Нет";
                BtnCancel.Visibility = Visibility.Visible;
            }
            else if (buttons == MessageBoxButton.OKCancel)
            {
                BtnOk.Content = "OK";
                BtnCancel.Content = "Отмена";
                BtnCancel.Visibility = Visibility.Visible;
            }
        }

        private void BtnOk_Click(object sender, RoutedEventArgs e)
        {
            _result = BtnOk.Content.ToString() == "Да" ? MessageBoxResult.Yes : MessageBoxResult.OK;
            DialogResult = true;
            Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            _result = BtnCancel.Content.ToString() == "Нет" ? MessageBoxResult.No : MessageBoxResult.Cancel;
            DialogResult = true;
            Close();
        }

        public static MessageBoxResult Show(string message, string title = "Сообщение", MessageBoxButton buttons = MessageBoxButton.OK)
        {
            var msgBox = new CustomMessageBox(message, title, buttons);
            if (Application.Current.MainWindow != null) msgBox.Owner = Application.Current.MainWindow;
            msgBox.ShowDialog();
            return msgBox._result;
        }
    }
}