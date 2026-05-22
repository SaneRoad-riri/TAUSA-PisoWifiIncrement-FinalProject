using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using LiveCharts;
using LiveCharts.Wpf;
using MediaColor = System.Windows.Media.Color;
using SolidColorBrush = System.Windows.Media.SolidColorBrush;
using PisoWifiIncrement.Services;

namespace PisoWifiIncrement
{
    public partial class FormAdmin : Form
    {
        private int borderSize = 2;
        private Size formSize;
        private Button currentActiveButton;
        private System.Windows.Forms.Timer _sessionRefreshTimer;
        private readonly Admin _currentAdmin;
        private readonly DataService _dataService;
        private string _kioskName = "";
        private KioskService _kioskSvc;
        private AdminDashboardService _dashboardSvc;
        private AdminUserService _userSvc;
        private AdminSessionService _sessionSvc;
        private AdminAnalyticsService _analyticsSvc;
        private ContextMenuStrip userContextMenu;
        private sealed record AnalyticsTxRow(string Username, string PackageName, decimal Amount, int Minutes, DateTime DateTime);
        private List<AnalyticsTxRow> _currentAnalyticsRows = new();

        public FormAdmin()
        {
            InitializeComponent();
            this.Padding = new Padding(borderSize);
            this.BackColor = Color.FromArgb(214, 228, 247);
        }

        public FormAdmin(Admin admin, DataService dataService) : this()
        {
            _currentAdmin = admin;
            _dataService = dataService;
            _kioskSvc = new KioskService(_dataService);
            _dashboardSvc = new AdminDashboardService(_dataService, _kioskSvc);
            _userSvc = new AdminUserService(_dataService, _kioskSvc);
            _sessionSvc = new AdminSessionService(_dataService, _kioskSvc);
            _analyticsSvc = new AdminAnalyticsService(_dataService, _kioskSvc);
        }

        [DllImport("user32.DLL", EntryPoint = "ReleaseCapture")]
        private extern static void ReleaseCapture();

        [DllImport("user32.DLL", EntryPoint = "SendMessage")]
        private extern static void SendMessage(System.IntPtr hWnd, int wMsg, int wParam, int lParam);

        private void panelTitleBar_MouseDown(object sender, MouseEventArgs e)
        {
            ReleaseCapture();
            SendMessage(this.Handle, 0x112, 0xf012, 0);
        }

        private MaterialSkin.Controls.MaterialComboBox _packageFilterCombo;
        private ReaLTaiizor.Controls.HopeRichTextBox _sessionSearchBox;
        private MaterialSkin.Controls.MaterialComboBox _sessionPackageFilterCombo;

        private List<User> GetKioskUsers()
        {
            return _userSvc.GetKioskUsers(_currentAdmin.Id);
        }

