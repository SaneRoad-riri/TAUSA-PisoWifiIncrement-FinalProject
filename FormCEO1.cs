#nullable disable
using System;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using LiveCharts;
using LiveCharts.WinForms;
using LiveCharts.Wpf;
using MediaColor = System.Windows.Media.Color;
using SolidColorBrush = System.Windows.Media.SolidColorBrush;
using PisoWifiIncrement.Services;

namespace PisoWifiIncrement
{
    public partial class FormCEO1 : Form
    {
        private int borderSize = 2;
        private Size formSize;
        private readonly Admin _admin;
        private readonly DataService _dataService;
        private readonly KioskService _kioskSvc;
        private Kiosk _selectedKiosk = null;
        private LiveCharts.WinForms.CartesianChart _leaderboardChart;
        private LiveCharts.WinForms.CartesianChart _revenueOverTimeChart;
        private Services.CEODashboardService _ceoDashboardSvc;
        private System.Windows.Forms.Timer _analyticsRefreshTimer;
        private Login _loginForm = null;

        public FormCEO1(Admin admin, DataService dataService) : this(admin, dataService, null)
        {
        }

        public FormCEO1(Admin admin, DataService dataService, Login loginForm)
        {
            InitializeComponent();
            _admin = admin;
            _dataService = dataService;
            _loginForm = loginForm;
            _kioskSvc = new KioskService(dataService);
            _ceoDashboardSvc = new Services.CEODashboardService(_dataService, _kioskSvc);
            btnUpdateKiosk.Click += btnUpdateKiosk_Click;

            _leaderboardChart = new LiveCharts.WinForms.CartesianChart
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                DisableAnimations = true,
                LegendLocation = LegendLocation.None
            };
            GraphforDashboard.Controls.Add(_leaderboardChart);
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

        private void FormCEO1_Load(object sender, EventArgs e)
        {
            formSize = this.ClientSize;
            ShowPanel(panelCEODashboard);
            SetActiveButton(btnCEODashboard);
            lblTitle.Text = "Dashboard";
            label28.Text = "Last Login: " + (_admin.LastLogin != DateTime.MinValue ? _admin.LastLogin.ToString("MMM d, yyyy h:mm tt") : "Never");

            _dataService.RefreshTransactionsAndSessions();

            LoadDashboardMetrics();
            LoadLeaderboardChart();
            InitializeAdminContextMenu();
            LoadKiosksGrid();
            LoadAdminsGrid();
            LoadAdminKioskDropdown();
            SearchKioskbyIDorName.TextChanged += SearchKioskbyIDorName_TextChanged;
            txtSearchAdmin.TextChanged += txtSearchAdmin_TextChanged;
            allAdminCRUDdatagridview.ContextMenuStrip = adminContextMenu;
            SearchKioskbyIDorName.PlaceholderText = "Search by ID or Name...";
            SearchKioskbyIDorName.Font = new Font("Segoe UI", 9.5f);

            InitializeAnalyticsCharts();

            InitializeAnalyticsRefreshTimer();
        }

        private void FormCEO1_Resize(object sender, EventArgs e)
        {
            AdjustForm();
        }

        private void InitializeAnalyticsRefreshTimer()
        {
            _analyticsRefreshTimer = new System.Windows.Forms.Timer();
            _analyticsRefreshTimer.Interval = 5000;
            _analyticsRefreshTimer.Tick += (s, args) =>
            {
                try
                {
                    _dataService.RefreshTransactionsAndSessions();

                    if (panelCEODashboard.Visible)
                    {
                        LoadDashboardMetrics();
                        LoadLeaderboardChart();
                    }

                    if (panelAnalytics.Visible)
                    {
                        RefreshAnalyticsCharts();
                    }
                }
                catch (Exception ex)
                {
                    AppLog.Error(ex, "Analytics refresh timer failed");
                }
            };
            _analyticsRefreshTimer.Start();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _analyticsRefreshTimer?.Stop();
            _analyticsRefreshTimer?.Dispose();
            base.OnFormClosing(e);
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

        private void ShowPanel(Panel panelToShow)
        {
            panelCEODashboard.Visible = false;
            panelKioskLocations.Visible = false;
            panelAdminAccounts.Visible = false;
            panelAnalytics.Visible = false;

            panelToShow.Visible = true;
            panelToShow.BringToFront();
        }

        private void SetActiveButton(Button clickedButton)
        {
            foreach (Button btn in panelMenu.Controls.OfType<Button>())
            {
                if (btn == iconButton6) continue;
                btn.BackColor = Color.FromArgb(13, 27, 75);
                btn.ForeColor = Color.FromArgb(245, 247, 250);
                btn.Font = new Font(btn.Font, FontStyle.Regular);
            }
            clickedButton.BackColor = Color.FromArgb(26, 47, 110);
            clickedButton.ForeColor = Color.White;
            clickedButton.Font = new Font(clickedButton.Font, FontStyle.Bold);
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
                panelMenu.Width = 251;
                pictureBox1.Visible = true;
                btnMenu.Dock = DockStyle.None;
                btnMenu.Location = new Point(191, 12);
                foreach (Button menuButton in panelMenu.Controls.OfType<Button>())
                {
                    menuButton.ImageAlign = ContentAlignment.MiddleLeft;
                    menuButton.Padding = new Padding(10, 0, 0, 0);
                }

                btnCEODashboard.Text = "     Dashboard";
                btnKioskLocations.Text = "     Kiosk Locations";
                btnAdminAccounts.Text = "     Admin Accounts";
                btnAnalytics.Text = "     Analytics";
                iconButton6.Text = "     Logout";
            }
        }

        private void btnMenu_Click(object sender, EventArgs e)
        {
            CollapseMenu();
        }

