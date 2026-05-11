using LiveCharts;
using LiveCharts.Wpf;
using MoneyManager.Helpers;
using MoneyManager.Models;
using MoneyManager.Services;
using MoneyManager.Views;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace MoneyManager.Views
{
    public partial class MainWindow : Window
    {
        private readonly int _userId;
        private string _userName = "";
        private string _avatarPath = "";
        private DateTime? _filterFromDate;
        private DateTime? _filterToDate;

        private readonly TransactionService _transactionService;
        private readonly AccountService _accountService;
        private readonly UserService _userService;
        private readonly ReportService _reportService;
        private readonly string _connectionString;
        private DataGrid _dgTransactions;

        public MainWindow(int userId)
        {
            InitializeComponent();
            _userId = userId;
            _connectionString = DatabaseHelper.GetConnectionString();


            _transactionService = new TransactionService(_connectionString);
            _accountService = new AccountService(_connectionString);
            _userService = new UserService(_connectionString);
            _reportService = new ReportService(_connectionString);

            var userTheme = _userService.GetUserById(_userId);
            string theme = userTheme != null ? userTheme.ThemePref : "Light";
            ThemeManager.ApplyTheme(theme);
            this.Background = (Brush)FindResource("WindowBackgroundBrush");

            this.Closing += MainWindow_Closing;

            LoadUserInfo();
            ShowDashboard();
            SetActiveButton(BtnDashboard);
        }

        private void MainWindow_Closing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            var result = CustomMessageBox.Show("Вы уверены, что хотите закрыть приложение?", "Выход", MessageBoxButton.YesNo);
            if (result != MessageBoxResult.Yes)
            {
                e.Cancel = true;
            }
        }

        private void LoadUserInfo()
        {
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "SELECT first_name, last_name, avatar_path FROM USERS WHERE id = @id";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@id", _userId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                string firstName = reader["first_name"] != DBNull.Value ? reader["first_name"].ToString() : "";
                                string lastName = reader["last_name"] != DBNull.Value ? reader["last_name"].ToString() : "";
                                _avatarPath = reader["avatar_path"] != DBNull.Value ? reader["avatar_path"].ToString() : "";
                                _userName = (firstName + " " + lastName).Trim();
                            }
                        }
                    }
                }
            }
            catch { }
        }

        private void SetActiveButton(Button activeButton)
        {
            Button[] allButtons = { BtnDashboard, BtnTransactions, BtnCategories, BtnAccounts, BtnProfile };
            foreach (Button btn in allButtons)
            {
                if (btn == activeButton)
                {
                    btn.Style = (Style)FindResource("PrimaryButton");
                    btn.Foreground = Brushes.White;
                    btn.Opacity = 1.0;
                }
                else
                {
                    btn.Style = null;
                    btn.Background = Brushes.Transparent;
                    btn.BorderThickness = new Thickness(0);
                    btn.Padding = new Thickness(15, 10, 15, 10);
                    btn.Foreground = (Brush)FindResource("TextBrush");
                    btn.FontWeight = FontWeights.SemiBold;
                    btn.Opacity = 0.7;
                }
            }
        }

        private void BtnDashboard_Click(object sender, RoutedEventArgs e) { SetActiveButton((Button)sender); ShowDashboard(); }
        private void BtnTransactions_Click(object sender, RoutedEventArgs e) { SetActiveButton((Button)sender); ShowTransactions(); }
        private void BtnCategories_Click(object sender, RoutedEventArgs e) { SetActiveButton((Button)sender); ShowCategories(); }
        private void BtnAccounts_Click(object sender, RoutedEventArgs e) { SetActiveButton((Button)sender); ShowAccounts(); }
        private void BtnProfile_Click(object sender, RoutedEventArgs e) { SetActiveButton((Button)sender); ShowProfile(); }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            if (CustomMessageBox.Show("Вы уверены, что хотите выйти?", "Выход", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                new LoginWindow().Show();
                Close();
            }
        }

        private void ShowDashboard()
        {
            StackPanel panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "🏠 Домашняя", FontSize = 28, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("TextBrush"), Margin = new Thickness(0, 0, 0, 25) });

            decimal income = _transactionService.GetTotalAmount(_userId, "Income", _filterFromDate, _filterToDate);
            decimal expense = _transactionService.GetTotalAmount(_userId, "Expense", _filterFromDate, _filterToDate);
            decimal balance = income - expense;

            WrapPanel cardsPanel = new WrapPanel();
            cardsPanel.Children.Add(CreateCard("💵 Доходы", income.ToString("N2") + " ₽", (Brush)FindResource("SuccessBrush")));
            cardsPanel.Children.Add(CreateCard("💸 Расходы", expense.ToString("N2") + " ₽", (Brush)FindResource("ErrorBrush")));
            cardsPanel.Children.Add(CreateCard("💰 Баланс", balance.ToString("N2") + " ₽", (Brush)FindResource("AccentBrush")));
            panel.Children.Add(cardsPanel);

            panel.Children.Add(CreateLiveChart());

            WrapPanel exportPanel = new WrapPanel { Margin = new Thickness(0, 20, 0, 0) };
            Button btnExportExcel = new Button { Content = "📊 Экспорт в Excel", Style = (Style)FindResource("SecondaryButton"), Margin = new Thickness(0, 0, 10, 0), Padding = new Thickness(15, 8, 15, 8), Cursor = System.Windows.Input.Cursors.Hand };
            btnExportExcel.Click += (s, ev) => ExportToExcel();
            exportPanel.Children.Add(btnExportExcel);

            Button btnExportPdf = new Button { Content = "📕 Экспорт в PDF", Style = (Style)FindResource("SecondaryButton"), Padding = new Thickness(15, 8, 15, 8), Cursor = System.Windows.Input.Cursors.Hand };
            btnExportPdf.Click += (s, ev) => ExportToPdf();
            exportPanel.Children.Add(btnExportPdf);

            panel.Children.Add(exportPanel);

            MainContent.Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        }

        private Border CreateCard(string title, string value, Brush color)
        {
            Border border = new Border
            {
                Background = (Brush)FindResource("CardBackgroundBrush"),
                CornerRadius = new CornerRadius(15),
                Padding = new Thickness(20),
                Margin = new Thickness(10),
                Width = 250,
                Height = 120,
                Effect = (Effect)FindResource("CardShadow")
            };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 14, Foreground = (Brush)FindResource("TextMutedBrush") });
            sp.Children.Add(new TextBlock { Text = value, FontSize = 28, FontWeight = FontWeights.Bold, Foreground = color, Margin = new Thickness(0, 10, 0, 0) });
            border.Child = sp;
            return border;
        }

        private UIElement CreateLiveChart()
        {
            Border chartBorder = new Border
            {
                Background = (Brush)FindResource("CardBackgroundBrush"),
                CornerRadius = new CornerRadius(15),
                Padding = new Thickness(20),
                Margin = new Thickness(0, 20, 0, 0),
                Effect = (Effect)FindResource("CardShadow")
            };
            StackPanel chartPanel = new StackPanel();
            chartPanel.Children.Add(new TextBlock { Text = "📈 Расходы по категориям", FontSize = 18, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("TextBrush"), Margin = new Thickness(0, 0, 0, 15) });

            var categoryData = GetCategoryExpenses(_filterFromDate, _filterToDate);
            if (categoryData.Count == 0)
            {
                chartPanel.Children.Add(new TextBlock { Text = "Нет данных о расходах", Foreground = (Brush)FindResource("TextMutedBrush"), Margin = new Thickness(0, 20, 0, 0) });
            }
            else
            {
                SeriesCollection seriesCollection = new SeriesCollection();
                var colors = new List<Color>
                {
                    Color.FromRgb(102, 126, 234),
                    Color.FromRgb(240, 147, 251),
                    Color.FromRgb(74, 222, 128),
                    Color.FromRgb(251, 191, 36),
                    Color.FromRgb(248, 113, 113),
                    Color.FromRgb(167, 139, 250)
                };
                int i = 0;
                foreach (var kvp in categoryData)
                {
                    seriesCollection.Add(new PieSeries { Title = kvp.Key, Values = new ChartValues<decimal> { kvp.Value }, DataLabels = true, Fill = new SolidColorBrush(colors[i % colors.Count]) });
                    i++;
                }
                chartPanel.Children.Add(new PieChart { Series = seriesCollection, Height = 350, LegendLocation = LegendLocation.Right });
            }
            chartBorder.Child = chartPanel;
            return chartBorder;
        }

        private Dictionary<string, decimal> GetCategoryExpenses(DateTime? from, DateTime? to)
        {
            var res = new Dictionary<string, decimal>();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string q = "SELECT c.name, ISNULL(SUM(t.amount), 0) FROM TRANSACTIONS t JOIN CATEGORIES c ON t.category_id = c.id WHERE t.user_id = @uid AND t.type = 'Expense'";
                    if (from.HasValue) q += " AND t.date >= @from";
                    if (to.HasValue) q += " AND t.date <= @to";
                    q += " GROUP BY c.name";
                    using (SqlCommand cmd = new SqlCommand(q, conn))
                    {
                        cmd.Parameters.AddWithValue("@uid", _userId);
                        if (from.HasValue) cmd.Parameters.AddWithValue("@from", from.Value);
                        if (to.HasValue) cmd.Parameters.AddWithValue("@to", to.Value);
                        using (var r = cmd.ExecuteReader())
                        {
                            while (r.Read())
                            {
                                res[r.GetString(0)] = r.GetDecimal(1);
                            }
                        }
                    }
                }
            }
            catch { }
            return res;
        }

        private void ShowTransactions()
        {
            Grid grid = new Grid();
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            grid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

            grid.Children.Add(new TextBlock { Text = "💳 Транзакции", FontSize = 24, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("TextBrush"), Margin = new Thickness(0, 0, 0, 15) });

            Button btnAdd = new Button { Content = "➕ Добавить транзакцию", Style = (Style)FindResource("PrimaryButton"), Margin = new Thickness(0, 0, 0, 15), Padding = new Thickness(15, 8, 15, 8) };
            btnAdd.Click += (s, ev) => ShowAddTransactionDialog();
            Grid.SetRow(btnAdd, 1);
            grid.Children.Add(btnAdd);

            Border filterBorder = new Border
            {
                Background = (Brush)FindResource("CardBackgroundBrush"),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(15, 15, 15, 15),
                Margin = new Thickness(0, 0, 0, 15),
                BorderThickness = new Thickness(1),
                BorderBrush = (Brush)FindResource("BorderBrush")
            };

            StackPanel filterPanel = new StackPanel();
            filterPanel.Children.Add(new TextBlock { Text = "📅 Фильтр по дате:", FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("TextBrush"), Margin = new Thickness(0, 0, 0, 10) });

            WrapPanel dateFilterRow = new WrapPanel();
            dateFilterRow.Children.Add(new TextBlock { Text = "С:", VerticalAlignment = VerticalAlignment.Center, Foreground = (Brush)FindResource("TextBrush"), Margin = new Thickness(0, 0, 5, 0) });
            DatePicker dpFromDate = new DatePicker { SelectedDate = _filterFromDate, Width = 130, Margin = new Thickness(0, 0, 15, 0), Padding = new Thickness(8, 6, 8, 6), Background = (Brush)FindResource("InputBackgroundBrush"), BorderBrush = (Brush)FindResource("InputBorderBrush"), Foreground = (Brush)FindResource("TextBrush"), BorderThickness = new Thickness(1) };
            dateFilterRow.Children.Add(dpFromDate);

            dateFilterRow.Children.Add(new TextBlock { Text = "По:", VerticalAlignment = VerticalAlignment.Center, Foreground = (Brush)FindResource("TextBrush"), Margin = new Thickness(0, 0, 5, 0) });
            DatePicker dpToDate = new DatePicker { SelectedDate = _filterToDate, Width = 130, Margin = new Thickness(0, 0, 15, 0), Padding = new Thickness(8, 6, 8, 6), Background = (Brush)FindResource("InputBackgroundBrush"), BorderBrush = (Brush)FindResource("InputBorderBrush"), Foreground = (Brush)FindResource("TextBrush"), BorderThickness = new Thickness(1) };
            dateFilterRow.Children.Add(dpToDate);

            Button btnApply = new Button { Content = "✔️ Применить", Style = (Style)FindResource("PrimaryButton"), Padding = new Thickness(15, 8, 15, 8) };
            btnApply.Click += (s, ev) => { _filterFromDate = dpFromDate.SelectedDate; _filterToDate = dpToDate.SelectedDate; LoadTransactionsGrid(_dgTransactions); };
            dateFilterRow.Children.Add(btnApply);

            Button btnReset = new Button { Content = "🔄 Сбросить", Style = (Style)FindResource("SecondaryButton"), Padding = new Thickness(15, 8, 15, 8), Margin = new Thickness(10, 0, 0, 0) };
            btnReset.Click += (s, ev) => { dpFromDate.SelectedDate = null; dpToDate.SelectedDate = null; _filterFromDate = null; _filterToDate = null; LoadTransactionsGrid(_dgTransactions); };
            dateFilterRow.Children.Add(btnReset);

            filterPanel.Children.Add(dateFilterRow);
            filterBorder.Child = filterPanel;
            Grid.SetRow(filterBorder, 2);
            grid.Children.Add(filterBorder);

            _dgTransactions = new DataGrid
            {
                AutoGenerateColumns = false,
                IsReadOnly = true,
                Background = Brushes.Transparent,
                BorderThickness = new Thickness(0),
                RowBackground = Brushes.Transparent,
                AlternatingRowBackground = (Brush)FindResource("CardBackgroundBrush"),
                CanUserAddRows = false,
                GridLinesVisibility = DataGridGridLinesVisibility.Horizontal,
                HorizontalGridLinesBrush = (Brush)FindResource("BorderBrush"),
                Foreground = (Brush)FindResource("TextBrush"),
                FontSize = 13
            };

            Style headerStyle = new Style(typeof(DataGridColumnHeader));
            headerStyle.Setters.Add(new Setter(Control.ForegroundProperty, (Brush)FindResource("TextBrush")));
            headerStyle.Setters.Add(new Setter(Control.BackgroundProperty, Brushes.Transparent));
            _dgTransactions.ColumnHeaderStyle = headerStyle;

            _dgTransactions.Columns.Add(new DataGridTextColumn { Header = "Дата", Binding = new Binding("date"), Width = 100 });
            _dgTransactions.Columns.Add(new DataGridTextColumn { Header = "Сумма", Binding = new Binding("amount"), Width = 100 });
            _dgTransactions.Columns.Add(new DataGridTextColumn { Header = "Категория", Binding = new Binding("category"), Width = 150 });
            _dgTransactions.Columns.Add(new DataGridTextColumn { Header = "Тип", Binding = new Binding("type_ru"), Width = 80 });
            _dgTransactions.Columns.Add(new DataGridTextColumn { Header = "Описание", Binding = new Binding("description"), Width = 180 });

            // 🔥 Колонка редактирования
            var editColumn = new DataGridTemplateColumn { Header = "⚙️", Width = 60, IsReadOnly = true };
            var btnFactory = new FrameworkElementFactory(typeof(Button));
            btnFactory.SetValue(Button.ContentProperty, "✏️");
            btnFactory.SetValue(Button.StyleProperty, FindResource("SecondaryButton"));
            btnFactory.SetValue(Button.PaddingProperty, new Thickness(4));
            btnFactory.SetValue(Button.MarginProperty, new Thickness(2));
            btnFactory.AddHandler(Button.ClickEvent, new RoutedEventHandler((s, e) =>
            {
                var btn = (Button)s;
                var rowView = (DataRowView)btn.DataContext;
                int id = Convert.ToInt32(rowView["id"]);
                ShowEditTransactionDialog(id);
            }));
            editColumn.CellTemplate = new DataTemplate { VisualTree = btnFactory };
            _dgTransactions.Columns.Add(editColumn);

            LoadTransactionsGrid(_dgTransactions);
            Grid.SetRow(_dgTransactions, 3);
            grid.Children.Add(_dgTransactions);
            MainContent.Content = grid;
        }
        private void ShowEditTransactionDialog(int transactionId)
        {
            var trans = _transactionService.GetTransactionById(transactionId);
            if (trans == null) return;

            Window dialog = new Window
            {
                Title = "Редактировать транзакцию",
                Width = 450,
                Height = 560,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                Background = (Brush)FindResource("WindowBackgroundBrush"),
                BorderBrush = (Brush)FindResource("BorderBrush"),
                BorderThickness = new Thickness(1)
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(20) };
            TextBlock CreateLabel(string text) => new TextBlock { Text = text, FontWeight = FontWeights.SemiBold, Foreground = (Brush)FindResource("TextBrush"), Margin = new Thickness(0, 0, 0, 6), FontSize = 14 };
            TextBox CreateInput(string text) => new TextBox { Text = text, Margin = new Thickness(0, 0, 0, 18), Padding = new Thickness(10, 8, 10, 8), Background = (Brush)FindResource("InputBackgroundBrush"), BorderBrush = (Brush)FindResource("InputBorderBrush"), Foreground = (Brush)FindResource("TextBrush"), BorderThickness = new Thickness(1), FontSize = 14 };
            ComboBox CreateCombo() => new ComboBox { Margin = new Thickness(0, 0, 0, 18), Padding = new Thickness(10, 8, 10, 8), Background = (Brush)FindResource("InputBackgroundBrush"), BorderBrush = (Brush)FindResource("InputBorderBrush"), Foreground = (Brush)FindResource("TextBrush"), BorderThickness = new Thickness(1), FontSize = 14 };

            panel.Children.Add(CreateLabel("Категория:"));
            ComboBox cbCategory = CreateCombo();
            LoadCategories(cbCategory, trans["type"].ToString());
            foreach (ComboBoxItem item in cbCategory.Items)
            {
                if (item.Content.ToString() == trans["category_name"].ToString()) { cbCategory.SelectedItem = item; break; }
            }
            panel.Children.Add(cbCategory);

            panel.Children.Add(CreateLabel("Сумма (₽):"));
            TextBox txtAmount = CreateInput(trans["amount"].ToString());
            panel.Children.Add(txtAmount);

            panel.Children.Add(CreateLabel("Дата:"));
            DatePicker dpDate = new DatePicker { SelectedDate = Convert.ToDateTime(trans["date"]), Margin = new Thickness(0, 0, 0, 18), Padding = new Thickness(10, 8, 10, 8), Background = (Brush)FindResource("InputBackgroundBrush"), BorderBrush = (Brush)FindResource("InputBorderBrush"), Foreground = (Brush)FindResource("TextBrush"), BorderThickness = new Thickness(1), FontSize = 14 };
            panel.Children.Add(dpDate);

            panel.Children.Add(CreateLabel("Описание:"));
            TextBox txtDesc = new TextBox { Text = trans["description"] != DBNull.Value ? trans["description"].ToString() : "", Height = 80, TextWrapping = TextWrapping.Wrap, AcceptsReturn = true, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 0, 0, 18), Padding = new Thickness(10, 8, 10, 8), Background = (Brush)FindResource("InputBackgroundBrush"), BorderBrush = (Brush)FindResource("InputBorderBrush"), Foreground = (Brush)FindResource("TextBrush"), BorderThickness = new Thickness(1), FontSize = 14 };
            panel.Children.Add(txtDesc);

            WrapPanel btnPanel = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
            Button btnSave = new Button { Content = "💾 Сохранить", Style = (Style)FindResource("PrimaryButton"), Margin = new Thickness(0, 0, 10, 0), Padding = new Thickness(18, 10, 18, 10) };
            btnSave.Click += (s, ev) =>
            {
                if (cbCategory.SelectedItem == null || string.IsNullOrWhiteSpace(txtAmount.Text)) { CustomMessageBox.Show("Заполните все поля", "Ошибка"); return; }
                if (!decimal.TryParse(txtAmount.Text, out decimal amount) || amount <= 0) { CustomMessageBox.Show("Введите корректную сумму", "Ошибка"); return; }

                int catId = Convert.ToInt32(((ComboBoxItem)cbCategory.SelectedItem).Tag);
                _transactionService.UpdateTransaction(transactionId, catId, amount, dpDate.SelectedDate.Value, txtDesc.Text);
                CustomMessageBox.Show("Транзакция обновлена!", "Успех");
                dialog.Close();
                LoadTransactionsGrid(_dgTransactions);
            };
            btnPanel.Children.Add(btnSave);

            Button btnCancel = new Button { Content = "❌ Отмена", Style = (Style)FindResource("SecondaryButton"), Padding = new Thickness(18, 10, 18, 10) };
            btnCancel.Click += (s, ev) => dialog.Close();
            btnPanel.Children.Add(btnCancel);

            panel.Children.Add(btnPanel);
            dialog.Content = panel;
            dialog.ShowDialog();
        }
        private void LoadTransactionsGrid(DataGrid dg)
        {
            using (SqlConnection conn = new SqlConnection(_connectionString))
            {
                conn.Open();
                string query = "SELECT t.id, t.date, c.name as category, t.description, t.type, t.amount FROM TRANSACTIONS t LEFT JOIN CATEGORIES c ON t.category_id = c.id WHERE t.user_id = @uid";

                if (_filterFromDate.HasValue) query += " AND CAST(t.date AS DATE) >= CAST(@fromDate AS DATE)";
                if (_filterToDate.HasValue) query += " AND CAST(t.date AS DATE) <= CAST(@toDate AS DATE)";

                query += " ORDER BY t.date DESC";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@uid", _userId);
                    if (_filterFromDate.HasValue) cmd.Parameters.AddWithValue("@fromDate", _filterFromDate.Value);
                    if (_filterToDate.HasValue) cmd.Parameters.AddWithValue("@toDate", _filterToDate.Value);

                    DataTable dt = new DataTable();
                    dt.Load(cmd.ExecuteReader());

                    dt.Columns.Add("type_ru", typeof(string));
                    foreach (DataRow row in dt.Rows)
                    {
                        string type = row["type"].ToString();
                        if (type == "Income")
                            row["type_ru"] = "Доход";
                        else if (type == "Expense")
                            row["type_ru"] = "Расход";
                        else if (type == "Transfer")
                            row["type_ru"] = "Перевод";
                        else
                            row["type_ru"] = type;
                    }

                    dg.ItemsSource = dt.DefaultView;
                }
            }
        }

        private void ShowAddTransactionDialog()
        {
            Window dialog = new Window
            {
                Title = "Добавить транзакцию",
                Width = 450,
                Height = 580,
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                Background = (Brush)FindResource("WindowBackgroundBrush"),
                BorderBrush = (Brush)FindResource("BorderBrush"),
                BorderThickness = new Thickness(1)
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(20, 20, 20, 20) };

            TextBlock CreateLabel(string text) => new TextBlock
            {
                Text = text,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("TextBrush"),
                Margin = new Thickness(0, 0, 0, 5)
            };

            TextBox CreateInput() => new TextBox
            {
                Margin = new Thickness(0, 0, 0, 15),
                Padding = new Thickness(10, 8, 10, 8),
                Background = (Brush)FindResource("InputBackgroundBrush"),
                BorderBrush = (Brush)FindResource("InputBorderBrush"),
                Foreground = (Brush)FindResource("TextBrush"),
                BorderThickness = new Thickness(1)
            };

            ComboBox CreateCombo() => new ComboBox
            {
                Margin = new Thickness(0, 0, 0, 15),
                Padding = new Thickness(10, 8, 10, 8),
                Background = (Brush)FindResource("InputBackgroundBrush"),
                BorderBrush = (Brush)FindResource("InputBorderBrush"),
                Foreground = (Brush)FindResource("TextBrush"),
                BorderThickness = new Thickness(1)
            };

            panel.Children.Add(CreateLabel("Тип операции:"));
            ComboBox cbType = CreateCombo();
            cbType.Items.Add(new ComboBoxItem { Content = "Доход", Tag = "Income" });
            cbType.Items.Add(new ComboBoxItem { Content = "Расход", Tag = "Expense" });
            cbType.SelectedIndex = 1;
            panel.Children.Add(cbType);

            panel.Children.Add(CreateLabel("Категория:"));
            ComboBox cbCategory = CreateCombo();
            LoadCategories(cbCategory, "Expense");
            cbType.SelectionChanged += (s, ev) =>
            {
                if (cbType.SelectedItem is ComboBoxItem item)
                    LoadCategories(cbCategory, item.Tag.ToString());
            };
            panel.Children.Add(cbCategory);

            panel.Children.Add(CreateLabel("Сумма (₽):"));
            TextBox txtAmount = CreateInput();
            panel.Children.Add(txtAmount);

            panel.Children.Add(CreateLabel("Дата:"));
            DatePicker dpDate = new DatePicker
            {
                SelectedDate = DateTime.Today,
                Margin = new Thickness(0, 0, 0, 15),
                Padding = new Thickness(10, 8, 10, 8),
                Background = (Brush)FindResource("InputBackgroundBrush"),
                BorderBrush = (Brush)FindResource("InputBorderBrush"),
                Foreground = (Brush)FindResource("TextBrush"),
                BorderThickness = new Thickness(1)
            };
            panel.Children.Add(dpDate);

            panel.Children.Add(CreateLabel("Описание:"));
            TextBox txtDesc = new TextBox
            {
                Height = 80,
                TextWrapping = TextWrapping.Wrap,
                AcceptsReturn = true,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Margin = new Thickness(0, 0, 0, 15),
                Padding = new Thickness(10, 8, 10, 8),
                Background = (Brush)FindResource("InputBackgroundBrush"),
                BorderBrush = (Brush)FindResource("InputBorderBrush"),
                Foreground = (Brush)FindResource("TextBrush"),
                BorderThickness = new Thickness(1)
            };
            panel.Children.Add(txtDesc);

            WrapPanel buttonPanel = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right };
            Button btnSave = new Button { Content = "💾 Сохранить", Style = (Style)FindResource("PrimaryButton"), Margin = new Thickness(0, 0, 10, 0), Padding = new Thickness(20, 8, 20, 8) };
            btnSave.Click += (s, ev) => SaveTransaction(cbType, cbCategory, txtAmount, dpDate, txtDesc, dialog);
            buttonPanel.Children.Add(btnSave);

            Button btnCancel = new Button { Content = "❌ Отмена", Style = (Style)FindResource("SecondaryButton"), Padding = new Thickness(20, 8, 20, 8) };
            btnCancel.Click += (s, ev) => dialog.Close();
            buttonPanel.Children.Add(btnCancel);

            panel.Children.Add(buttonPanel);
            dialog.Content = panel;
            dialog.ShowDialog();
        }

        private void LoadCategories(ComboBox cb, string type)
        {
            cb.Items.Clear();
            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "SELECT id, name FROM CATEGORIES WHERE type = @type AND (is_system = 1 OR user_id = @uid)";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@type", type);
                        cmd.Parameters.AddWithValue("@uid", _userId);
                        using (SqlDataReader reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                cb.Items.Add(new ComboBoxItem { Content = reader["name"].ToString(), Tag = reader["id"] });
                            }
                        }
                    }
                }
                if (cb.Items.Count > 0) cb.SelectedIndex = 0;
            }
            catch { }
        }

        private void SaveTransaction(ComboBox cbType, ComboBox cbCategory, TextBox txtAmount, DatePicker dpDate, TextBox txtDesc, Window dialog)
        {
            try
            {
                if (cbCategory.SelectedItem == null || string.IsNullOrWhiteSpace(txtAmount.Text)) { CustomMessageBox.Show("Заполните все поля", "Ошибка", MessageBoxButton.OK); return; }

                if (!decimal.TryParse(txtAmount.Text, out decimal amount) || amount < 0) { CustomMessageBox.Show("Введите корректную сумму", "Ошибка", MessageBoxButton.OK); return; }

                if (dpDate.SelectedDate == null) { CustomMessageBox.Show("Выберите дату", "Ошибка", MessageBoxButton.OK); return; }

                ComboBoxItem typeItem = (ComboBoxItem)cbType.SelectedItem;
                string type = typeItem != null ? typeItem.Tag.ToString() : "Expense";
                ComboBoxItem categoryItem = (ComboBoxItem)cbCategory.SelectedItem;
                int categoryId = categoryItem != null ? Convert.ToInt32(categoryItem.Tag) : 0;
                int accountId = _accountService.GetFirstAccountId(_userId);

                if (accountId == 0) { CustomMessageBox.Show("Сначала создайте счет", "Ошибка", MessageBoxButton.OK); return; }

                _transactionService.AddTransaction(_userId, accountId, categoryId, type, amount, dpDate.SelectedDate.Value, txtDesc.Text, "RUB");
                CustomMessageBox.Show("Транзакция добавлена!", "Успех", MessageBoxButton.OK);
                dialog.Close();
                if (MainContent.Content is Grid grid)
                {
                    DataGrid dataGrid = grid.Children.OfType<DataGrid>().FirstOrDefault();
                    if (dataGrid != null) LoadTransactionsGrid(dataGrid);
                }
            }
            catch (Exception ex) { CustomMessageBox.Show("Ошибка: " + ex.Message, "Ошибка", MessageBoxButton.OK); }
        }

        private void ShowCategories()
        {
            StackPanel panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "📁 Категории", FontSize = 24, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("TextBrush"), Margin = new Thickness(0, 0, 0, 20) });

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "SELECT c.id, c.name, c.type, ISNULL(SUM(t.amount), 0) as total_amount, COUNT(t.id) as transaction_count FROM CATEGORIES c LEFT JOIN TRANSACTIONS t ON c.id = t.category_id AND t.user_id = @uid WHERE c.is_system = 1 GROUP BY c.id, c.name, c.type ORDER BY c.type, c.name";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@uid", _userId);
                        DataTable dt = new DataTable();
                        dt.Load(cmd.ExecuteReader());

                        WrapPanel wrap = new WrapPanel();
                        foreach (DataRow row in dt.Rows)
                        {
                            string categoryName = row["name"].ToString();
                            string categoryType = row["type"].ToString();
                            int transCount = Convert.ToInt32(row["transaction_count"]);
                            decimal totalAmount = Convert.ToDecimal(row["total_amount"]);

                            Border card = new Border
                            {
                                Background = (Brush)FindResource("CardBackgroundBrush"),
                                CornerRadius = new CornerRadius(10),
                                Padding = new Thickness(15),
                                Margin = new Thickness(5),
                                Width = 200,
                                Height = 100,
                                BorderThickness = new Thickness(1),
                                BorderBrush = (Brush)FindResource("BorderBrush"),
                                Cursor = System.Windows.Input.Cursors.Hand
                            };

                            card.MouseEnter += (s, e) => card.BorderBrush = (Brush)FindResource("AccentBrush");
                            card.MouseLeave += (s, e) => card.BorderBrush = (Brush)FindResource("BorderBrush");
                            card.MouseLeftButtonDown += (s, e) => ShowCategoryTransactions(categoryName, categoryType);

                            StackPanel sp = new StackPanel();
                            sp.Children.Add(new TextBlock { Text = categoryName, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = (Brush)FindResource("TextBrush"), TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 5) });
                            sp.Children.Add(new TextBlock { Text = $"{transCount} транз.\n{totalAmount:N0} ₽", FontSize = 11, Foreground = (Brush)FindResource("TextMutedBrush"), TextAlignment = TextAlignment.Center });
                            card.Child = sp;
                            wrap.Children.Add(card);
                        }
                        panel.Children.Add(wrap);
                    }
                }
            }
            catch (Exception ex) { panel.Children.Add(new TextBlock { Text = "Ошибка: " + ex.Message, Foreground = (Brush)FindResource("ErrorBrush") }); }

            MainContent.Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        }

        private void ShowCategoryTransactions(string categoryName, string categoryType)
        {
            Window dialog = new Window { Title = $"Транзакции: {categoryName}", Width = 700, Height = 500, WindowStartupLocation = WindowStartupLocation.CenterOwner, Owner = this, ResizeMode = ResizeMode.NoResize, Background = (Brush)FindResource("WindowBackgroundBrush") };
            StackPanel panel = new StackPanel { Margin = new Thickness(20) };

            panel.Children.Add(new TextBlock { Text = $"📊 {categoryName} ({(categoryType == "Income" ? "Доход" : "Расход")})", FontSize = 20, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("TextBrush"), Margin = new Thickness(0, 0, 0, 20) });

            DataGrid dg = new DataGrid { AutoGenerateColumns = false, IsReadOnly = true, Background = (Brush)FindResource("CardBackgroundBrush"), BorderThickness = new Thickness(1), BorderBrush = (Brush)FindResource("BorderBrush"), RowBackground = (Brush)FindResource("CardBackgroundBrush"), AlternatingRowBackground = (Brush)FindResource("WindowBackgroundBrush"), CanUserAddRows = false, GridLinesVisibility = DataGridGridLinesVisibility.Horizontal, HorizontalGridLinesBrush = (Brush)FindResource("BorderBrush"), Foreground = (Brush)FindResource("TextBrush"), FontSize = 13, Height = 350 };

            dg.Columns.Add(new DataGridTextColumn { Header = "Дата", Binding = new Binding("date"), Width = 150 });
            dg.Columns.Add(new DataGridTextColumn { Header = "Сумма", Binding = new Binding("amount"), Width = 100 });
            dg.Columns.Add(new DataGridTextColumn { Header = "Описание", Binding = new Binding("description"), Width = 300 });

            try
            {
                using (SqlConnection conn = new SqlConnection(_connectionString))
                {
                    conn.Open();
                    string query = "SELECT t.date, t.amount, t.description FROM TRANSACTIONS t JOIN CATEGORIES c ON t.category_id = c.id WHERE t.user_id = @uid AND c.name = @cname ORDER BY t.date DESC";
                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        cmd.Parameters.AddWithValue("@uid", _userId);
                        cmd.Parameters.AddWithValue("@cname", categoryName);
                        DataTable dt = new DataTable();
                        dt.Load(cmd.ExecuteReader());
                        dg.ItemsSource = dt.DefaultView;
                    }
                }
            }
            catch (Exception ex) { panel.Children.Add(new TextBlock { Text = "Ошибка: " + ex.Message, Foreground = (Brush)FindResource("ErrorBrush") }); }

            panel.Children.Add(dg);
            Button btnClose = new Button { Content = "❌ Закрыть", Style = (Style)FindResource("SecondaryButton"), Padding = new Thickness(20, 8, 20, 8), HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 20, 0, 0) };
            btnClose.Click += (s, e) => dialog.Close();
            panel.Children.Add(btnClose);

            dialog.Content = panel;
            dialog.ShowDialog();
        }

        private void ShowAccounts()
        {
            StackPanel panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "🏦 Ваши счета", FontSize = 24, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("TextBrush"), Margin = new Thickness(0, 0, 0, 20) });

            Button btnCreate = new Button { Content = "➕ Создать счет", Style = (Style)FindResource("PrimaryButton"), Margin = new Thickness(0, 0, 0, 20), Padding = new Thickness(15, 8, 15, 8) };
            btnCreate.Click += (s, e) => ShowCreateAccountDialog();
            panel.Children.Add(btnCreate);

            var accountsTable = _accountService.GetAccounts(_userId);
            if (accountsTable.Rows.Count == 0)
            {
                panel.Children.Add(new TextBlock { Text = "У вас пока нет счетов. Нажмите кнопку выше, чтобы создать первый!", FontSize = 16, Foreground = (Brush)FindResource("TextMutedBrush"), Margin = new Thickness(0, 20, 0, 0) });
            }
            else
            {
                foreach (DataRow row in accountsTable.Rows)
                {
                    Border card = new Border { Background = (Brush)FindResource("CardBackgroundBrush"), CornerRadius = new CornerRadius(15), Padding = new Thickness(20), Margin = new Thickness(0, 0, 0, 15), BorderThickness = new Thickness(1), BorderBrush = (Brush)FindResource("BorderBrush") };
                    StackPanel sp = new StackPanel();

                    sp.Children.Add(new TextBlock { Text = row["name"].ToString(), FontSize = 18, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("TextBrush") });

                    string typeVal = row["type"].ToString();
                    string typeRu = "";
                    switch (typeVal)
                    {
                        case "Cash": typeRu = "Наличные"; break;
                        case "Bank": typeRu = "Банк"; break;
                        case "Card": typeRu = "Карта"; break;
                        case "Savings": typeRu = "Накопления"; break;
                        default: typeRu = typeVal; break;
                    }
                    sp.Children.Add(new TextBlock { Text = $"Тип: {typeRu}", FontSize = 14, Foreground = (Brush)FindResource("TextMutedBrush"), Margin = new Thickness(0, 5, 0, 10) });
                    sp.Children.Add(new TextBlock { Text = $"Баланс: {Convert.ToDecimal(row["current_balance"]):N2} ₽", FontSize = 24, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("AccentBrush") });

                    WrapPanel btnPanel = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
                    int accountId = Convert.ToInt32(row["id"]);

                    Button btnEdit = new Button { Content = "✏️", ToolTip = "Редактировать", Style = (Style)FindResource("SecondaryButton"), Margin = new Thickness(0, 0, 5, 0), Padding = new Thickness(10, 5, 10, 5) };
                    btnEdit.Click += (s, e) => ShowEditAccountDialog(accountId);
                    btnPanel.Children.Add(btnEdit);

                    Button btnDelete = new Button { Content = "🗑️", ToolTip = "Удалить", Style = (Style)FindResource("SecondaryButton"), Padding = new Thickness(10, 5, 10, 5) };
                    btnDelete.Click += (s, e) => DeleteAccount(accountId);
                    btnPanel.Children.Add(btnDelete);

                    sp.Children.Add(btnPanel);
                    card.Child = sp;
                    panel.Children.Add(card);
                }
            }
            MainContent.Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        }

        private void ShowCreateAccountDialog()
        {
            Window dialog = new Window
            {
                Title = "Создание нового счета",
                Width = 450,
                Height = 420, // 🔥 Увеличил высоту
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                Background = (Brush)FindResource("WindowBackgroundBrush")
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(25) };

            TextBlock CreateLabel(string text) => new TextBlock
            {
                Text = text,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("TextBrush"),
                Margin = new Thickness(0, 0, 0, 8),
                FontSize = 14
            };

            TextBox CreateInput() => new TextBox
            {
                Margin = new Thickness(0, 0, 0, 20),
                Padding = new Thickness(12, 10, 12, 10),
                Background = (Brush)FindResource("InputBackgroundBrush"),
                BorderBrush = (Brush)FindResource("InputBorderBrush"),
                Foreground = (Brush)FindResource("TextBrush"),
                BorderThickness = new Thickness(1),
                FontSize = 14
            };

            ComboBox CreateCombo() => new ComboBox
            {
                Margin = new Thickness(0, 0, 0, 20),
                Padding = new Thickness(12, 10, 12, 10),
                Background = (Brush)FindResource("InputBackgroundBrush"),
                BorderBrush = (Brush)FindResource("InputBorderBrush"),
                Foreground = (Brush)FindResource("TextBrush"),
                BorderThickness = new Thickness(1),
                FontSize = 14
            };

            panel.Children.Add(CreateLabel("Название счета:"));
            TextBox txtName = CreateInput();
            txtName.Text = "Основной счет";
            panel.Children.Add(txtName);

            panel.Children.Add(CreateLabel("Тип счета:"));
            ComboBox cbType = CreateCombo();
            cbType.Items.Add(new ComboBoxItem { Content = "Наличные", Tag = "Cash" });
            cbType.Items.Add(new ComboBoxItem { Content = "Банк", Tag = "Bank" });
            cbType.Items.Add(new ComboBoxItem { Content = "Карта", Tag = "Card" });
            cbType.Items.Add(new ComboBoxItem { Content = "Накопления", Tag = "Savings" });
            cbType.SelectedIndex = 2;
            panel.Children.Add(cbType);

            panel.Children.Add(CreateLabel("Начальный баланс (₽):"));
            TextBox txtBalance = CreateInput();
            txtBalance.Text = "0";
            panel.Children.Add(txtBalance);

            WrapPanel buttonPanel = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
            Button btnSave = new Button { Content = "💾 Создать", Style = (Style)FindResource("PrimaryButton"), Margin = new Thickness(0, 0, 10, 0), Padding = new Thickness(20, 10, 20, 10) };
            btnSave.Click += (s, ev) => SaveAccount(txtName, cbType, txtBalance, dialog);
            buttonPanel.Children.Add(btnSave);

            Button btnCancel = new Button { Content = "❌ Отмена", Style = (Style)FindResource("SecondaryButton"), Padding = new Thickness(20, 10, 20, 10) };
            btnCancel.Click += (s, ev) => dialog.Close();
            buttonPanel.Children.Add(btnCancel);

            panel.Children.Add(buttonPanel);
            dialog.Content = panel;
            dialog.ShowDialog();
        }

        private void ShowEditAccountDialog(int accountId)
        {
            var accountData = _accountService.GetAccountById(accountId, _userId);
            if (accountData == null) return;

            Window dialog = new Window
            {
                Title = "Редактировать счет",
                Width = 450,
                Height = 420, // 🔥 Увеличил высоту
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                Background = (Brush)FindResource("WindowBackgroundBrush")
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(25) };

            TextBlock CreateLabel(string text) => new TextBlock
            {
                Text = text,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("TextBrush"),
                Margin = new Thickness(0, 0, 0, 8),
                FontSize = 14
            };

            TextBox CreateInput(string text) => new TextBox
            {
                Text = text,
                Margin = new Thickness(0, 0, 0, 20),
                Padding = new Thickness(12, 10, 12, 10),
                Background = (Brush)FindResource("InputBackgroundBrush"),
                BorderBrush = (Brush)FindResource("InputBorderBrush"),
                Foreground = (Brush)FindResource("TextBrush"),
                BorderThickness = new Thickness(1),
                FontSize = 14
            };

            ComboBox CreateCombo() => new ComboBox
            {
                Margin = new Thickness(0, 0, 0, 20),
                Padding = new Thickness(12, 10, 12, 10),
                Background = (Brush)FindResource("InputBackgroundBrush"),
                BorderBrush = (Brush)FindResource("InputBorderBrush"),
                Foreground = (Brush)FindResource("TextBrush"),
                BorderThickness = new Thickness(1),
                FontSize = 14
            };

            panel.Children.Add(CreateLabel("Название счета:"));
            TextBox txtName = CreateInput(accountData["name"].ToString());
            panel.Children.Add(txtName);

            panel.Children.Add(CreateLabel("Тип счета:"));
            ComboBox cbType = CreateCombo();
            cbType.Items.Add(new ComboBoxItem { Content = "Наличные", Tag = "Cash" });
            cbType.Items.Add(new ComboBoxItem { Content = "Банк", Tag = "Bank" });
            cbType.Items.Add(new ComboBoxItem { Content = "Карта", Tag = "Card" });
            cbType.Items.Add(new ComboBoxItem { Content = "Накопления", Tag = "Savings" });
            string currentType = accountData["type"].ToString();
            foreach (ComboBoxItem cbItem in cbType.Items)
            {
                if (cbItem.Tag.ToString() == currentType) { cbType.SelectedItem = cbItem; break; }
            }
            panel.Children.Add(cbType);

            panel.Children.Add(CreateLabel("Текущий баланс (₽):"));
            TextBox txtBalance = CreateInput(Convert.ToDecimal(accountData["current_balance"]).ToString());
            panel.Children.Add(txtBalance);

            WrapPanel buttonPanel = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
            Button btnSave = new Button { Content = "💾 Сохранить", Style = (Style)FindResource("PrimaryButton"), Margin = new Thickness(0, 0, 10, 0), Padding = new Thickness(20, 10, 20, 10) };
            btnSave.Click += (s, ev) => UpdateAccountWithBalance(accountId, txtName, cbType, txtBalance, dialog);
            buttonPanel.Children.Add(btnSave);

            Button btnCancel = new Button { Content = "❌ Отмена", Style = (Style)FindResource("SecondaryButton"), Padding = new Thickness(20, 10, 20, 10) };
            btnCancel.Click += (s, ev) => dialog.Close();
            buttonPanel.Children.Add(btnCancel);

            panel.Children.Add(buttonPanel);
            dialog.Content = panel;
            dialog.ShowDialog();
        }

        private void SaveAccount(TextBox txtName, ComboBox cbType, TextBox txtBalance, Window dialog)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtName.Text)) { CustomMessageBox.Show("Введите название счета", "Ошибка", MessageBoxButton.OK); return; }
                if (!decimal.TryParse(txtBalance.Text, out decimal balance)) { CustomMessageBox.Show("Введите корректный баланс", "Ошибка", MessageBoxButton.OK); return; }

                ComboBoxItem item = (ComboBoxItem)cbType.SelectedItem;
                string type = item != null ? item.Tag.ToString() : "Card";

                _accountService.CreateAccount(_userId, txtName.Text.Trim(), type, balance, "RUB");

                CustomMessageBox.Show("Счет создан успешно!", "Успех", MessageBoxButton.OK);
                dialog.Close();
                ShowAccounts();
            }
            catch (Exception ex) { CustomMessageBox.Show("Ошибка: " + ex.Message, "Ошибка", MessageBoxButton.OK); }
        }

        private void UpdateAccountWithBalance(int accountId, TextBox txtName, ComboBox cbType, TextBox txtBalance, Window dialog)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtName.Text)) { CustomMessageBox.Show("Введите название счета", "Ошибка", MessageBoxButton.OK); return; }
                if (!decimal.TryParse(txtBalance.Text, out decimal balance)) { CustomMessageBox.Show("Введите корректный баланс", "Ошибка", MessageBoxButton.OK); return; }

                ComboBoxItem item = (ComboBoxItem)cbType.SelectedItem;
                string type = item != null ? item.Tag.ToString() : "Card";

                _accountService.UpdateAccount(accountId, txtName.Text.Trim(), type);
                _accountService.UpdateAccountBalance(accountId, balance);

                CustomMessageBox.Show("Счет обновлен!", "Успех", MessageBoxButton.OK);
                dialog.Close();
                ShowAccounts();
            }
            catch (Exception ex) { CustomMessageBox.Show("Ошибка: " + ex.Message, "Ошибка", MessageBoxButton.OK); }
        }

        private void DeleteAccount(int accountId)
        {
            if (CustomMessageBox.Show("Вы уверены, что хотите удалить этот счет?", "Удаление", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                try { _accountService.DeleteAccount(accountId, _userId); ShowAccounts(); }
                catch (Exception ex) { CustomMessageBox.Show("Ошибка: " + ex.Message, "Ошибка", MessageBoxButton.OK); }
            }
        }

        private void ShowProfile()
        {
            StackPanel panel = new StackPanel();
            panel.Children.Add(new TextBlock { Text = "👤 Профиль пользователя", FontSize = 28, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("TextBrush"), Margin = new Thickness(0, 0, 0, 25) });

            var userData = _userService.GetUserById(_userId);
            Border avatarBorder = new Border { Width = 120, Height = 120, CornerRadius = new CornerRadius(60), Background = (Brush)FindResource("BorderBrush"), Margin = new Thickness(0, 0, 0, 20), HorizontalAlignment = HorizontalAlignment.Left };

            if (!string.IsNullOrWhiteSpace(userData?.AvatarPath) && File.Exists(userData.AvatarPath))
            {
                System.Windows.Controls.Image avatarImage = new System.Windows.Controls.Image { Source = AvatarHelper.LoadImageSafe(userData.AvatarPath), Stretch = Stretch.UniformToFill };
                avatarImage.Clip = new EllipseGeometry(new Point(60, 60), 60, 60);
                avatarBorder.Child = avatarImage;
            }
            else
            {
                avatarBorder.Child = new TextBlock { Text = "👤", FontSize = 60, Foreground = (Brush)FindResource("TextMutedBrush"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            }
            panel.Children.Add(avatarBorder);

            if (userData != null)
            {
                panel.Children.Add(CreateProfileRow("Логин", userData.Username ?? "-"));
                panel.Children.Add(CreateProfileRow("Email", userData.Email ?? "-")); // ✅ Email возвращён
                panel.Children.Add(CreateProfileRow("Имя", userData.FirstName ?? "-"));
                panel.Children.Add(CreateProfileRow("Фамилия", userData.LastName ?? "-"));
                panel.Children.Add(CreateProfileRow("Телефон", userData.Phone ?? "-"));
                panel.Children.Add(CreateProfileRow("Дата рождения", userData.DateOfBirth?.ToString("dd.MM.yyyy") ?? "-"));
                panel.Children.Add(CreateProfileRow("Ежемесячный доход", $"{userData.MonthlySalary:N2} ₽"));
                panel.Children.Add(CreateProfileRow("Цель накоплений", $"{userData.TargetSavings:N2} ₽"));
            }

            Border themeBorder = new Border { Background = (Brush)FindResource("CardBackgroundBrush"), CornerRadius = new CornerRadius(10), Padding = new Thickness(15), Margin = new Thickness(0, 0, 0, 20), BorderThickness = new Thickness(1), BorderBrush = (Brush)FindResource("BorderBrush") };
            StackPanel themePanel = new StackPanel();

            WrapPanel themeHeader = new WrapPanel();
            themeHeader.Children.Add(new TextBlock { Text = "🎨 Тема оформления:", FontWeight = FontWeights.SemiBold, Foreground = (Brush)FindResource("TextBrush"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 15, 0) });

            ToggleButton toggleTheme = new ToggleButton { Width = 60, Height = 30, IsChecked = (userData != null && userData.ThemePref == "Dark"), Cursor = System.Windows.Input.Cursors.Hand };
            ControlTemplate toggleTemplate = new ControlTemplate(typeof(ToggleButton));
            FrameworkElementFactory borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(15));
            borderFactory.SetValue(Border.WidthProperty, 60.0);
            borderFactory.SetValue(Border.HeightProperty, 30.0);
            borderFactory.SetBinding(Border.BackgroundProperty, new Binding("IsChecked") { RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent), Converter = new BoolToBackgroundConverter() });

            FrameworkElementFactory thumbFactory = new FrameworkElementFactory(typeof(Ellipse));
            thumbFactory.SetValue(Ellipse.WidthProperty, 26.0);
            thumbFactory.SetValue(Ellipse.HeightProperty, 26.0);
            thumbFactory.SetValue(Ellipse.FillProperty, Brushes.White);
            thumbFactory.SetValue(Ellipse.HorizontalAlignmentProperty, HorizontalAlignment.Left);
            thumbFactory.SetBinding(Ellipse.MarginProperty, new Binding("IsChecked") { RelativeSource = new RelativeSource(RelativeSourceMode.TemplatedParent), Converter = new BoolToMarginConverter() });

            borderFactory.AppendChild(thumbFactory);
            toggleTemplate.VisualTree = borderFactory;
            toggleTheme.Template = toggleTemplate;

            toggleTheme.Checked += (s, e) => { _userService.UpdateTheme(_userId, "Dark"); ThemeManager.ApplyTheme("Dark"); this.Background = (Brush)FindResource("WindowBackgroundBrush"); ShowProfile(); };
            toggleTheme.Unchecked += (s, e) => { _userService.UpdateTheme(_userId, "Light"); ThemeManager.ApplyTheme("Light"); this.Background = (Brush)FindResource("WindowBackgroundBrush"); ShowProfile(); };

            themeHeader.Children.Add(toggleTheme);
            TextBlock themeLabel = new TextBlock { Text = (userData != null && userData.ThemePref == "Dark") ? "Темная" : "Светлая", Foreground = (Brush)FindResource("TextMutedBrush"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            themeHeader.Children.Add(themeLabel);

            themePanel.Children.Add(themeHeader);
            themeBorder.Child = themePanel;
            panel.Children.Add(themeBorder);

            WrapPanel btnPanel = new WrapPanel { Margin = new Thickness(0, 20, 0, 0) };
            btnPanel.Children.Add(CreateButton("✏️ Редактировать профиль", (s, ev) => ShowEditProfileDialog(), "PrimaryButton"));
            btnPanel.Children.Add(CreateButton("📸 Загрузить аватар", (s, ev) => UploadAvatar(), "SecondaryButton"));
            btnPanel.Children.Add(CreateButton("🗑️ Удалить аватар", (s, ev) => DeleteAvatar(), "SecondaryButton"));
            btnPanel.Children.Add(CreateButton("🗑️ Удалить аккаунт", (s, ev) => DeleteAccountForever(), null, "#f87171"));
            panel.Children.Add(btnPanel);

            MainContent.Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        }

        public class BoolToBackgroundConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                bool isChecked = (bool)value;
                return isChecked ? new SolidColorBrush((Color)ColorConverter.ConvertFromString("#667eea")) : new SolidColorBrush((Color)ColorConverter.ConvertFromString("#cbd5e1"));
            }
            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
        }

        public class BoolToMarginConverter : IValueConverter
        {
            public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            {
                bool isChecked = (bool)value;
                return isChecked ? new Thickness(30, 2, 2, 2) : new Thickness(2, 2, 2, 2);
            }
            public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
        }

        private StackPanel CreateProfileRow(string label, string value)
        {
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 15) };
            sp.Children.Add(new TextBlock { Text = $"{label}: ", Width = 180, FontWeight = FontWeights.SemiBold, Foreground = (Brush)FindResource("TextMutedBrush") });
            sp.Children.Add(new TextBlock { Text = value, FontSize = 16, FontWeight = FontWeights.Bold, Foreground = (Brush)FindResource("TextBrush") });
            return sp;
        }

        private Button CreateButton(string content, RoutedEventHandler click, string styleName, string bgColor = null)
        {
            Button btn = new Button { Content = content, Padding = new Thickness(15, 8, 15, 8), Margin = new Thickness(0, 0, 10, 0) };
            if (!string.IsNullOrEmpty(styleName)) btn.Style = (Style)FindResource(styleName);
            if (!string.IsNullOrEmpty(bgColor)) { btn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(bgColor)); btn.Foreground = Brushes.White; }
            btn.Click += click;
            return btn;
        }

        private void UploadAvatar()
        {
            Microsoft.Win32.OpenFileDialog dlg = new Microsoft.Win32.OpenFileDialog { Filter = "Image files (.jpg,.jpeg,.png)|*.jpg;*.jpeg;*.png" };
            if (dlg.ShowDialog() == true)
            {
                var cropper = new AvatarCropperWindow(dlg.FileName) { Owner = this };
                if (cropper.ShowDialog() == true && cropper.ResultImage != null)
                {
                    string newPath = AvatarHelper.SaveAvatarFromImage(cropper.ResultImage, _userId);
                    _userService.UpdateAvatar(_userId, newPath);
                    _avatarPath = newPath;
                    LoadUserInfo();
                    ShowProfile();
                    CustomMessageBox.Show("Аватар успешно обновлён!", "Успех", MessageBoxButton.OK);
                }
            }
        }

        private void DeleteAvatar()
        {
            if (CustomMessageBox.Show("Удалить текущий аватар?", "Подтверждение", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                AvatarHelper.DeleteAvatar(_avatarPath);
                _userService.UpdateAvatar(_userId, null);
                _avatarPath = null;
                ShowProfile();
            }
        }

        private void ShowEditProfileDialog()
        {
            var userData = _userService.GetUserById(_userId);
            if (userData == null) return;

            Window dialog = new Window
            {
                Title = "Редактировать профиль",
                Width = 480,
                Height = 820, // 🔥 Увеличил высоту для email
                WindowStartupLocation = WindowStartupLocation.CenterOwner,
                Owner = this,
                ResizeMode = ResizeMode.NoResize,
                Background = (Brush)FindResource("WindowBackgroundBrush")
            };

            StackPanel panel = new StackPanel { Margin = new Thickness(20, 20, 20, 20) };

            TextBlock CreateLabel(string text) => new TextBlock
            {
                Text = text,
                FontWeight = FontWeights.SemiBold,
                Foreground = (Brush)FindResource("TextBrush"),
                Margin = new Thickness(0, 0, 0, 5)
            };

            TextBox CreateInput(string text) => new TextBox
            {
                Text = text,
                Margin = new Thickness(0, 0, 0, 12),
                Padding = new Thickness(10, 8, 10, 8),
                Background = (Brush)FindResource("InputBackgroundBrush"),
                BorderBrush = (Brush)FindResource("InputBorderBrush"),
                Foreground = (Brush)FindResource("TextBrush"),
                BorderThickness = new Thickness(1)
            };

            panel.Children.Add(CreateLabel("Логин:"));
            TextBox txtUsername = CreateInput(userData.Username ?? "");
            txtUsername.IsEnabled = false;
            txtUsername.Opacity = 0.7;
            panel.Children.Add(txtUsername);

            // ✅ Email возвращён
            panel.Children.Add(CreateLabel("Email:"));
            panel.Children.Add(CreateInput(userData.Email ?? ""));

            panel.Children.Add(CreateLabel("Имя:"));
            panel.Children.Add(CreateInput(userData.FirstName ?? ""));

            panel.Children.Add(CreateLabel("Фамилия:"));
            panel.Children.Add(CreateInput(userData.LastName ?? ""));

            panel.Children.Add(CreateLabel("Телефон:"));
            panel.Children.Add(CreateInput(userData.Phone ?? ""));

            panel.Children.Add(CreateLabel("Дата рождения:"));
            DatePicker dpDob = new DatePicker
            {
                SelectedDate = userData.DateOfBirth,
                Margin = new Thickness(0, 0, 0, 12),
                Padding = new Thickness(10, 8, 10, 8),
                Background = (Brush)FindResource("InputBackgroundBrush"),
                BorderBrush = (Brush)FindResource("InputBorderBrush"),
                Foreground = (Brush)FindResource("TextBrush"),
                BorderThickness = new Thickness(1)
            };
            panel.Children.Add(dpDob);

            panel.Children.Add(CreateLabel("Ежемесячный доход (₽):"));
            panel.Children.Add(CreateInput(userData.MonthlySalary.ToString()));

            panel.Children.Add(CreateLabel("Цель накоплений (₽):"));
            panel.Children.Add(CreateInput(userData.TargetSavings.ToString()));

            WrapPanel buttonPanel = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
            Button btnSave = new Button { Content = "💾 Сохранить", Style = (Style)FindResource("PrimaryButton"), Margin = new Thickness(0, 0, 10, 0), Padding = new Thickness(20, 10, 20, 10) };

            // 🔥 ИСПРАВЛЕННЫЕ ИНДЕКСЫ (пропускаем TextBlock-заголовки)
            btnSave.Click += (s, ev) => UpdateProfile(txtUsername,
                (TextBox)panel.Children[3],  // Email (было 2, теперь 3)
                (TextBox)panel.Children[5],  // Имя (было 4, теперь 5)
                (TextBox)panel.Children[7],  // Фамилия (было 6, теперь 7)
                (TextBox)panel.Children[9],  // Телефон (было 8, теперь 9)
                dpDob,
                (TextBox)panel.Children[13], // Доход (было 12, теперь 13)
                (TextBox)panel.Children[15], // Цель (было 14, теперь 15)
                dialog);

            buttonPanel.Children.Add(btnSave);

            Button btnCancel = new Button { Content = "❌ Отмена", Style = (Style)FindResource("SecondaryButton"), Padding = new Thickness(20, 10, 20, 10) };
            btnCancel.Click += (s, ev) => dialog.Close();
            buttonPanel.Children.Add(btnCancel);

            panel.Children.Add(buttonPanel);

            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled
            };
            scroll.Content = panel;
            dialog.Content = scroll;

            dialog.ShowDialog();
        }

        private void UpdateProfile(TextBox txtUsername, TextBox txtEmail, TextBox txtFirstName, TextBox txtLastName, TextBox txtPhone, DatePicker dpDob, TextBox txtSalary, TextBox txtTarget, Window dialog)
        {
            try
            {
                decimal salary = string.IsNullOrWhiteSpace(txtSalary.Text) ? 0 : Convert.ToDecimal(txtSalary.Text);
                decimal target = string.IsNullOrWhiteSpace(txtTarget.Text) ? 0 : Convert.ToDecimal(txtTarget.Text);

                _userService.UpdateProfile(_userId, txtUsername.Text, txtEmail.Text, txtFirstName.Text, txtLastName.Text, txtPhone.Text, dpDob.SelectedDate, salary, target);
                CustomMessageBox.Show("Профиль обновлен!", "Успех", MessageBoxButton.OK);
                dialog.Close();
                LoadUserInfo();
                ShowProfile();
            }
            catch (Exception ex) { CustomMessageBox.Show("Ошибка: " + ex.Message, "Ошибка", MessageBoxButton.OK); }
        }

        private void DeleteAccountForever()
        {
            if (CustomMessageBox.Show("⚠️ ВНИМАНИЕ! Удалить аккаунт со всеми данными?", "Удаление", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                _userService.DeleteUser(_userId);
                new LoginWindow().Show();
                Close();
            }
        }

        private void ExportToExcel()
        {
            Microsoft.Win32.SaveFileDialog dlg = new Microsoft.Win32.SaveFileDialog { FileName = $"Transactions_{DateTime.Now:yyyyMMdd}.csv", DefaultExt = ".csv", Filter = "Excel CSV (.csv)|*.csv" };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    _reportService.ExportToExcel(_userId, dlg.FileName, _filterFromDate, _filterToDate);
                    CustomMessageBox.Show("Экспорт в Excel выполнен успешно!", "Успех", MessageBoxButton.OK);
                }
                catch (Exception ex) { CustomMessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка", MessageBoxButton.OK); }
            }
        }

        private void ExportToPdf()
        {
            Microsoft.Win32.SaveFileDialog dlg = new Microsoft.Win32.SaveFileDialog { FileName = $"Report_{DateTime.Now:yyyyMMdd}.pdf", DefaultExt = ".pdf", Filter = "PDF (.pdf)|*.pdf" };
            if (dlg.ShowDialog() == true)
            {
                try
                {
                    string userName = !string.IsNullOrWhiteSpace(_userName) ? _userName : "Пользователь";
                    _reportService.ExportToPdf(_userId, userName, dlg.FileName, _filterFromDate, _filterToDate);
                    CustomMessageBox.Show("PDF-отчёт создан успешно!", "Успех", MessageBoxButton.OK);
                }
                catch (Exception ex) { CustomMessageBox.Show($"Ошибка экспорта: {ex.Message}", "Ошибка", MessageBoxButton.OK); }
            }
        }
    }
}