        private void InitializeActiveSessionsFilter()
        {
            materialComboBox2.Items.Clear();
            materialComboBox2.Items.AddRange(new object[] { "All Time", "Today", "This Week", "This Month" });
            materialComboBox2.SelectedIndex = 0;
            materialComboBox2.Size = new Size(160, 49);
            materialComboBox2.SelectedIndexChanged += (s, e) => LoadActiveSessionsTable();

            label19.Visible = false;

            _sessionPackageFilterCombo = new MaterialSkin.Controls.MaterialComboBox();
            _sessionPackageFilterCombo.AutoResize = false;
            _sessionPackageFilterCombo.BackColor = Color.White;
            _sessionPackageFilterCombo.Depth = 0;
            _sessionPackageFilterCombo.DrawMode = DrawMode.OwnerDrawVariable;
            _sessionPackageFilterCombo.DropDownHeight = 174;
            _sessionPackageFilterCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _sessionPackageFilterCombo.DropDownWidth = 121;
            _sessionPackageFilterCombo.Font = new Font("Microsoft Sans Serif", 14F, FontStyle.Bold, GraphicsUnit.Pixel);
            _sessionPackageFilterCombo.ForeColor = Color.Black;
            _sessionPackageFilterCombo.FormattingEnabled = true;
            _sessionPackageFilterCombo.IntegralHeight = false;
            _sessionPackageFilterCombo.ItemHeight = 43;
            _sessionPackageFilterCombo.Location = new Point(materialComboBox2.Right + 10, materialComboBox2.Top);
            _sessionPackageFilterCombo.MaxDropDownItems = 4;
            _sessionPackageFilterCombo.MouseState = MaterialSkin.MouseState.OUT;
            _sessionPackageFilterCombo.Name = "sessionPackageFilterCombo";
            _sessionPackageFilterCombo.Size = new Size(180, 49);

            var packages = _dataService.GetAllUsers()
                .SelectMany(u => u.Transactions)
                .Select(t => t.PackageName)
                .Distinct()
                .ToList();

            _sessionPackageFilterCombo.Items.Add("All Packages");
            foreach (var p in packages)
            {
                _sessionPackageFilterCombo.Items.Add(p);
            }
            _sessionPackageFilterCombo.SelectedIndex = 0;
            _sessionPackageFilterCombo.SelectedIndexChanged += (s, e) => LoadActiveSessionsTable();
            panel19.Controls.Add(_sessionPackageFilterCombo);

            _sessionSearchBox = new ReaLTaiizor.Controls.HopeRichTextBox();
            _sessionSearchBox.BorderColor = Color.FromArgb(220, 223, 230);
            _sessionSearchBox.Font = new Font("Segoe UI", 12F);
            _sessionSearchBox.ForeColor = Color.FromArgb(48, 49, 51);
            _sessionSearchBox.Hint = "";
            _sessionSearchBox.HoverBorderColor = Color.FromArgb(64, 158, 255);
            _sessionSearchBox.Location = new Point(29, 39);
            _sessionSearchBox.MaxLength = 32767;
            _sessionSearchBox.Multiline = true;
            _sessionSearchBox.PasswordChar = '\0';
            _sessionSearchBox.ScrollBars = ScrollBars.None;
            _sessionSearchBox.Size = new Size(305, 49);
            _sessionSearchBox.Text = "Search Username";
            _sessionSearchBox.TextChanged += (s, e) => LoadActiveSessionsTable();
            _sessionSearchBox.GotFocus += (s, e) =>
            {
                if (_sessionSearchBox.Text == "Search Username") _sessionSearchBox.Text = "";
            };
            _sessionSearchBox.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(_sessionSearchBox.Text)) _sessionSearchBox.Text = "Search Username";
            };
            panel19.Controls.Add(_sessionSearchBox);
        }

        private void InitializeUsersFilter()
        {
            materialComboBox1.Items.Clear();
            materialComboBox1.Items.AddRange(new object[] { "All Time", "Today", "This Week", "This Month", "Last Month", "Last 3 Months", "Last 6 Months", "Last 1 Year", "Last 2 Years", "Last 3 Years", "Last 5 Years" });
            materialComboBox1.SelectedIndex = 0;
            materialComboBox1.Size = new Size(160, 49);
            materialComboBox1.SelectedIndexChanged += (s, e) => LoadUsersTable();

            label9.Visible = false;

            _packageFilterCombo = new MaterialSkin.Controls.MaterialComboBox();
            _packageFilterCombo.AutoResize = false;
            _packageFilterCombo.BackColor = Color.White;
            _packageFilterCombo.Depth = 0;
            _packageFilterCombo.DrawMode = DrawMode.OwnerDrawVariable;
            _packageFilterCombo.DropDownHeight = 174;
            _packageFilterCombo.DropDownStyle = ComboBoxStyle.DropDownList;
            _packageFilterCombo.DropDownWidth = 121;
            _packageFilterCombo.Font = new Font("Microsoft Sans Serif", 14F, FontStyle.Bold, GraphicsUnit.Pixel);
            _packageFilterCombo.ForeColor = Color.Black;
            _packageFilterCombo.FormattingEnabled = true;
            _packageFilterCombo.IntegralHeight = false;
            _packageFilterCombo.ItemHeight = 43;
            _packageFilterCombo.Location = new Point(materialComboBox1.Right + 10, materialComboBox1.Top);
            _packageFilterCombo.MaxDropDownItems = 4;
            _packageFilterCombo.MouseState = MaterialSkin.MouseState.OUT;
            _packageFilterCombo.Name = "packageFilterCombo";
            _packageFilterCombo.Size = new Size(180, 49);

            var packages = _dataService.GetAllUsers()
                .SelectMany(u => u.Transactions)
                .Select(t => t.PackageName)
                .Distinct()
                .ToList();

            _packageFilterCombo.Items.Add("All Packages");
            foreach (var p in packages)
            {
                _packageFilterCombo.Items.Add(p);
            }
            _packageFilterCombo.SelectedIndex = 0;
            _packageFilterCombo.SelectedIndexChanged += (s, e) => LoadUsersTable();

            panel5.Controls.Add(_packageFilterCombo);

            hopeRichTextBox1.TextChanged += (s, e) => LoadUsersTable();
            hopeRichTextBox1.GotFocus += (s, e) =>
            {
                if (hopeRichTextBox1.Text == "Search Username") hopeRichTextBox1.Text = "";
            };
            hopeRichTextBox1.LostFocus += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(hopeRichTextBox1.Text)) hopeRichTextBox1.Text = "Search Username";
            };
        }

        private void InitializeRevenueFilter()
        {
            materialComboBox3.Items.Clear();
            materialComboBox3.Items.AddRange(new object[] { "All Time", "Today", "This Week", "This Month", "Last Month", "Last 3 Months", "Last 6 Months", "Last 1 Year", "Last 2 Years", "Last 3 Years", "Last 5 Years" });
            materialComboBox3.SelectedIndex = 0;
            materialComboBox3.Size = new Size(160, 49);
            materialComboBox3.SelectedIndexChanged += (s, e) => LoadRevenueReport();
        }

        private void FormAdmin_Load(object sender, EventArgs e)
        {
            formSize = this.ClientSize;
            ShowPanel(panelAdminDashboard);
            SetActiveButton(btnAdminDashboard);

            var adminInfo = _kioskSvc.GetAdminInfo(_currentAdmin.Id);
            _kioskName = adminInfo?.KioskName ?? "";

            lblTitle.Text = string.IsNullOrEmpty(_kioskName)
                ? "Admin Dashboard"
                : $"Admin Dashboard - {_kioskName}";

            InitializeUsersFilter();
            InitializeActiveSessionsFilter();
            InitializeRevenueFilter();
            LoadAdminData();
            InitializeUserContextMenu();
            panel9.SizeChanged += (s, _) => CenterRevenueSummaryCards();

            _dataService.RefreshTransactionsAndSessions();

            _sessionRefreshTimer = new System.Windows.Forms.Timer();
            _sessionRefreshTimer.Interval = 3000;
            _sessionRefreshTimer.Tick += (s, args) =>
            {
                _dataService.RefreshTransactionsAndSessions();

                if (panelAdminDashboard.Visible)
                {
                    LoadDashboardStats();
                }

                if (panelActiveSession.Visible)
                {
                    LoadActiveSessionsTable();
                }

                if (panelUsers.Visible)
                {
                    LoadUsersTable();
                }
            };
            _sessionRefreshTimer.Start();

            _dataService.ActiveSessionsChanged += OnActiveSessionsChanged;
            KioskService.ReportsChanged += OnReportsChanged;

            filterdatereports.Items.Clear();
            filterdatereports.Items.AddRange(new object[] { "All Time", "Today", "This Week", "This Month", "Last Month", "Last 3 Months", "Last 6 Months", "Last 1 Year", "Last 2 Years", "Last 3 Years", "Last 5 Years" });
            filterdatereports.SelectedIndex = 0;

            filterdatereports.SelectedIndexChanged += (s, e) => LoadAdminReports();
        }

        private void LoadAdminData()
        {
            if (_currentAdmin != null)
            {
                label40.Text = $"Welcome back, {_currentAdmin.Username}.";
                label39.Text = $"Last login: {_currentAdmin.PreviousLogin:MMM d, yyyy 'at' h:mm tt}";
            }

            LoadDashboardStats();
        }

        private void LoadDashboardStats()
        {
            var stats = _dashboardSvc.GetStats(_currentAdmin.Id);
            label10.Text = stats.TotalUsers.ToString("D3");
            label22.Text = stats.ActiveSessions.ToString("D3");
            label26.Text = $"₱{stats.TodayRevenue:F2}";

            LoadTodayTransactions();
            LoadActiveUsersGrid();
        }

        private void LoadActiveSessionsTable()
        {
            dataGridView3.Rows.Clear();
            dataGridView3.Columns.Clear();

            dataGridView3.Columns.Add("Username", "Username");
            dataGridView3.Columns.Add("Package", "Package");
            dataGridView3.Columns.Add("Expires", "Expires");
            dataGridView3.Columns.Add("Remaining", "Remaining");

            var cancelColumn = new DataGridViewButtonColumn
            {
                Name = "Action",
                HeaderText = "Action",
                Text = "Cancel Session",
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat
            };
            cancelColumn.DefaultCellStyle.Padding = new Padding(5);
            cancelColumn.DefaultCellStyle.BackColor = Color.IndianRed;
            cancelColumn.DefaultCellStyle.ForeColor = Color.White;
            dataGridView3.Columns.Add(cancelColumn);

            ApplyModernGridStyle(dataGridView3);

            string searchTerm = _sessionSearchBox?.Text.Trim() ?? "";
            if (searchTerm == "Search Username") searchTerm = "";

            string dateFilter = materialComboBox2.SelectedItem?.ToString() ?? "All Time";
            string packageFilter = _sessionPackageFilterCombo?.SelectedItem?.ToString() ?? "All Packages";
            var today = DateTime.Today;

            var sessions = _sessionSvc.GetActiveSessions(_currentAdmin.Id).AsEnumerable();

            if (!string.IsNullOrEmpty(searchTerm))
                sessions = sessions.Where(s => s.Username.Contains(searchTerm, StringComparison.OrdinalIgnoreCase));

            if (packageFilter != "All Packages")
                sessions = sessions.Where(s => s.PackageName.Contains(packageFilter));

            if (dateFilter == "Today")
                sessions = sessions.Where(s => s.StartTime.Date == today);
            else if (dateFilter == "This Week")
            {
                var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
                sessions = sessions.Where(s => s.StartTime.Date >= startOfWeek);
            }
            else if (dateFilter == "This Month")
            {
                sessions = sessions.Where(s => s.StartTime.Month == today.Month && s.StartTime.Year == today.Year);
            }

            foreach (var session in sessions.OrderBy(s => s.EndTime))
            {
                dataGridView3.Rows.Add(
                    session.Username,
                    session.PackageName,
                    session.EndTime.ToString("HH:mm"),
                    $"{session.GetRemainingMinutes()} mins"
                );
            }
            dataGridView3.ClearSelection();
        }

        private void ApplyModernGridStyle(DataGridView grid)
        {
            grid.BackgroundColor = Color.White;
            grid.BorderStyle = BorderStyle.None;
            grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(214, 228, 247);
            grid.DefaultCellStyle.SelectionForeColor = Color.FromArgb(13, 27, 75);
            grid.DefaultCellStyle.BackColor = Color.White;
            grid.DefaultCellStyle.ForeColor = Color.FromArgb(74, 85, 104);
            grid.DefaultCellStyle.Font = new Font("Work Sans", 10F, FontStyle.Regular);
            grid.DefaultCellStyle.Padding = new Padding(5);

            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(13, 27, 75);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Work Sans SemiBold", 10.5F, FontStyle.Bold);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(5);
            grid.ColumnHeadersHeight = 45;
            grid.EnableHeadersVisualStyles = false;
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.ReadOnly = true;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            grid.CellClick -= Grid_CellClick;
            grid.CellClick += Grid_CellClick;
        }

        private void Grid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            var grid = (DataGridView)sender;
            if (e.RowIndex >= 0 && grid.Columns[e.ColumnIndex] is DataGridViewButtonColumn)
            {
                string username = grid.Rows[e.RowIndex].Cells["Username"].Value.ToString();
                var result = MessageBox.Show($"Are you sure you want to cancel the active session for user '{username}'?", "Cancel Session", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (result == DialogResult.Yes)
                {
                    _dataService.EndSession(username);
                    MessageBox.Show($"Session for user '{username}' cancelled successfully.", "Session Cancelled", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    LoadDashboardStats();
                    if (panelActiveSession.Visible)
                    {
                        LoadActiveSessionsTable();
                    }
                }
            }
        }

        private void LoadTodayTransactions()
        {
            dataGridView1.Rows.Clear();
            dataGridView1.Columns.Clear();
            dataGridView1.Columns.Add("User", "User");
            dataGridView1.Columns.Add("Package", "Package");
            dataGridView1.Columns.Add("Amount", "Amount");
            dataGridView1.Columns.Add("Time", "Time");

            ApplyModernGridStyle(dataGridView1);

            var txs = _dashboardSvc.GetTodayTransactions(_currentAdmin.Id);
            foreach (var tx in txs)
            {
                dataGridView1.Rows.Add(
                    tx.Username,
                    tx.PackageName,
                    $"₱{tx.Amount:F2}",
                    tx.DateTime.ToString("HH:mm")
                );
            }
            dataGridView1.ClearSelection();
        }

        private void LoadActiveUsersGrid()
        {
            dataGridView2.Rows.Clear();
            dataGridView2.Columns.Clear();

            dataGridView2.Columns.Add("Username", "Username");
            dataGridView2.Columns.Add("Package", "Package");
            dataGridView2.Columns.Add("Expires", "Expires");
            dataGridView2.Columns.Add("Remaining", "Remaining");

            var cancelColumn = new DataGridViewButtonColumn
            {
                Name = "Action",
                HeaderText = "Action",
                Text = "Cancel Session",
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat
            };
            cancelColumn.DefaultCellStyle.Padding = new Padding(5);
            cancelColumn.DefaultCellStyle.BackColor = Color.IndianRed;
            cancelColumn.DefaultCellStyle.ForeColor = Color.White;
            dataGridView2.Columns.Add(cancelColumn);

            ApplyModernGridStyle(dataGridView2);

            var sessions = _sessionSvc.GetActiveSessions(_currentAdmin.Id);
            foreach (var session in sessions.OrderBy(s => s.EndTime))
            {
                dataGridView2.Rows.Add(
                    session.Username,
                    session.PackageName,
                    session.EndTime.ToString("HH:mm"),
                    $"{session.GetRemainingMinutes()} mins"
                );
            }
            dataGridView2.ClearSelection();
        }

        private void LoadUsersTable()
        {
            kryptonDataGridView1.Rows.Clear();
            kryptonDataGridView1.Columns.Clear();

            kryptonDataGridView1.Columns.Add("Username", "Username");
            kryptonDataGridView1.Columns.Add("TotalSpent", "Total Spent");
            kryptonDataGridView1.Columns.Add("TotalMinutes", "Total Minutes");
            kryptonDataGridView1.Columns.Add("Transactions", "Transactions");
            kryptonDataGridView1.Columns.Add("LastActivity", "Last Activity");

            ApplyModernGridStyle(kryptonDataGridView1);

            string searchTerm = hopeRichTextBox1.Text.Trim();
            if (searchTerm == "Search Username") searchTerm = "";

            string dateFilter = materialComboBox1.SelectedItem?.ToString() ?? "All Time";
            string packageFilter = _packageFilterCombo?.SelectedItem?.ToString() ?? "All Packages";
            var today = DateTime.Today;

            var users = _userSvc.SearchUsers(_currentAdmin.Id, searchTerm);

            foreach (var user in users)
            {
                var transactions = user.Transactions.AsEnumerable();

                if (packageFilter != "All Packages")
                {
                    transactions = transactions.Where(t => t.PackageName.Contains(packageFilter));
                }

                if (dateFilter == "Today")
                {
                    transactions = transactions.Where(t => t.DateTime.Date == today);
                }
                else if (dateFilter == "This Week")
                {
                    var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
                    transactions = transactions.Where(t => t.DateTime.Date >= startOfWeek);
                }
                else if (dateFilter == "This Month")
                {
                    transactions = transactions.Where(t => t.DateTime.Month == today.Month && t.DateTime.Year == today.Year);
                }
                else if (dateFilter == "Last Month")
                {
                    var lastMonth = today.AddMonths(-1);
                    var startOfLastMonth = new DateTime(lastMonth.Year, lastMonth.Month, 1);
                    var endOfLastMonth = startOfLastMonth.AddMonths(1).AddSeconds(-1);
                    transactions = transactions.Where(t => t.DateTime >= startOfLastMonth && t.DateTime <= endOfLastMonth);
                }
                else if (dateFilter == "Last 3 Months")
                {
                    var threeMonthsAgo = today.AddMonths(-3);
                    transactions = transactions.Where(t => t.DateTime >= threeMonthsAgo);
                }
                else if (dateFilter == "Last 6 Months")
                {
                    var sixMonthsAgo = today.AddMonths(-6);
                    transactions = transactions.Where(t => t.DateTime >= sixMonthsAgo);
                }
                else if (dateFilter == "Last 1 Year")
                {
                    var oneYearAgo = today.AddYears(-1);
                    transactions = transactions.Where(t => t.DateTime >= oneYearAgo);
                }
                else if (dateFilter == "Last 2 Years")
                {
                    var twoYearsAgo = today.AddYears(-2);
                    transactions = transactions.Where(t => t.DateTime >= twoYearsAgo);
                }
                else if (dateFilter == "Last 3 Years")
                {
                    var threeYearsAgo = today.AddYears(-3);
                    transactions = transactions.Where(t => t.DateTime >= threeYearsAgo);
                }
                else if (dateFilter == "Last 5 Years")
                {
                    var fiveYearsAgo = today.AddYears(-5);
                    transactions = transactions.Where(t => t.DateTime >= fiveYearsAgo);
                }

                var filteredTx = transactions.ToList();

                if (filteredTx.Count == 0 && (packageFilter != "All Packages" || dateFilter != "All Time"))
                {
                    continue;
                }

                var amountSpent = filteredTx.Sum(t => t.Amount);
                var minutes = filteredTx.Sum(t => t.Minutes);
                var txCount = filteredTx.Count;
                var lastTxDate = filteredTx.OrderByDescending(t => t.DateTime).FirstOrDefault()?.DateTime;

                var displayDate = lastTxDate.HasValue ? lastTxDate.Value.ToString("yyyy-MM-dd HH:mm") : "N/A";

                kryptonDataGridView1.Rows.Add(
                    user.Username,
                    $"₱{amountSpent:F2}",
                    $"{minutes} mins",
                    txCount,
                    displayDate
                );
            }
            kryptonDataGridView1.ClearSelection();
        }

        private void LoadRevenueReport()
        {
            var filter = materialComboBox3.SelectedItem?.ToString() ?? "All Time";

            var txs = _analyticsSvc.GetFilteredTransactions(_currentAdmin.Id, filter);

            var txList = txs.Select(t => new Transaction
            {
                PackageName = t.PackageName,
                Amount = t.Amount,
                Minutes = t.Minutes,
                DateTime = t.DateTime
            }).ToList();

            _currentAnalyticsRows = txs
                .Select(x => new AnalyticsTxRow(x.Username, x.PackageName, x.Amount, x.Minutes, x.DateTime))
                .OrderByDescending(x => x.DateTime)
                .ToList();

            var revenue = txList.Sum(t => t.Amount);
            var txCount = txList.Count;
            var userCount = txs.Select(t => t.Username).Distinct(StringComparer.OrdinalIgnoreCase).Count();

            label3.Text = $"₱{revenue:F2}";
            label4.Text = txCount.ToString("N0");
            label5.Text = userCount.ToString("N0");
            CenterRevenueSummaryCards();

            var byPackage = _analyticsSvc.GetRevenueByPackage(_currentAdmin.Id, filter);

            var palette = new[]
            {
                System.Drawing.Color.FromArgb(59, 130, 246),
                System.Drawing.Color.FromArgb(16, 185, 129),
                System.Drawing.Color.FromArgb(245, 158, 11),
                System.Drawing.Color.FromArgb(139, 92, 246),
                System.Drawing.Color.FromArgb(236, 72, 153),
                System.Drawing.Color.FromArgb(14, 165, 233),
                System.Drawing.Color.FromArgb(244, 63, 94),
                System.Drawing.Color.FromArgb(100, 116, 139),
            };

            var piechartData = new SeriesCollection();
            int colorIndex = 0;

            foreach (var item in byPackage)
            {
                var c = palette[colorIndex++ % palette.Length];
                var fill = new SolidColorBrush(MediaColor.FromRgb(c.R, c.G, c.B));

                piechartData.Add(new PieSeries
                {
                    Title = $"{item.PackageName} ({item.TransactionCount} Sales)",
                    Values = new ChartValues<double> { (double)item.Revenue },
                    DataLabels = true,
                    LabelPoint = chartPoint => string.Format("₱{0:F2} ({1:P0})", chartPoint.Y, chartPoint.Participation),
                    Fill = fill,
                    StrokeThickness = 0,
                    PushOut = 2,
                    FontSize = 11,
                    Foreground = new SolidColorBrush(MediaColor.FromRgb(13, 27, 75))
                });
            }

            dataGridView4.Series = piechartData;
            dataGridView4.LegendLocation = LegendLocation.Right;
            dataGridView4.HoverPushOut = 6;
            dataGridView4.BackColor = System.Drawing.Color.Transparent;
            dataGridView4.ForeColor = System.Drawing.Color.FromArgb(13, 27, 75);

            LoadRevenueTrendChart(filter, txList);
        }

        private void btnExportAnalyticsCsv_Click(object sender, EventArgs e)
        {
            try
            {
                if (_currentAnalyticsRows.Count == 0)
                {
                    MessageBox.Show("No transactions found for the selected timeline.", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var filter = materialComboBox3.SelectedItem?.ToString() ?? "All Time";
                var defaultName = $"analytics_{SanitizeFilePart(filter)}_{DateTime.Now:yyyyMMdd_HHmm}.csv";

                using var sfd = new SaveFileDialog
                {
                    Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                    FileName = defaultName,
                    Title = "Export Analytics to CSV"
                };

                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                using var writer = new System.IO.StreamWriter(sfd.FileName, false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
                writer.WriteLine("Username,Package,Amount,Minutes,TransactionDate");
                foreach (var row in _currentAnalyticsRows.OrderBy(r => r.DateTime))
                {
                    writer.WriteLine(string.Join(",",
                        Csv(row.Username),
                        Csv(row.PackageName),
                        Csv(row.Amount.ToString("F2")),
                        Csv(row.Minutes.ToString()),
                        Csv(row.DateTime.ToString("yyyy-MM-dd HH:mm:ss"))
                    ));
                }

                MessageBox.Show("Export complete.", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "Export analytics CSV failed");
                MessageBox.Show($"Export failed: {ex.Message}\n\nSee log:\n{AppLog.LogFilePath}", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void aloneButton1_Click(object sender, EventArgs e)
        {
            try
            {
                if (kryptonDataGridView1.Rows.Count == 0)
                {
                    MessageBox.Show("No user data found to export.", "Export Users", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                var defaultName = $"users_{DateTime.Now:yyyyMMdd_HHmm}.csv";

                using var sfd = new SaveFileDialog
                {
                    Filter = "CSV files (*.csv)|*.csv|All files (*.*)|*.*",
                    FileName = defaultName,
                    Title = "Export Users Data to CSV"
                };

                if (sfd.ShowDialog(this) != DialogResult.OK) return;

                using var writer = new System.IO.StreamWriter(sfd.FileName, false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));

                var headers = kryptonDataGridView1.Columns.Cast<DataGridViewColumn>().Select(c => Csv(c.HeaderText));
                writer.WriteLine(string.Join(",", headers));

                foreach (DataGridViewRow row in kryptonDataGridView1.Rows)
                {
                    if (row.IsNewRow) continue;

                    var cells = row.Cells.Cast<DataGridViewCell>().Select(c => Csv(c.Value?.ToString() ?? ""));
                    writer.WriteLine(string.Join(",", cells));
                }

                MessageBox.Show("Users successfully exported to CSV.", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "Export users CSV failed");
                MessageBox.Show($"Export failed: {ex.Message}\n\nSee log:\n{AppLog.LogFilePath}", "Export CSV", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string Csv(string value)
        {
            value ??= "";
            bool mustQuote = value.Contains(',') || value.Contains('"') || value.Contains('\n') || value.Contains('\r');
            if (!mustQuote) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static string SanitizeFilePart(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return "all";
            var invalid = System.IO.Path.GetInvalidFileNameChars();
            var cleaned = new string(value.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
            return cleaned.Replace(' ', '_').ToLowerInvariant();
        }

        private void LoadRevenueTrendChart(string filter, List<Transaction> txList)
        {
            var today = DateTime.Today;
            List<string> labels;
            List<double> revenueValues;
            List<double> transactionCounts;

            if (filter == "Today")
            {
                labels = Enumerable.Range(0, 24).Select(h => $"{h:00}:00").ToList();
                var revMap = txList
                    .GroupBy(t => t.DateTime.Hour)
                    .ToDictionary(g => g.Key, g => g.Sum(t => t.Amount));
                var countMap = txList
                    .GroupBy(t => t.DateTime.Hour)
                    .ToDictionary(g => g.Key, g => (double)g.Count());

                revenueValues = Enumerable.Range(0, 24)
                    .Select(h => revMap.TryGetValue(h, out var v) ? (double)v : 0d)
                    .ToList();
                transactionCounts = Enumerable.Range(0, 24)
                    .Select(h => countMap.TryGetValue(h, out var v) ? v : 0d)
                    .ToList();
            }
            else if (filter == "This Week")
            {
                var startOfWeek = today.AddDays(-(int)today.DayOfWeek).Date;
                labels = Enumerable.Range(0, 7).Select(i => startOfWeek.AddDays(i).ToString("ddd")).ToList();
                var revMap = txList
                    .GroupBy(t => t.DateTime.Date)
                    .ToDictionary(g => g.Key, g => g.Sum(t => t.Amount));
                var countMap = txList
                    .GroupBy(t => t.DateTime.Date)
                    .ToDictionary(g => g.Key, g => (double)g.Count());

                revenueValues = Enumerable.Range(0, 7)
                    .Select(i =>
                    {
                        var d = startOfWeek.AddDays(i);
                        return revMap.TryGetValue(d, out var v) ? (double)v : 0d;
                    }).ToList();
                transactionCounts = Enumerable.Range(0, 7)
                    .Select(i =>
                    {
                        var d = startOfWeek.AddDays(i);
                        return countMap.TryGetValue(d, out var v) ? v : 0d;
                    }).ToList();
            }
            else
            {
                var grouped = txList
                    .GroupBy(t => new DateTime(t.DateTime.Year, t.DateTime.Month, 1))
                    .OrderBy(g => g.Key)
                    .Select(g => new { Month = g.Key, Revenue = g.Sum(t => t.Amount), Count = g.Count() })
                    .ToList();

                labels = grouped.Select(x => x.Month.ToString("MMM yyyy")).ToList();
                revenueValues = grouped.Select(x => (double)x.Revenue).ToList();
                transactionCounts = grouped.Select(x => (double)x.Count).ToList();
            }

            var blueAccent = System.Drawing.Color.FromArgb(59, 130, 246);
            var greenAccent = System.Drawing.Color.FromArgb(16, 185, 129);

            revenueTrendChart.Series = new SeriesCollection
            {
                new ColumnSeries
                {
                    Title = "Revenue",
                    Values = new ChartValues<double>(revenueValues),
                    DataLabels = false,
                    Fill = new SolidColorBrush(MediaColor.FromRgb(blueAccent.R, blueAccent.G, blueAccent.B)),
                    StrokeThickness = 0,
                    MaxColumnWidth = 26,
                    ScalesYAt = 0
                },
                new LineSeries
                {
                    Title = "Transaction Count",
                    Values = new ChartValues<double>(transactionCounts),
                    DataLabels = false,
                    Stroke = new SolidColorBrush(MediaColor.FromRgb(greenAccent.R, greenAccent.G, greenAccent.B)),
                    Fill = System.Windows.Media.Brushes.Transparent,
                    StrokeThickness = 3,
                    PointGeometrySize = 10,
                    ScalesYAt = 1
                }
            };

            revenueTrendChart.AxisX.Clear();
            revenueTrendChart.AxisY.Clear();

            revenueTrendChart.AxisX.Add(new Axis
            {
                Labels = labels,
                Separator = new Separator { Step = 1, IsEnabled = false },
                Foreground = new SolidColorBrush(MediaColor.FromRgb(74, 85, 104)),
                FontSize = 11
            });

            revenueTrendChart.AxisY.Add(new Axis
            {
                Title = "Revenue (₱)",
                LabelFormatter = v => $"₱{v:N0}",
                Separator = new Separator { StrokeThickness = 1, Stroke = new SolidColorBrush(MediaColor.FromRgb(226, 232, 240)) },
                Foreground = new SolidColorBrush(MediaColor.FromRgb(59, 130, 246)),
                FontSize = 11,
                MinValue = 0
            });

            revenueTrendChart.AxisY.Add(new Axis
            {
                Title = "Transactions",
                LabelFormatter = v => v.ToString("N0"),
                Position = AxisPosition.RightTop,
                Separator = new Separator { IsEnabled = false },
                Foreground = new SolidColorBrush(MediaColor.FromRgb(16, 185, 129)),
                FontSize = 11,
                MinValue = 0
            });

            revenueTrendChart.BackColor = System.Drawing.Color.Transparent;
            revenueTrendChart.ForeColor = System.Drawing.Color.FromArgb(13, 27, 75);
            revenueTrendChart.LegendLocation = LegendLocation.Top;
            revenueTrendChart.DisableAnimations = true;
        }

        private void CenterRevenueSummaryCards()
        {
            CenterSummaryCard(panel14, label7, label3);
            CenterSummaryCard(panel12, label6, label4);
            CenterSummaryCard(panel10, label27, label5);
        }

        private static void CenterSummaryCard(Panel card, Label title, Label value)
        {
            if (card == null || title == null || value == null) return;

            title.Left = Math.Max(card.Padding.Left, (card.ClientSize.Width - title.PreferredWidth) / 2);
            title.Top = card.Padding.Top;

            int availableTop = title.Bottom + 8;
            int availableHeight = Math.Max(0, card.ClientSize.Height - availableTop - card.Padding.Bottom);

            value.Left = Math.Max(card.Padding.Left, (card.ClientSize.Width - value.PreferredWidth) / 2);
            value.Top = availableTop + Math.Max(0, (availableHeight - value.PreferredHeight) / 2);
        }

        private void ShowPanel(Panel panelToShow)
        {
            panelRevenueReport.Visible = false;
            panelUsers.Visible = false;
            panelActiveSession.Visible = false;
            panelAdminDashboard.Visible = false;
            panelAdminReport.Visible = false;
            panelToShow.Visible = true;
        }

        private void SetActiveButton(Button clickedButton)
        {
            foreach (Button btn in panelMenu.Controls.OfType<Button>())
            {
                btn.BackColor = Color.FromArgb(13, 27, 75);
                btn.ForeColor = Color.White;
                btn.Font = new Font(btn.Font, FontStyle.Regular);
            }
            clickedButton.BackColor = Color.FromArgb(26, 47, 110);
            clickedButton.ForeColor = Color.White;
            clickedButton.Font = new Font(clickedButton.Font, FontStyle.Bold);
            currentActiveButton = clickedButton;
        }

        private void btnAdminDashboard_Click(object sender, EventArgs e)
        {
            lblTitle.Text = string.IsNullOrEmpty(_kioskName)
                ? "Dashboard"
                : $"Dashboard - {_kioskName}";
            ShowPanel(panelAdminDashboard);
            SetActiveButton(btnAdminDashboard);
            LoadDashboardStats();
        }

        private void btnUsers_Click(object sender, EventArgs e)
        {
            lblTitle.Text = string.IsNullOrEmpty(_kioskName)
                ? "Users & Transactions"
                : $"Users & Transactions - {_kioskName}";
            ShowPanel(panelUsers);
            SetActiveButton(btnUsers);
            LoadUsersTable();
        }

        private void btnActiveSession_Click(object sender, EventArgs e)
        {
            lblTitle.Text = string.IsNullOrEmpty(_kioskName)
                ? "Active Sessions"
                : $"Active Sessions - {_kioskName}";
            ShowPanel(panelActiveSession);
            SetActiveButton(btnActiveSession);
            LoadActiveSessionsTable();
        }

        private void btnRevenueReport_Click(object sender, EventArgs e)
        {
            lblTitle.Text = string.IsNullOrEmpty(_kioskName)
                ? "Analytics"
                : $"Analytics - {_kioskName}";
            ShowPanel(panelRevenueReport);
            SetActiveButton(btnRevenueReport);
            LoadRevenueReport();
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            DialogResult result = MessageBox.Show(
                "Are you sure you want to logout?",
                "Logout Confirmation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                if (Login.CurrentLoginForm != null)
                {
                    Login.CurrentLoginForm.Show();
                }
                else
                {
                    var login = new Login();
                    login.Show();
                }
                this.Close();
            }
        }

        private void CollapseMenu()
        {
            if (this.panelMenu.Width > 200)
            {
                panelMenu.Width = 100;
                pictureBox1.Visible = false;
                btnMenu.Dock = DockStyle.Top;
                foreach (Button menuButton in panelMenu.Controls.OfType<Button>())
                {
                    menuButton.Text = "";
                    menuButton.ImageAlign = ContentAlignment.MiddleCenter;
                    menuButton.Padding = new Padding(0);
                }
            }
            else
            {
                panelMenu.Width = 250;
                pictureBox1.Visible = true;
                btnMenu.Dock = DockStyle.None;
                foreach (Button menuButton in panelMenu.Controls.OfType<Button>())
                {
                    menuButton.Text = "    " + (menuButton.Tag?.ToString() ?? "");
                    menuButton.ImageAlign = ContentAlignment.MiddleLeft;
                    menuButton.Padding = new Padding(10, 0, 0, 0);
                }
            }
        }

        private void btnMenu_Click(object sender, EventArgs e)
        {
            CollapseMenu();
        }

        private void btnMinimize_Click(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Minimized;
        }

        private void btnMaximize_Click(object sender, EventArgs e)
        {
            if (this.WindowState == FormWindowState.Normal)
            {
                formSize = this.ClientSize;
                this.WindowState = FormWindowState.Maximized;
            }
            else
            {
                this.WindowState = FormWindowState.Normal;
                this.Size = formSize;
            }
        }

        private void btnClose_Click(object sender, EventArgs e)
        {
            Application.Exit();
        }

        private void FormAdmin_Resize(object sender, EventArgs e)
        {
            AdjustForm();
        }

        private void AdjustForm()
        {
            switch (this.WindowState)
            {
                case FormWindowState.Maximized:
                    this.Padding = new Padding(8, 8, 8, 0);
                    break;
                case FormWindowState.Normal:
                    if (this.Padding.Top != borderSize)
                        this.Padding = new Padding(borderSize);
                    break;
            }
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_NCCALCSIZE = 0x0083;
            const int WM_SYSCOMMAND = 0x0112;
            const int SC_MINIMIZE = 0xF020;
            const int SC_RESTORE = 0xF120;
            const int WM_NCHITTEST = 0x0084;
            const int resizeAreaSize = 10;
            const int HTCLIENT = 1;
            const int HTLEFT = 10;
            const int HTRIGHT = 11;
            const int HTTOP = 12;
            const int HTTOPLEFT = 13;
            const int HTTOPRIGHT = 14;
            const int HTBOTTOM = 15;
            const int HTBOTTOMLEFT = 16;
            const int HTBOTTOMRIGHT = 17;

            if (m.Msg == WM_NCHITTEST)
            {
                base.WndProc(ref m);
                if (this.WindowState == FormWindowState.Normal)
                {
                    if ((int)m.Result == HTCLIENT)
                    {
                        Point screenPoint = new Point(m.LParam.ToInt32());
                        Point clientPoint = this.PointToClient(screenPoint);
                        if (clientPoint.Y <= resizeAreaSize)
                        {
                            if (clientPoint.X <= resizeAreaSize) m.Result = (IntPtr)HTTOPLEFT;
                            else if (clientPoint.X < (this.Size.Width - resizeAreaSize)) m.Result = (IntPtr)HTTOP;
                            else m.Result = (IntPtr)HTTOPRIGHT;
                        }
                        else if (clientPoint.Y <= (this.Size.Height - resizeAreaSize))
                        {
                            if (clientPoint.X <= resizeAreaSize) m.Result = (IntPtr)HTLEFT;
                            else if (clientPoint.X > (this.Width - resizeAreaSize)) m.Result = (IntPtr)HTRIGHT;
                        }
                        else
                        {
                            if (clientPoint.X <= resizeAreaSize) m.Result = (IntPtr)HTBOTTOMLEFT;
                            else if (clientPoint.X < (this.Size.Width - resizeAreaSize)) m.Result = (IntPtr)HTBOTTOM;
                            else m.Result = (IntPtr)HTBOTTOMRIGHT;
                        }
                    }
                }
                return;
            }
            if (m.Msg == WM_NCCALCSIZE && m.WParam.ToInt32() == 1) return;
            if (m.Msg == WM_SYSCOMMAND)
            {
                int wParam = (m.WParam.ToInt32() & 0xFFF0);
                if (wParam == SC_MINIMIZE) formSize = this.ClientSize;
                if (wParam == SC_RESTORE) this.Size = formSize;
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _sessionRefreshTimer?.Stop();
            _sessionRefreshTimer?.Dispose();
            _dataService.ActiveSessionsChanged -= OnActiveSessionsChanged;
            KioskService.ReportsChanged -= OnReportsChanged;
            base.OnFormClosing(e);
        }

        private void OnActiveSessionsChanged()
        {
            if (panelActiveSession.Visible)
            {
                this.Invoke((MethodInvoker)delegate
                {
                    LoadActiveSessionsTable();
                });
            }
        }

        private void OnReportsChanged()
        {
            if (panelAdminReport != null && panelAdminReport.Visible)
            {
                this.Invoke((MethodInvoker)delegate
                {
                    LoadAdminReports();
                });
            }
        }

        private void btnReport_Click(object sender, EventArgs e)
        {
            lblTitle.Text = string.IsNullOrEmpty(_kioskName)
                ? "User Reports"
                : $"User Reports - {_kioskName}";

            ShowPanel(panelAdminReport);
            SetActiveButton(btnReport);
            LoadAdminReports();
        }

        private void LoadAdminReports()
        {
            var adminInfo = _kioskSvc.GetAdminInfo(_currentAdmin.Id);
            int kioskId = adminInfo?.KioskId ?? 0;

            var allReports = _kioskSvc.GetKioskReports(kioskId);

            string dateFilter = filterdatereports.SelectedItem?.ToString() ?? "All Time";
            DateTime today = DateTime.Today;

            IEnumerable<KioskService.ReportItem> filteredReports = allReports;

            if (dateFilter == "Today")
            {
                filteredReports = filteredReports.Where(r => r.ReportDate.Date == today);
            }
            else if (dateFilter == "This Week")
            {
                var startOfWeek = today.AddDays(-(int)today.DayOfWeek);
                filteredReports = filteredReports.Where(r => r.ReportDate.Date >= startOfWeek);
            }
            else if (dateFilter == "This Month")
            {
                filteredReports = filteredReports.Where(r => r.ReportDate.Month == today.Month && r.ReportDate.Year == today.Year);
            }
            else if (dateFilter == "Last Month")
            {
                var lastMonth = today.AddMonths(-1);
                var startOfLastMonth = new DateTime(lastMonth.Year, lastMonth.Month, 1);
                var endOfLastMonth = startOfLastMonth.AddMonths(1).AddSeconds(-1);
                filteredReports = filteredReports.Where(r => r.ReportDate >= startOfLastMonth && r.ReportDate <= endOfLastMonth);
            }
            else if (dateFilter == "Last 3 Months")
            {
                var threeMonthsAgo = today.AddMonths(-3);
                filteredReports = filteredReports.Where(r => r.ReportDate >= threeMonthsAgo);
            }
            else if (dateFilter == "Last 6 Months")
            {
                var sixMonthsAgo = today.AddMonths(-6);
                filteredReports = filteredReports.Where(r => r.ReportDate >= sixMonthsAgo);
            }
            else if (dateFilter == "Last 1 Year")
            {
                var oneYearAgo = today.AddYears(-1);
                filteredReports = filteredReports.Where(r => r.ReportDate >= oneYearAgo);
            }
            else if (dateFilter == "Last 2 Years")
            {
                var twoYearsAgo = today.AddYears(-2);
                filteredReports = filteredReports.Where(r => r.ReportDate >= twoYearsAgo);
            }
            else if (dateFilter == "Last 3 Years")
            {
                var threeYearsAgo = today.AddYears(-3);
                filteredReports = filteredReports.Where(r => r.ReportDate >= threeYearsAgo);
            }
            else if (dateFilter == "Last 5 Years")
            {
                var fiveYearsAgo = today.AddYears(-5);
                filteredReports = filteredReports.Where(r => r.ReportDate >= fiveYearsAgo);
            }

            dgvadminreceivedreports.DataSource = filteredReports.ToList();

            if (dgvadminreceivedreports.Columns["ReportID"] != null)
                dgvadminreceivedreports.Columns["ReportID"].Visible = false;

            ApplyModernGridStyle(dgvadminreceivedreports);
        }

        private void dgvadminreceivedreports_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            int reportId = Convert.ToInt32(dgvadminreceivedreports.Rows[e.RowIndex].Cells["ReportID"].Value);
            string username = dgvadminreceivedreports.Rows[e.RowIndex].Cells["Username"].Value?.ToString() ?? "";
            string issue = dgvadminreceivedreports.Rows[e.RowIndex].Cells["Issue"].Value?.ToString() ?? "";
            string status = dgvadminreceivedreports.Rows[e.RowIndex].Cells["Status"].Value?.ToString() ?? "";
            string date = dgvadminreceivedreports.Rows[e.RowIndex].Cells["ReportDate"].Value?.ToString() ?? "";

            using (Form detailsForm = new Form())
            {
                detailsForm.Text = $"Report Details";
                detailsForm.Size = new Size(450, 400);
                detailsForm.StartPosition = FormStartPosition.CenterParent;
                detailsForm.FormBorderStyle = FormBorderStyle.FixedDialog;
                detailsForm.MaximizeBox = false;
                detailsForm.MinimizeBox = false;
                detailsForm.BackColor = Color.FromArgb(245, 247, 250);

                Label lblHeader = new Label
                {
                    Text = $"Reported by: {username}\nDate: {date}\nStatus: {status}",
                    Left = 20,
                    Top = 20,
                    AutoSize = true,
                    Font = new Font("Segoe UI SemiBold", 10.5F, FontStyle.Bold),
                    ForeColor = Color.FromArgb(13, 27, 75)
                };

                TextBox txtIssue = new TextBox
                {
                    Text = issue,
                    Left = 20,
                    Top = 90,
                    Width = 390,
                    Height = 180,
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Vertical,
                    Font = new Font("Segoe UI", 10F),
                    BackColor = Color.White,
                    ForeColor = Color.FromArgb(74, 85, 104)
                };

                Button btnClose = new Button
                {
                    Text = "Close",
                    Left = 310,
                    Top = 290,
                    Width = 100,
                    Height = 40,
                    FlatStyle = FlatStyle.Flat,
                    BackColor = Color.LightGray,
                    Font = new Font("Segoe UI", 9F, FontStyle.Bold)
                };
                btnClose.FlatAppearance.BorderSize = 0;
                btnClose.Click += (s, ev) => detailsForm.Close();

                detailsForm.Controls.Add(lblHeader);
                detailsForm.Controls.Add(txtIssue);
                detailsForm.Controls.Add(btnClose);

                if (status == "Pending")
                {
                    Button btnResolve = new Button
                    {
                        Text = "Resolved",
                        Left = 20,
                        Top = 290,
                        Width = 160,
                        Height = 40,
                        FlatStyle = FlatStyle.Flat,
                        BackColor = Color.MediumSeaGreen,
                        ForeColor = Color.White,
                        Font = new Font("Segoe UI", 9F, FontStyle.Bold)
                    };
                    btnResolve.FlatAppearance.BorderSize = 0;

                    btnResolve.Click += (s, ev) =>
                    {
                        var res = MessageBox.Show("Are you sure you want to mark this issue as resolved?", "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                        if (res == DialogResult.Yes)
                        {
                            _kioskSvc.ResolveReport(reportId);
                            MessageBox.Show("Report marked as resolved!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            LoadAdminReports();
                            detailsForm.Close();
                        }
                    };

                    detailsForm.Controls.Add(btnResolve);
                }

                detailsForm.ShowDialog();
            }
        }

        private void InitializeUserContextMenu()
        {
            userContextMenu = new ContextMenuStrip();
            var resetItem = new ToolStripMenuItem("🔑 Reset User Password");
            resetItem.Click += UserContextMenu_ResetPassword_Click;
            userContextMenu.Items.Add(resetItem);

            kryptonDataGridView1.ContextMenuStrip = userContextMenu;
        }

        private void UserContextMenu_ResetPassword_Click(object sender, EventArgs e)
        {
            if (kryptonDataGridView1.SelectedRows.Count == 0) return;

            string username = kryptonDataGridView1.SelectedRows[0].Cells["Username"].Value?.ToString();
            if (string.IsNullOrEmpty(username)) return;

            string newPass = PromptForPassword($"Reset Password for User: {username}");
            if (string.IsNullOrWhiteSpace(newPass)) return;

            var res = _kioskSvc.ResetUserPassword(username, newPass);
            if (res.Success)
            {
                MessageBox.Show($"✅ Password reset successfully for user '{username}'.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show($"❌ {res.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string PromptForPassword(string title)
        {
            using var form = new Form()
            {
                Width = 320,
                Height = 140,
                Text = title,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false
            };
            var txt = new TextBox() { Left = 15, Top = 25, Width = 270, PasswordChar = '*', Font = new Font("Segoe UI", 10) };
            var btnOk = new Button() { Text = "OK", Left = 145, Width = 70, Top = 60, DialogResult = DialogResult.OK };
            var btnCancel = new Button() { Text = "Cancel", Left = 225, Width = 70, Top = 60, DialogResult = DialogResult.Cancel };
            form.Controls.AddRange(new Control[] { txt, btnOk, btnCancel });
            form.AcceptButton = btnOk;
            form.CancelButton = btnCancel;

            return form.ShowDialog() == DialogResult.OK ? txt.Text : null;
        }
    }
}