        private void btnCEODashboard_Click(object sender, EventArgs e)
        {
            lblTitle.Text = "Dashboard";
            ShowPanel(panelCEODashboard);
            SetActiveButton(btnCEODashboard);
            LoadDashboardMetrics();
            LoadLeaderboardChart();
        }

        private void btnAdminAccounts_Click(object sender, EventArgs e)
        {
            lblTitle.Text = "Admin Accounts";
            ShowPanel(panelAdminAccounts);
            SetActiveButton(btnAdminAccounts);
        }

        private void btnAnalytics_Click(object sender, EventArgs e)
        {
            lblTitle.Text = "Analytics";
            ShowPanel(panelAnalytics);
            SetActiveButton(btnAnalytics);

            InitializeAnalyticsCharts();

            InitializeAnalyticsFilters();
            RefreshAnalyticsCharts();
        }

        private void iconButton6_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("Log out of CEO Dashboard?", "Confirm Logout",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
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

        private void btnKioskLocations_Click(object sender, EventArgs e)
        {
            lblTitle.Text = "Kiosk Locations";
            ShowPanel(panelKioskLocations);
            SetActiveButton(btnKioskLocations);
            LoadKiosksGrid();
        }

        private void LoadKiosksGrid()
        {
            KioskDataGridView.Rows.Clear();
            KioskDataGridView.Columns.Clear();

            KioskDataGridView.Columns.Add("KioskID", "ID");
            KioskDataGridView.Columns["KioskID"].Visible = false;
            KioskDataGridView.Columns.Add("Name", "Kiosk Name");
            KioskDataGridView.Columns.Add("Location", "Location");
            KioskDataGridView.Columns.Add("Owner", "Owner");
            KioskDataGridView.Columns.Add("Contact", "Contact");
            KioskDataGridView.Columns.Add("Status", "Status");

            var btnCol = new DataGridViewButtonColumn
            {
                Name = "Action",
                HeaderText = "Action",
                UseColumnTextForButtonValue = false,
                FlatStyle = FlatStyle.Flat,
                Width = 120
            };
            KioskDataGridView.Columns.Add(btnCol);

            var kiosks = _kioskSvc.GetAllKiosks();
            foreach (var k in kiosks)
            {
                int row = KioskDataGridView.Rows.Add(
                    k.Id, k.KioskName, k.Location, k.OwnerName, k.ContactNumber,
                    k.IsActive ? "✅ Active" : "⛔ Inactive");

                KioskDataGridView.Rows[row].Tag = k;

                KioskDataGridView.Rows[row].Cells["Action"].Value = k.IsActive ? "🗑️ Deactivate" : "▶ Activate";

                if (!k.IsActive)
                {
                    KioskDataGridView.Rows[row].DefaultCellStyle.ForeColor = Color.Gray;
                    KioskDataGridView.Rows[row].DefaultCellStyle.BackColor = Color.FromArgb(248, 249, 250);
                }
            }

            ApplyModernGridStyle(KioskDataGridView);
        }

        private void KioskDataGridView_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (KioskDataGridView.Columns[e.ColumnIndex].Name != "Action") return;

            if (KioskDataGridView.Rows[e.RowIndex].Tag is Kiosk k)
            {
                string action = k.IsActive ? "deactivate" : "activate";
                if (MessageBox.Show($"Are you sure you want to {action} '{k.KioskName}'?",
                    "Confirm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                {
                    var res = _kioskSvc.SetKioskActive(k.Id, !k.IsActive);
                    if (res.Success)
                    {
                        LoadKiosksGrid();
                        LoadAdminKioskDropdown();
                        MessageBox.Show($"✅ Kiosk {action}d.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                        if (_loginForm != null)
                        {
                            _loginForm.RefreshLoginForms();
                        }
                    }
                    else
                    {
                        MessageBox.Show($"❌ {res.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void btnSaveKiosk_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtKioskName.Text.Trim()))
            {
                MessageBox.Show("⚠️ Kiosk Name is required.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtKioskName.Focus();
                return;
            }

            try
            {
                var newKiosk = new Kiosk
                {
                    CreatedDate = DateTime.Now,
                    KioskName = txtKioskName.Text.Trim(),
                    Location = txtLocation.Text.Trim(),
                    OwnerName = txtOwnerManager.Text.Trim(),
                    ContactNumber = txtContactNumber.Text.Trim(),
                    IsActive = chkActive.Checked,
                    Notes = txtNotes.Text.Trim()
                };

                var res = _kioskSvc.AddKiosk(newKiosk);

                if (res.Success)
                {
                    MessageBox.Show($"✅ '{newKiosk.KioskName}' added successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadKiosksGrid();
                    LoadAdminKioskDropdown();
                    ClearKioskForm();

                    if (_loginForm != null)
                    {
                        _loginForm.RefreshLoginForms();
                    }
                }
                else
                {
                    MessageBox.Show($"❌ {res.Message}", "Save Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Unexpected Error: {ex.Message}", "Critical Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                try { AppLog.Error(ex, "btnSaveKiosk_Click failed"); } catch { }
            }
        }

        private void ClearKioskForm()
        {
            txtKioskName.Clear();
            txtLocation.Clear();
            txtOwnerManager.Clear();
            txtContactNumber.Clear();
            chkActive.Checked = true;
            txtNotes.Clear();

            _selectedKiosk = null;
            btnSaveKiosk.Enabled = true;
            btnUpdateKiosk.Enabled = false;
        }

        private void Clear_Click(object sender, EventArgs e)
        {
            ClearKioskForm();
        }

        private void ShowKioskSummary(Kiosk k, bool isNew)
        {
            string msg = $"🏢 {k.KioskName}\n" +
                         $"📍 {k.Location}\n" +
                         $"👤 {k.OwnerName}\n" +
                         $"📞 {k.ContactNumber}\n" +
                         $"📊 Status: {(k.IsActive ? "✅ Active" : "⛔ Inactive")}\n\n" +
                         $"💾 Saved: {DateTime.Now:MMM d, yyyy h:mm tt}";

            MessageBox.Show(msg, isNew ? "✅ Kiosk Added" : "✅ Kiosk Updated",
                           MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void EditKiosk(int kioskId)
        {
            var kiosk = _kioskSvc.GetKioskById(kioskId);
            if (kiosk == null)
            {
                MessageBox.Show("Kiosk not found.", "Error",
                               MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var form = new FormKioskManagement(kiosk);

            if (form.ShowDialog(this) == DialogResult.OK)
            {
                var result = _kioskSvc.UpdateKiosk(form.Kiosk);

                if (result.Success)
                {
                    LoadKiosksGrid();
                    MessageBox.Show("✅ Kiosk updated!", "Success",
                                   MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show($"❌ {result.Message}", "Error",
                                   MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void btnUpdateKiosk_Click(object sender, EventArgs e)
        {
            if (_selectedKiosk == null)
            {
                MessageBox.Show("⚠️ Please select a kiosk from the grid first.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(txtKioskName.Text.Trim()))
            {
                MessageBox.Show("⚠️ Kiosk Name is required.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtKioskName.Focus();
                return;
            }

            try
            {
                _selectedKiosk.KioskName = txtKioskName.Text.Trim();
                _selectedKiosk.Location = txtLocation.Text.Trim();
                _selectedKiosk.OwnerName = txtOwnerManager.Text.Trim();
                _selectedKiosk.ContactNumber = txtContactNumber.Text.Trim();
                _selectedKiosk.IsActive = chkActive.Checked;
                _selectedKiosk.Notes = txtNotes.Text.Trim();

                var res = _kioskSvc.UpdateKiosk(_selectedKiosk);

                if (res.Success)
                {
                    MessageBox.Show($"✅ '{_selectedKiosk.KioskName}' updated successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadKiosksGrid();
                    ClearKioskForm();

                    if (_loginForm != null)
                    {
                        _loginForm.RefreshLoginForms();
                    }
                }
                else
                {
                    MessageBox.Show($"❌ Database Error: {res.Message}", "Update Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Unexpected Error: {ex.Message}", "Critical Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DeleteKiosk(int kioskId)
        {
            var kiosk = _kioskSvc.GetKioskById(kioskId);
            if (kiosk == null) return;

            var result = MessageBox.Show(
                $"Deactivate '{kiosk.KioskName}'?\n\nIt will be hidden from new customer sign-ups but retained in records.",
                "Confirm Deactivation", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (result == DialogResult.Yes)
            {
                try
                {
                    var (success, msg) = _kioskSvc.DeleteKiosk(kioskId);
                    if (success)
                    {
                        LoadKiosksGrid();
                        MessageBox.Show("Kiosk deactivated.", "Success",
                                       MessageBoxButtons.OK, MessageBoxIcon.Information);

                        if (_loginForm != null)
                        {
                            _loginForm.RefreshLoginForms();
                        }
                    }
                    else
                    {
                        MessageBox.Show($"Failed to deactivate: {msg}", "Error",
                                       MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Failed to deactivate: {ex.Message}", "Error",
                                   MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void KioskDataGridView_SelectionChanged(object sender, EventArgs e)
        {
            if (KioskDataGridView.CurrentRow?.Tag is Kiosk k)
            {
                _selectedKiosk = k;
                txtKioskName.Text = k.KioskName;
                txtLocation.Text = k.Location;
                txtOwnerManager.Text = k.OwnerName;
                txtContactNumber.Text = k.ContactNumber;
                chkActive.Checked = k.IsActive;
                txtNotes.Text = k.Notes;

                btnUpdateKiosk.Enabled = true;
                btnSaveKiosk.Enabled = false;
            }
            else
            {
                _selectedKiosk = null;
                ClearKioskForm();
            }
        }

        private void SearchKioskbyIDorName_TextChanged(object sender, EventArgs e)
        {
            string term = SearchKioskbyIDorName.Text.Trim().ToLower();

            foreach (DataGridViewRow row in KioskDataGridView.Rows)
            {
                if (row.IsNewRow) continue;

                string name = row.Cells["Name"].Value?.ToString()?.ToLower() ?? "";
                string id = row.Cells["KioskID"].Value?.ToString() ?? "";
                string loc = row.Cells["Location"].Value?.ToString()?.ToLower() ?? "";

                if (string.IsNullOrEmpty(term))
                {
                    row.Visible = true;
                }
                else
                {
                    row.Visible = name.Contains(term) || id.Contains(term) || loc.Contains(term);
                }
            }
        }

        private void ExporttoCSV_Click(object sender, EventArgs e)
        {
            try
            {
                if (KioskDataGridView.Rows.Count == 0)
                {
                    MessageBox.Show("No kiosks to export.", "Export",
                                   MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                using var sfd = new SaveFileDialog
                {
                    Filter = "CSV Files|*.csv",
                    Title = "Export Kiosk Data",
                    FileName = $"Kiosks_{DateTime.Now:yyyyMMdd_HHmmss}.csv"
                };
                if (sfd.ShowDialog() != DialogResult.OK) return;

                using var writer = new System.IO.StreamWriter(sfd.FileName, false, new UTF8Encoding(true));
                writer.WriteLine("ID,Kiosk Name,Location,Owner,Contact,Email,Status");

                foreach (DataGridViewRow row in KioskDataGridView.Rows)
                {
                    if (row.IsNewRow || !row.Visible) continue;
                    writer.WriteLine(
                        $"{row.Cells["KioskID"].Value}," +
                        $"{EscapeCsv(row.Cells["KioskName"].Value)}," +
                        $"{EscapeCsv(row.Cells["Location"].Value)}," +
                        $"{EscapeCsv(row.Cells["OwnerName"].Value)}," +
                        $"{EscapeCsv(row.Cells["ContactNumber"].Value)}," +
                        $"{EscapeCsv(row.Cells["Email"].Value)}," +
                        $"{EscapeCsv(row.Cells["Status"].Value)}");
                }
                MessageBox.Show("Export complete!", "Success",
                               MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Export failed: {ex.Message}", "Error",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string EscapeCsv(object value)
        {
            string v = value?.ToString() ?? "";
            return v.Contains(',') || v.Contains('"') ? $"\"{v.Replace("\"", "\"\"")}\"" : v;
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
            grid.DefaultCellStyle.Font = new Font("Segoe UI", 9.5f);
            grid.DefaultCellStyle.Padding = new Padding(6);

            grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grid.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(13, 27, 75);
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI SemiBold", 10f);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(6);
            grid.ColumnHeadersHeight = 42;

            grid.EnableHeadersVisualStyles = false;
            grid.RowHeadersVisible = false;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.ReadOnly = true;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowTemplate.Height = 38;
        }

        #region Dashboard Metrics & Charts

        private void LoadDashboardMetrics()
        {
            try
            {
                var metrics = _ceoDashboardSvc.GetMetrics();

                lblTotalUsersValue.Text = metrics.TotalUsers.ToString("N0");
                lblActiveSessionsValue.Text = metrics.ActiveSessions.ToString();
                lblTotalRevenueValue.Text = $"₱{metrics.TotalRevenue:N2}";
                lblTotalKiosksValue.Text = metrics.TotalKiosks.ToString();
                lblleadingkioskvaluestring.Text = metrics.LeadingKioskName;
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "LoadDashboardMetrics failed");
            }
        }

        private void LoadLeaderboardChart()
        {
            try
            {
                _leaderboardChart.Series = new SeriesCollection();
                _leaderboardChart.AxisX.Clear();
                _leaderboardChart.AxisY.Clear();

                var stats = _ceoDashboardSvc.GetLeaderboard(topN: 10);

                if (!stats.Any())
                {
                    _leaderboardChart.Series.Clear();
                    return;
                }

                var colors = new[]
                {
                    Color.Gold,
                    Color.FromArgb(37, 99, 235),
                    Color.FromArgb(16, 185, 129),
                    Color.FromArgb(139, 92, 246),
                    Color.FromArgb(245, 158, 11),
                    Color.FromArgb(244, 63, 94),
                    Color.FromArgb(20, 184, 166),
                    Color.FromArgb(99, 102, 241),
                    Color.FromArgb(236, 72, 153),
                    Color.FromArgb(34, 197, 94)
                };

                for (int i = 0; i < stats.Count; i++)
                {
                    var s = stats[i];
                    var c = colors[i];
                    var series = new ColumnSeries
                    {
                        Title = s.KioskName,
                        Values = new ChartValues<double> { (double)s.Revenue },
                        Fill = new SolidColorBrush(MediaColor.FromRgb(c.R, c.G, c.B)),
                        StrokeThickness = 0,
                        MaxColumnWidth = 40,
                        DataLabels = false
                    };
                    _leaderboardChart.Series.Add(series);
                }

                _leaderboardChart.AxisX.Add(new Axis
                {
                    Labels = stats.Select(s => Truncate(s.KioskName, 10)).ToList(),
                    Separator = new Separator { IsEnabled = false },
                    Foreground = new SolidColorBrush(MediaColor.FromRgb(100, 116, 139)),
                    FontSize = 9,
                    LabelsRotation = 0
                });

                _leaderboardChart.AxisY.Add(new Axis
                {
                    LabelFormatter = v => $"₱{v:N0}",
                    Separator = new Separator
                    {
                        Stroke = new SolidColorBrush(MediaColor.FromRgb(241, 245, 249)),
                        StrokeThickness = 1
                    },
                    Foreground = new SolidColorBrush(MediaColor.FromRgb(100, 116, 139)),
                    FontSize = 9,
                    MinValue = 0
                });
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "LoadLeaderboardChart failed");
            }
        }

        private string Truncate(string text, int max)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= max) return text;
            return text.Substring(0, max) + "…";
        }

        #endregion

        #region Admin Account Management

        private ContextMenuStrip adminContextMenu;

        private void InitializeAdminContextMenu()
        {
            adminContextMenu = new ContextMenuStrip();

            var editItem = new ToolStripMenuItem("✏️ Edit Kiosk Assignment");
            editItem.Click += AdminContextMenu_EditAssignment_Click;
            adminContextMenu.Items.Add(editItem);
            adminContextMenu.Items.Add(new ToolStripSeparator());

            var resetItem = new ToolStripMenuItem("🔑 Reset Password");
            resetItem.Click += AdminContextMenu_ResetPassword_Click;
            adminContextMenu.Items.Add(resetItem);

            allAdminCRUDdatagridview.ContextMenuStrip = adminContextMenu;
        }

        private void AdminContextMenu_EditAssignment_Click(object sender, EventArgs e)
        {
            if (allAdminCRUDdatagridview.CurrentRow?.Tag is not KioskAdminInfo admin) return;
            if (admin.IsCEO)
            {
                MessageBox.Show("⚠️ CEO assignment cannot be changed from this panel.", "Protected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var form = new Form()
            {
                Text = $"Edit Assignment: {admin.Username}",
                Size = new Size(360, 180),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MaximizeBox = false,
                MinimizeBox = false
            };

            var lbl = new Label { Text = "Assign to Kiosk:", Left = 15, Top = 15, AutoSize = true, Font = new Font("Segoe UI", 9F, FontStyle.Bold) };

            var cbx = new ComboBox
            {
                Left = 15,
                Top = 40,
                Width = 310,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 10F)
            };

            cbx.Items.Add(new Kiosk { Id = 0, KioskName = "👑 CEO (All Kiosks)" });
            var kiosks = _kioskSvc.GetAllKiosks();
            foreach (var k in kiosks)
            {
                var displayKiosk = new Kiosk
                {
                    Id = k.Id,
                    KioskName = k.IsActive ? k.KioskName : $"{k.KioskName} (Inactive)",
                    Location = k.Location,
                    OwnerName = k.OwnerName,
                    ContactNumber = k.ContactNumber,
                    IsActive = k.IsActive,
                    Notes = k.Notes,
                    CreatedDate = k.CreatedDate
                };
                cbx.Items.Add(displayKiosk);
            }
            cbx.DisplayMember = "KioskName";

            bool found = false;
            foreach (Kiosk k in cbx.Items)
            {
                if (k.Id == admin.KioskId) { cbx.SelectedItem = k; found = true; break; }
            }
            if (!found && admin.KioskId == null) cbx.SelectedIndex = 0;

            var btnSave = new Button { Text = "Save", Left = 170, Top = 90, Width = 80, DialogResult = DialogResult.OK };
            var btnCancel = new Button { Text = "Cancel", Left = 260, Top = 90, Width = 80, DialogResult = DialogResult.Cancel };

            form.Controls.AddRange(new Control[] { lbl, cbx, btnSave, btnCancel });
            form.AcceptButton = btnSave;
            form.CancelButton = btnCancel;

            if (form.ShowDialog(this) == DialogResult.OK)
            {
                var selected = cbx.SelectedItem as Kiosk;
                int? kioskId = (selected?.Id == 0) ? null : selected?.Id;
                bool isCEO = kioskId == null;

                var res = _kioskSvc.UpdateAdminAssignment(admin.Id, kioskId, isCEO);
                if (res.Success)
                {
                    LoadAdminsGrid();
                    MessageBox.Show($"✅ '{admin.Username}' successfully assigned to '{selected?.KioskName}'.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    MessageBox.Show($"❌ {res.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void LoadAdminKioskDropdown()
        {
            cbxAdminKiosk.Items.Clear();
            cbxAdminKiosk.Items.Add(new Kiosk { Id = 0, KioskName = "👑 CEO (All Kiosks)" });

            var kiosks = _kioskSvc.GetAllKiosks().ToList();

            foreach (var k in kiosks)
            {
                var displayKiosk = new Kiosk
                {
                    Id = k.Id,
                    KioskName = k.IsActive ? k.KioskName : $"{k.KioskName} (Inactive)",
                    Location = k.Location,
                    OwnerName = k.OwnerName,
                    ContactNumber = k.ContactNumber,
                    IsActive = k.IsActive,
                    Notes = k.Notes,
                    CreatedDate = k.CreatedDate
                };
                cbxAdminKiosk.Items.Add(displayKiosk);
            }

            cbxAdminKiosk.DisplayMember = "KioskName";

            if (cbxAdminKiosk.Items.Count > 1)
                cbxAdminKiosk.SelectedIndex = 1;
            else
                cbxAdminKiosk.SelectedIndex = 0;
        }

        private void LoadAdminsGrid()
        {
            allAdminCRUDdatagridview.Rows.Clear();
            allAdminCRUDdatagridview.Columns.Clear();

            allAdminCRUDdatagridview.Columns.Add("AdminID", "ID");
            allAdminCRUDdatagridview.Columns["AdminID"].Visible = false;

            allAdminCRUDdatagridview.Columns.Add("Username", "Username");
            allAdminCRUDdatagridview.Columns.Add("Kiosk", "Assigned Kiosk");
            allAdminCRUDdatagridview.Columns.Add("Role", "Role");
            allAdminCRUDdatagridview.Columns.Add("LastLogin", "Last Login");

            var btnCol = new DataGridViewButtonColumn
            {
                Name = "Action",
                HeaderText = "Action",
                Text = "🗑️ Delete",
                UseColumnTextForButtonValue = true,
                FlatStyle = FlatStyle.Flat,
                Width = 100
            };
            allAdminCRUDdatagridview.Columns.Add(btnCol);

            var admins = _kioskSvc.GetAllAdmins();
            var kiosks = _kioskSvc.GetAllKiosks();

            foreach (var a in admins)
            {
                string kioskName = (a.KioskId == null || a.KioskId == 0)
                    ? "👑 CEO (All Kiosks)"
                    : kiosks.FirstOrDefault(k => k.Id == a.KioskId)?.KioskName ?? "Unassigned";

                string role = a.IsCEO ? "👑 CEO" : "🔑 Kiosk Admin";
                string lastLogin = a.LastLogin != DateTime.MinValue ? a.LastLogin.ToString("MMM d, yyyy") : "Never";

                int row = allAdminCRUDdatagridview.Rows.Add(a.Id, a.Username, kioskName, role, lastLogin);
                allAdminCRUDdatagridview.Rows[row].Tag = a;

                if (a.IsCEO)
                {
                    allAdminCRUDdatagridview.Rows[row].DefaultCellStyle.BackColor = Color.FromArgb(255, 248, 225);
                    allAdminCRUDdatagridview.Rows[row].DefaultCellStyle.ForeColor = Color.FromArgb(13, 27, 75);
                }
            }

            ApplyModernGridStyle(allAdminCRUDdatagridview);
        }

        private void ClearAdminForm()
        {
            _selectedAdminForEdit = null;

            tbxAdminName.Clear();
            tbxAdminName.ReadOnly = false;

            if (cbxAdminKiosk.Items.Count > 1)
                cbxAdminKiosk.SelectedIndex = 1;
            else if (cbxAdminKiosk.Items.Count > 0)
                cbxAdminKiosk.SelectedIndex = 0;

            cbxAdminKiosk.Enabled = true;

            SaveAdmin.Enabled = true;
            btnUpdateAdmin.Enabled = false;
            ClearInputs.Enabled = true;

            SaveAdmin.Text = "Save";
            btnUpdateAdmin.Text = "Update";
        }

        #endregion

        private void SaveAdmin_Click(object sender, EventArgs e)
        {
            try
            {
                string username = tbxAdminName.Text.Trim();
                if (string.IsNullOrWhiteSpace(username))
                {
                    MessageBox.Show("⚠️ Username cannot be empty.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    tbxAdminName.Focus(); return;
                }

                if (_kioskSvc.GetAllAdmins().Any(a => a.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
                {
                    MessageBox.Show("⚠️ An admin with this username already exists.", "Duplicate Username", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    tbxAdminName.Focus(); return;
                }

                var selectedKiosk = cbxAdminKiosk.SelectedItem as Kiosk;
                if (selectedKiosk == null || selectedKiosk.Id == 0)
                {
                    MessageBox.Show("⚠️ Please select a valid kiosk. CEO accounts cannot be created here.", "Invalid Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    cbxAdminKiosk.Focus(); return;
                }

                string password = PromptForPassword($"Create Password for: {username}");
                if (string.IsNullOrWhiteSpace(password)) return;

                var res = _kioskSvc.AddAdmin(username, password, selectedKiosk.Id, false);
                if (res.Success)
                {
                    MessageBox.Show($"✅ Admin '{username}' created successfully!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadAdminsGrid();
                    LoadAdminKioskDropdown();
                    ClearAdminForm();

                    if (_loginForm != null)
                    {
                        _loginForm.RefreshLoginForms();
                    }
                }
                else
                {
                    MessageBox.Show($"❌ Database Error: {res.Message}", "Save Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Save failed: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                try { AppLog.Error(ex, "SaveAdmin_Click exception"); } catch { }
            }
        }

        private void btnUpdateAdmin_Click(object sender, EventArgs e)
        {
            try
            {
                if (_selectedAdminForEdit == null)
                {
                    MessageBox.Show("⚠️ No admin selected for update.", "Validation Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                if (_selectedAdminForEdit.IsCEO)
                {
                    MessageBox.Show("⚠️ CEO accounts cannot be modified from this panel.", "Protected Account", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var selectedKiosk = cbxAdminKiosk.SelectedItem as Kiosk;
                if (selectedKiosk == null || selectedKiosk.Id == 0)
                {
                    MessageBox.Show("⚠️ Please select a valid kiosk for this admin.", "Invalid Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    cbxAdminKiosk.Focus(); return;
                }

                var confirm = MessageBox.Show(
                    $"Update assignment for '{_selectedAdminForEdit.Username}' to '{selectedKiosk.KioskName}'?",
                    "Confirm Update", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (confirm != DialogResult.Yes) return;

                var res = _kioskSvc.UpdateAdminAssignment(_selectedAdminForEdit.Id, selectedKiosk.Id, false);
                if (res.Success)
                {
                    MessageBox.Show("✅ Admin assignment updated successfully.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadAdminsGrid();
                    LoadAdminKioskDropdown();
                    ClearAdminForm();

                    if (_loginForm != null)
                    {
                        _loginForm.RefreshLoginForms();
                    }
                }
                else
                {
                    MessageBox.Show($"❌ Database Error: {res.Message}", "Update Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"❌ Unexpected System Error: {ex.Message}", "Critical Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                try { AppLog.Error(ex, "btnUpdateAdmin_Click failed"); } catch { }
            }
        }

        private void ClearInputs_Click(object sender, EventArgs e) => ClearAdminForm();

        private KioskAdminInfo _selectedAdminForEdit = null;

        private void allAdminCRUDdatagridview_SelectionChanged(object sender, EventArgs e)
        {
            if (allAdminCRUDdatagridview.CurrentRow?.Tag is KioskAdminInfo admin)
            {
                _selectedAdminForEdit = admin;
                tbxAdminName.Text = admin.Username;
                tbxAdminName.ReadOnly = true;

                cbxAdminKiosk.SelectedIndex = 0;
                foreach (Kiosk k in cbxAdminKiosk.Items)
                {
                    if (k.Id == admin.KioskId) { cbxAdminKiosk.SelectedItem = k; break; }
                }

                if (admin.IsCEO)
                {
                    cbxAdminKiosk.Enabled = false;
                    btnUpdateAdmin.Enabled = false;
                    SaveAdmin.Enabled = false;
                    MessageBox.Show("⚠️ CEO account selected. Assignment cannot be modified from this panel.",
                        "Protected Account", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    cbxAdminKiosk.Enabled = true;
                    btnUpdateAdmin.Enabled = true;
                    SaveAdmin.Enabled = false;
                }
            }
            else
            {
                _selectedAdminForEdit = null;
                ClearAdminForm();
            }
        }

        private void txtSearchAdmin_TextChanged(object sender, EventArgs e)
        {
            string term = txtSearchAdmin.Text.Trim().ToLower();

            allAdminCRUDdatagridview.SuspendLayout();

            foreach (DataGridViewRow row in allAdminCRUDdatagridview.Rows)
            {
                if (row.IsNewRow) continue;

                string username = row.Cells["Username"].Value?.ToString()?.ToLower() ?? "";
                string kiosk = row.Cells["Kiosk"].Value?.ToString()?.ToLower() ?? "";
                string role = row.Cells["Role"].Value?.ToString()?.ToLower() ?? "";

                if (string.IsNullOrEmpty(term))
                {
                    row.Visible = true;
                }
                else
                {
                    row.Visible = username.Contains(term) ||
                                  kiosk.Contains(term) ||
                                  role.Contains(term);
                }
            }

            allAdminCRUDdatagridview.ResumeLayout();
        }

        private void allAdminCRUDdatagridview_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            if (allAdminCRUDdatagridview.Columns[e.ColumnIndex].Name != "Action") return;

            if (allAdminCRUDdatagridview.Rows[e.RowIndex].Tag is KioskAdminInfo admin)
            {
                if (admin.IsCEO)
                {
                    MessageBox.Show("⚠️ CEO account cannot be deleted from here.", "Protected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var res = MessageBox.Show($"Are you sure you want to delete admin '{admin.Username}'?\nThis action cannot be undone.",
                                          "Confirm Delete", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (res == DialogResult.Yes)
                {
                    var deleteRes = _kioskSvc.DeleteAdmin(admin.Id);
                    if (deleteRes.Success)
                    {
                        LoadAdminsGrid();
                        ClearAdminForm();
                        MessageBox.Show("✅ Admin deleted.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                    else
                    {
                        MessageBox.Show($"❌ {deleteRes.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private void AdminContextMenu_ResetPassword_Click(object sender, EventArgs e)
        {
            if (allAdminCRUDdatagridview.SelectedRows.Count == 0) return;
            var admin = allAdminCRUDdatagridview.SelectedRows[0].Tag as KioskAdminInfo;
            if (admin == null) return;

            if (admin.IsCEO)
            {
                MessageBox.Show("⚠️ CEO password cannot be reset from here.", "Protected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string newPass = PromptForPassword($"Reset Password for: {admin.Username}");
            if (string.IsNullOrWhiteSpace(newPass)) return;

            var res = _kioskSvc.ResetAdminPassword(admin.Id, newPass);
            if (res.Success)
            {
                MessageBox.Show($"✅ Password reset successfully for '{admin.Username}'.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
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

        #region Analytics Charts

        private void InitializeAnalyticsCharts()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"\n🔧 InitializeAnalyticsCharts called");

                if (_revenueOverTimeChart != null && top5popularpackages.Columns.Count > 0)
                {
                    System.Diagnostics.Debug.WriteLine($"   ⏭️ Charts already initialized, skipping...");
                    return;
                }

                _revenueOverTimeChart = new LiveCharts.WinForms.CartesianChart
                {
                    Dock = DockStyle.Fill,
                    BackColor = Color.White,
                    DisableAnimations = true,
                    LegendLocation = LegendLocation.None
                };
                PanelRevenueovertimegraph.Controls.Add(_revenueOverTimeChart);
                System.Diagnostics.Debug.WriteLine($"   ✅ Revenue chart initialized and added to PanelRevenueovertimegraph");

                top5popularpackages.AutoGenerateColumns = false;
                top5popularpackages.RowHeadersVisible = false;
                top5popularpackages.BackgroundColor = Color.White;
                top5popularpackages.BorderStyle = BorderStyle.None;
                top5popularpackages.AllowUserToAddRows = false;
                top5popularpackages.AllowUserToDeleteRows = false;
                top5popularpackages.ReadOnly = true;
                top5popularpackages.MultiSelect = false;
                top5popularpackages.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                top5popularpackages.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;

                if (top5popularpackages.Columns.Count == 0)
                {
                    var colPackage = new DataGridViewTextBoxColumn
                    {
                        Name = "PackageName",
                        HeaderText = "Package",
                        DataPropertyName = "PackageName",
                        Width = 220,
                        AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                        DefaultCellStyle = new DataGridViewCellStyle
                        {
                            Font = new Font("Segoe UI", 9.5f),
                            ForeColor = Color.FromArgb(13, 27, 75)
                        }
                    };
                    top5popularpackages.Columns.Add(colPackage);

                    var colCount = new DataGridViewTextBoxColumn
                    {
                        Name = "TransactionCount",
                        HeaderText = "Transactions",
                        DataPropertyName = "TransactionCount",
                        Width = 100,
                        DefaultCellStyle = new DataGridViewCellStyle
                        {
                            Alignment = DataGridViewContentAlignment.MiddleRight,
                            Font = new Font("Segoe UI", 9.5f),
                            ForeColor = Color.FromArgb(13, 27, 75)
                        }
                    };
                    top5popularpackages.Columns.Add(colCount);

                    var colRevenue = new DataGridViewTextBoxColumn
                    {
                        Name = "Revenue",
                        HeaderText = "Revenue",
                        DataPropertyName = "Revenue",
                        Width = 120,
                        DefaultCellStyle = new DataGridViewCellStyle
                        {
                            Alignment = DataGridViewContentAlignment.MiddleRight,
                            Format = "C0",
                            Font = new Font("Segoe UI", 9.5f),
                            ForeColor = Color.FromArgb(13, 27, 75)
                        }
                    };
                    top5popularpackages.Columns.Add(colRevenue);
                }

                top5popularpackages.EnableHeadersVisualStyles = false;
                top5popularpackages.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(240, 245, 249);
                top5popularpackages.ColumnHeadersDefaultCellStyle.ForeColor = Color.FromArgb(13, 27, 75);
                top5popularpackages.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
                top5popularpackages.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
                top5popularpackages.ColumnHeadersHeight = 32;
                top5popularpackages.RowTemplate.Height = 30;
                top5popularpackages.GridColor = Color.FromArgb(220, 220, 220);

                top5popularpackages.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(248, 249, 250);
                top5popularpackages.AlternatingRowsDefaultCellStyle.ForeColor = Color.FromArgb(13, 27, 75);
                top5popularpackages.CellBorderStyle = DataGridViewCellBorderStyle.SingleVertical;

                top5popularpackages.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 235, 250);
                top5popularpackages.DefaultCellStyle.SelectionForeColor = Color.FromArgb(13, 27, 75);

                System.Diagnostics.Debug.WriteLine($"   ✅ Analytics initialized successfully");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ InitializeAnalyticsCharts error: {ex.Message}\n{ex.StackTrace}");
                AppLog.Error(ex, "InitializeAnalyticsCharts failed");
            }
        }

        private void InitializeAnalyticsFilters()
        {
            try
            {
                DateFilter.Items.Clear();
                foreach (var option in KioskService.DateRangeOptions)
                {
                    DateFilter.Items.Add(option);
                }
                DateFilter.SelectedIndex = 3;
                DateFilter.SelectedIndexChanged += (s, e) => RefreshAnalyticsCharts();

                SelectKiosk.Items.Clear();
                SelectKiosk.Items.Add(new Kiosk { Id = 0, KioskName = "📊 All Kiosks" });
                var kiosks = _kioskSvc.GetActiveKiosks();
                foreach (var k in kiosks)
                {
                    SelectKiosk.Items.Add(k);
                }
                SelectKiosk.DisplayMember = "KioskName";
                SelectKiosk.SelectedIndex = 0;
                SelectKiosk.SelectedIndexChanged += (s, e) => RefreshAnalyticsCharts();
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "InitializeAnalyticsFilters failed");
            }
        }

        private void RefreshAnalyticsCharts()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"\n🔄 RefreshAnalyticsCharts called");

                string selectedDateRange = DateFilter.SelectedItem as string ?? "All Time";
                var selectedKiosk = SelectKiosk.SelectedItem as Kiosk;
                int kioskId = selectedKiosk?.Id ?? 0;

                System.Diagnostics.Debug.WriteLine($"   📅 Date Range: {selectedDateRange}");
                System.Diagnostics.Debug.WriteLine($"   🏢 Kiosk: {selectedKiosk?.KioskName} (ID={kioskId})");

                var (from, to) = KioskService.GetDateRange(selectedDateRange);
                System.Diagnostics.Debug.WriteLine($"   ⏰ From: {from}, To: {to}");

                System.Diagnostics.Debug.WriteLine($"   📊 Loading revenue chart...");
                LoadRevenueOverTimeChart(kioskId, from, to);

                System.Diagnostics.Debug.WriteLine($"   📦 Loading top 5 packages...");
                LoadTop5PopularPackages(kioskId, from, to);

                System.Diagnostics.Debug.WriteLine($"   📈 Updating summary labels...");
                UpdateSummaryLabels(kioskId, from, to);

                System.Diagnostics.Debug.WriteLine($"   ✅ RefreshAnalyticsCharts complete\n");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ RefreshAnalyticsCharts error: {ex.Message}");
                AppLog.Error(ex, "RefreshAnalyticsCharts failed");
                MessageBox.Show($"Failed to refresh analytics: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void LoadTop5PopularPackages(int kioskId, DateTime? from, DateTime? to)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"\n📦 LoadTop5PopularPackages called");

                var rawData = _kioskSvc.GetTop5PopularPackages(kioskId, from, to);

                var bindableData = rawData.Select(x => new
                {
                    PackageName = x.PackageName,
                    TransactionCount = x.TransactionCount,
                    Revenue = $"₱{x.Revenue:N0}"
                }).ToList();

                top5popularpackages.DataSource = null;
                top5popularpackages.DataSource = bindableData;

                System.Diagnostics.Debug.WriteLine($"📊 Top 5 packages loaded: {bindableData.Count} items");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ LoadTop5PopularPackages error: {ex.Message}");
                AppLog.Error(ex, "LoadTop5PopularPackages failed");
            }
        }

        private void UpdateSummaryLabels(int kioskId, DateTime? from, DateTime? to)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"\n📈 UpdateSummaryLabels called");

                var summary = _kioskSvc.GetAnalyticsSummary(kioskId, from, to);

                lbltransactions.Text = summary.TotalTransactions.ToString("N0");
                lblrevenue.Text = $"₱{summary.TotalRevenue:N0}";
                lblusers.Text = summary.TotalUsers.ToString("N0");

                System.Diagnostics.Debug.WriteLine($"   📊 Transactions: {summary.TotalTransactions:N0}");
                System.Diagnostics.Debug.WriteLine($"   💰 Revenue: ₱{summary.TotalRevenue:N0}");
                System.Diagnostics.Debug.WriteLine($"   👥 Users: {summary.TotalUsers:N0}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ UpdateSummaryLabels error: {ex.Message}");
                AppLog.Error(ex, "UpdateSummaryLabels failed");
            }
        }

        private void LoadRevenueOverTimeChart(int kioskId, DateTime? from, DateTime? to)
        {
            try
            {
                _revenueOverTimeChart.Series = new SeriesCollection();
                _revenueOverTimeChart.AxisX.Clear();
                _revenueOverTimeChart.AxisY.Clear();

                var revenueTrend = _ceoDashboardSvc.GetRevenueTrend(kioskId, from, to);

                if (!revenueTrend.Any())
                {
                    _revenueOverTimeChart.Series.Clear();
                    return;
                }

                var series = new LineSeries
                {
                    Title = "Revenue",
                    Values = new ChartValues<double>(revenueTrend.Select(x => x.Revenue)),
                    Stroke = new SolidColorBrush(MediaColor.FromRgb(37, 99, 235)),
                    Fill = new SolidColorBrush(MediaColor.FromRgb(37, 99, 235)) { Opacity = 0.3 },
                    StrokeThickness = 3,
                    PointGeometry = DefaultGeometries.Circle,
                    PointGeometrySize = 6,
                    DataLabels = false
                };
                _revenueOverTimeChart.Series.Add(series);

                _revenueOverTimeChart.AxisX.Add(new Axis
                {
                    Labels = revenueTrend.Select(x => x.Label).ToList(),
                    Separator = new Separator { IsEnabled = false },
                    Foreground = new SolidColorBrush(MediaColor.FromRgb(100, 116, 139)),
                    FontSize = 9,
                    LabelsRotation = 0
                });

                _revenueOverTimeChart.AxisY.Add(new Axis
                {
                    LabelFormatter = v => $"₱{v:N0}",
                    Separator = new Separator
                    {
                        Stroke = new SolidColorBrush(MediaColor.FromRgb(241, 245, 249)),
                        StrokeThickness = 1
                    },
                    Foreground = new SolidColorBrush(MediaColor.FromRgb(100, 116, 139)),
                    FontSize = 9,
                    MinValue = 0
                });
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "LoadRevenueOverTimeChart failed");
            }
        }

        #endregion
    }
}
