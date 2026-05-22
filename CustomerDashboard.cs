using System.Runtime.InteropServices;
using Timer = System.Windows.Forms.Timer;
namespace PisoWifiIncrement
{
    public partial class CustomerDashboard : Form
    {
        private int borderSize = 2;
        private Size formSize;
        private Button currentActiveButton = null!; 
        private readonly User _currentUser = null!; 
        private readonly DataService _dataService = null!; 
        private Session _activeSession = null!; 
        private Timer _sessionTimer = null!; 
        private readonly Kiosk _currentKiosk = null!; 

        public CustomerDashboard() 
        {
            InitializeComponent();
            this.Padding = new Padding(borderSize);
            this.BackColor = Color.FromArgb(214, 228, 247);
        }

        public CustomerDashboard(User user, DataService dataService, Kiosk kiosk) : this()
        {
            _currentUser = user;
            _dataService = dataService;
            _currentKiosk = kiosk;

    
            KioskService.ReportsChanged += OnReportsChanged;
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

        private void CustomerDashboard_Load(object sender, EventArgs e)
        {
            formSize = this.ClientSize;
            ShowPanel(panelDashboard);
            SetActiveButton(btnDashboard);
            lblTitle.Text = $"Dashboard - {_currentKiosk.KioskName}";

            dashboardBuyWifiShortcut.Click += dashboardBuyWifiShortcut_Click;
            label14.Click += dashboardBuyWifiShortcut_Click;
            label16.Click += dashboardBuyWifiShortcut_Click;
            iconPictureBox1.Click += dashboardBuyWifiShortcut_Click;

            panelEndSession.Click += panelEndSession_Click;
            label15.Click += panelEndSession_Click;
            label17.Click += panelEndSession_Click;
            iconPictureBox2.Click += panelEndSession_Click;


            dashboardBuyWifiShortcut.Cursor = Cursors.Hand;
            label14.Cursor = Cursors.Hand;
            label16.Cursor = Cursors.Hand;
            iconPictureBox1.Cursor = Cursors.Hand;

            panelEndSession.Cursor = Cursors.Hand;
            label15.Cursor = Cursors.Hand;
            label17.Cursor = Cursors.Hand;
            iconPictureBox2.Cursor = Cursors.Hand;

            LoadUserData();
            CheckActiveSession();
            StartSessionTimer();
        }

        private void LoadUserData()
        {
            label1.Text = $"Welcome Back, {_currentUser.Username}!";
            label8.Text = $"₱{_currentUser.GetTotalSpent():F2}";

            var lastTx = _currentUser.Transactions.OrderByDescending(t => t.DateTime).FirstOrDefault();
            if (lastTx != null)
            {
                var parts = lastTx.PackageName.Split('-');
                label10.Text = parts.Length > 0 ? parts[0].Trim() : lastTx.PackageName;
                label10.Font = new Font("Work Sans", 16F, FontStyle.Bold);

                label10.AutoSize = true;
                label10.Location = new Point((label10.Parent.Width - label10.PreferredWidth) / 2, 20);
            }
            else
            {
                label10.Text = "None";
                label10.Font = new Font("Work Sans", 16F, FontStyle.Bold);

                label10.AutoSize = true;
                label10.Location = new Point((label10.Parent.Width - label10.PreferredWidth) / 2, 20);
            }

            label10.BringToFront();

            label11.Text = "Last Package";
            label11.Location = new Point((label11.Parent.Width - label11.PreferredWidth) / 2, 68);

            label12.Text = _currentUser.Transactions.Count.ToString("D4");

            LoadTransactionHistory();
        }

        private void LoadTransactionHistory()
        {

            if (_currentUser.Transactions.Any())
            {
                var favorite = _currentUser.Transactions
                    .GroupBy(t => t.PackageName)
                    .OrderByDescending(g => g.Count())
                    .FirstOrDefault()?.Key ?? "None";

                var parts = favorite.Split('-');
                string shortName = parts.Length > 0 ? parts[0].Trim() : favorite;

                label56.Text = shortName;
                label56.Font = new Font("Work Sans", 14F, FontStyle.Bold);
                label56.Location = new Point((label56.Parent.Width - label56.PreferredWidth) / 2, 22);

                label57.Text = _currentUser.Transactions.Count.ToString();
                label57.Location = new Point((label57.Parent.Width - label57.PreferredWidth) / 2, 22);

                var spentThisMonth = _currentUser.Transactions
                    .Where(t => t.DateTime.Month == DateTime.Now.Month && t.DateTime.Year == DateTime.Now.Year)
                    .Sum(t => t.Amount);

                label58.Text = $"₱{spentThisMonth:F2}";
                label58.Location = new Point((label58.Parent.Width - label58.PreferredWidth) / 2, 22);
            }
            else
            {
                label56.Text = "None";
                label57.Text = "0";
                label58.Text = "₱0.00";

                label56.Location = new Point((label56.Parent.Width - label56.PreferredWidth) / 2, 22);
                label57.Location = new Point((label57.Parent.Width - label57.PreferredWidth) / 2, 22);
                label58.Location = new Point((label58.Parent.Width - label58.PreferredWidth) / 2, 22);
            }


            label59.Location = new Point((label59.Parent.Width - label59.PreferredWidth) / 2, 61);
            label60.Location = new Point((label60.Parent.Width - label60.PreferredWidth) / 2, 64);
            label61.Text = "Spent This Month";
            label61.Location = new Point((label61.Parent.Width - label61.PreferredWidth) / 2, 64);


            poisonDataGridView1.Rows.Clear();
            poisonDataGridView1.Columns.Clear();

            poisonDataGridView1.Columns.Add("Package", "Package");
            poisonDataGridView1.Columns.Add("Amount", "Amount");
            poisonDataGridView1.Columns.Add("Minutes", "Minutes");
            poisonDataGridView1.Columns.Add("Date", "Date");


            poisonDataGridView1.BackgroundColor = Color.White;
            poisonDataGridView1.BorderStyle = BorderStyle.None;
            poisonDataGridView1.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            poisonDataGridView1.DefaultCellStyle.SelectionBackColor = Color.FromArgb(214, 228, 247);
            poisonDataGridView1.DefaultCellStyle.SelectionForeColor = Color.FromArgb(13, 27, 75);
            poisonDataGridView1.DefaultCellStyle.BackColor = Color.White;
            poisonDataGridView1.DefaultCellStyle.ForeColor = Color.FromArgb(74, 85, 104);
            poisonDataGridView1.DefaultCellStyle.Font = new Font("Work Sans", 10F, FontStyle.Regular);
            poisonDataGridView1.DefaultCellStyle.Padding = new Padding(5);

            poisonDataGridView1.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            poisonDataGridView1.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(13, 27, 75);
            poisonDataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
            poisonDataGridView1.ColumnHeadersDefaultCellStyle.Font = new Font("Work Sans SemiBold", 10.5F, FontStyle.Bold);
            poisonDataGridView1.ColumnHeadersDefaultCellStyle.Padding = new Padding(5);
            poisonDataGridView1.ColumnHeadersHeight = 45;

            poisonDataGridView1.EnableHeadersVisualStyles = false;
            poisonDataGridView1.RowHeadersVisible = false;
            poisonDataGridView1.AllowUserToAddRows = false;
            poisonDataGridView1.AllowUserToDeleteRows = false;
            poisonDataGridView1.AllowUserToResizeRows = false;
            poisonDataGridView1.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            poisonDataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            poisonDataGridView1.RowTemplate.Height = 40;
            poisonDataGridView1.ReadOnly = true;


            foreach (var transaction in _currentUser.Transactions.OrderByDescending(t => t.DateTime).Take(10))
            {
                poisonDataGridView1.Rows.Add(
                    transaction.PackageName,
                    $"₱{transaction.Amount:F2}",
                    $"{transaction.Minutes} mins",
                    transaction.DateTime.ToString("yyyy-MM-dd hh:mm tt")
                );
            }
        }

        private void CheckActiveSession()
        {
            _activeSession = _dataService.GetActiveSession(_currentUser.Username);

            if (_activeSession != null)
            {
                label4.Text = $"{_activeSession.PackageName}";
                label5.Text = $"Expires at {_activeSession.EndTime:hh:mm tt}";
                label6.Text = "Active Session";

                TimeSpan timeLeftSpan = _activeSession.EndTime - DateTime.Now;
                countdowndashboard.Text = timeLeftSpan.TotalSeconds > 0
                    ? $"{(int)timeLeftSpan.TotalHours:D2}:{timeLeftSpan.Minutes:D2}:{timeLeftSpan.Seconds:D2}"
                    : "00:00:00";


                packagename.Text = _activeSession.PackageName;
                var package = _dataService.GetAllPackages().FirstOrDefault(p => p.Name == _activeSession.PackageName);
                amountpaid.Text = package != null ? $"₱{package.Price:F2}" : "-";
                datestarted.Text = _activeSession.StartTime.ToString("MMM dd, yyyy hh:mm tt");
                expirationdate.Text = _activeSession.EndTime.ToString("MMM dd, yyyy hh:mm tt");
                Status.Text = "Active";
                Status.ForeColor = Color.MediumSeaGreen;
            }
            else
            {
                label4.Text = "No active session";
                label5.Text = "-";
                label6.Text = "Status";
                countdowndashboard.Text = "00:00:00";

          
                packagename.Text = "-";
                amountpaid.Text = "-";
                datestarted.Text = "-";
                expirationdate.Text = "-";
                Status.Text = "Offline";
                Status.ForeColor = Color.IndianRed;
            }
        }

        private void StartSessionTimer()
        {
            _sessionTimer = new Timer();
            _sessionTimer.Interval = 1000;
            _sessionTimer.Tick += (s, e) => UpdateSessionDisplay();
            _sessionTimer.Start();
        }

        private void UpdateSessionDisplay()
        {
            try
            {
    
                var currentSession = _dataService.GetActiveSession(_currentUser.Username);


                if (currentSession != null && _activeSession != null && currentSession.Id == _activeSession.Id)
                {
    
                    label5.Text = $"Expires at {_activeSession.EndTime:hh:mm tt}";

                    TimeSpan timeLeftSpan = _activeSession.EndTime - DateTime.Now;
                    TimeSpan totalTimeSpan = _activeSession.EndTime - _activeSession.StartTime;

                    if (timeLeftSpan.TotalSeconds > 0)
                    {
                        string timeString = $"{(int)timeLeftSpan.TotalHours:D2}:{timeLeftSpan.Minutes:D2}:{timeLeftSpan.Seconds:D2}";

                   
                        if (countdowndashboard != null)
                            countdowndashboard.Text = timeString;

                        if (Timeleft != null)
                        {
                            Timeleft.Text = timeString;
                            Timeleft.ForeColor = Color.FromArgb(13, 27, 75);
                        }

   
                        if (progressbarforcountdown != null && totalTimeSpan.TotalSeconds > 0)
                        {
                            progressbarforcountdown.Maximum = 1000;
                            double percentage = (timeLeftSpan.TotalSeconds / totalTimeSpan.TotalSeconds) * 1000;
                            progressbarforcountdown.Value = Math.Max(0, Math.Min(1000, (int)percentage));
                        }
                    }
                    else
                    {

                        if (Timeleft != null) Timeleft.Text = "00:00:00";
                        if (countdowndashboard != null) countdowndashboard.Text = "00:00:00";
                        if (progressbarforcountdown != null) progressbarforcountdown.Value = 0;
                        CheckActiveSession();
                    }
                }
                else
                {

                    if (Timeleft != null) Timeleft.Text = "00:00:00";
                    if (countdowndashboard != null) countdowndashboard.Text = "00:00:00";
                    if (progressbarforcountdown != null) progressbarforcountdown.Value = 0;
                    CheckActiveSession();
                }
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "UpdateSessionDisplay failed");
            }
        }

        private void ShowPanel(Panel panelToShow)
        {
            panelDashboard.Visible = false;
            panelPackages.Visible = false;
            panelSession.Visible = false;
            panelHistory.Visible = false;
            panelReport.Visible = false;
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

        private void btnDashboard_Click(object sender, EventArgs e)
        {
            lblTitle.Text = $"Dashboard - {_currentKiosk.KioskName}";
            ShowPanel(panelDashboard);
            SetActiveButton(btnDashboard);
            LoadUserData();
        }

        private void btnPackages_Click(object sender, EventArgs e)
        {
            lblTitle.Text = $"My Packages - {_currentKiosk.KioskName}";
            ShowPanel(panelPackages);
            SetActiveButton(btnPackages);
        }

        private void btnSession_Click(object sender, EventArgs e)
        {
            lblTitle.Text = $"My Session - {_currentKiosk.KioskName}";
            ShowPanel(panelSession);
            SetActiveButton(btnSession);
            UpdateSessionDisplay();
        }

        private void btnHistory_Click(object sender, EventArgs e)
        {
            lblTitle.Text = $"My History - {_currentKiosk.KioskName}";
            ShowPanel(panelHistory);
            SetActiveButton(btnHistory);
            LoadTransactionHistory();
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
                    menuButton.Text = "   " + menuButton.Tag.ToString();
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
            formSize = this.ClientSize;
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
            _sessionTimer?.Stop();
            Application.Exit();
        }

        private void CustomerDashboard_Resize(object sender, EventArgs e)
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
                            if (clientPoint.X <= resizeAreaSize)
                                m.Result = (IntPtr)HTTOPLEFT;
                            else if (clientPoint.X < (this.Size.Width - resizeAreaSize))
                                m.Result = (IntPtr)HTTOP;
                            else
                                m.Result = (IntPtr)HTTOPRIGHT;
                        }
                        else if (clientPoint.Y <= (this.Size.Height - resizeAreaSize))
                        {
                            if (clientPoint.X <= resizeAreaSize)
                                m.Result = (IntPtr)HTLEFT;
                            else if (clientPoint.X > (this.Width - resizeAreaSize))
                                m.Result = (IntPtr)HTRIGHT;
                        }
                        else
                        {
                            if (clientPoint.X <= resizeAreaSize)
                                m.Result = (IntPtr)HTBOTTOMLEFT;
                            else if (clientPoint.X < (this.Size.Width - resizeAreaSize))
                                m.Result = (IntPtr)HTBOTTOM;
                            else
                                m.Result = (IntPtr)HTBOTTOMRIGHT;
                        }
                    }
                }
                return;
            }

            if (m.Msg == WM_NCCALCSIZE && m.WParam.ToInt32() == 1)
                return;

            if (m.Msg == WM_SYSCOMMAND)
            {
                int wParam = (m.WParam.ToInt32() & 0xFFF0);
                if (wParam == SC_MINIMIZE)
                    formSize = this.ClientSize;
                if (wParam == SC_RESTORE)
                    this.Size = formSize;
            }

            base.WndProc(ref m);
        }

        private void btnLogout_Click(object sender, EventArgs e)
        {
            _sessionTimer?.Stop();
            _sessionTimer?.Dispose();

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

        private void BuyPackage(WiFiPackage package)
        {
            if (_dataService.HasActiveSession(_currentUser.Username))
            {
                MessageBox.Show(
                    "You already have an active session. Please wait for it to expire or end it before purchasing another package.",
                    "Active Session Exists",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return;
            }

            DialogResult result = MessageBox.Show(
                $"Purchase {package.Name} for ₱{package.Price:F2}?\n\nDuration: {package.Minutes} minutes",
                "Confirm Purchase",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (result == DialogResult.Yes)
            {
                try
                {
                    var transaction = _dataService.CreateTransaction(package);
                    _dataService.AddTransactionToUser(_currentUser, transaction);
                    _activeSession = _dataService.CreateSession(_currentUser.Username, package.Name, package.Minutes);

                    MessageBox.Show(
                        $"✅ {package.Name} activated!\n\nWiFi access granted for {package.Minutes} minutes.\n\nEnjoy your connection!",
                        "Success",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );

                    LoadUserData();
                    CheckActiveSession();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        $"Purchase failed: {ex.Message}",
                        "Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error
                    );
                }
            }
        }

        private void btnBuyQB_Click(object sender, EventArgs e)
        {
            var package = _dataService.GetAllPackages().FirstOrDefault(p => p.Name.Contains("Quick Browse"));
            if (package != null) ShowPaymentDialog(package);
        }

        private void btnBuyS_Click(object sender, EventArgs e)
        {
            var package = _dataService.GetAllPackages().FirstOrDefault(p => p.Name.Contains("Standard"));
            if (package != null) ShowPaymentDialog(package);
        }

        private void btnBuyWD_Click(object sender, EventArgs e)
        {
            var package = _dataService.GetAllPackages().FirstOrDefault(p => p.Name.Contains("Work Day"));
            if (package != null) ShowPaymentDialog(package);
        }

        private void btnBuyE_Click(object sender, EventArgs e)
        {
            var package = _dataService.GetAllPackages().FirstOrDefault(p => p.Name.Contains("Extended"));
            if (package != null) ShowPaymentDialog(package);
        }

        private void btnBuyFD_Click(object sender, EventArgs e)
        {
            var package = _dataService.GetAllPackages().FirstOrDefault(p => p.Name.Contains("Full Day"));
            if (package != null) ShowPaymentDialog(package);
        }

        private void btnBuyW_Click(object sender, EventArgs e)
        {
            var package = _dataService.GetAllPackages().FirstOrDefault(p => p.Name.Contains("Weekend"));
            if (package != null) ShowPaymentDialog(package);
        }

        private void dashboardBuyWifiShortcut_Click(object sender, EventArgs e)
        {
            btnPackages_Click(sender, e);
        }

        private void panelEndSession_Click(object sender, EventArgs e)
        {
            if (_activeSession != null)
            {
                DialogResult result = MessageBox.Show(
                    "Are you sure you want to end your current session early?\nYou will lose any remaining time.",
                    "End Session",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning
                );

                if (result == DialogResult.Yes)
                {
                    _dataService.EndSession(_currentUser.Username);
                    _activeSession = null;
                    CheckActiveSession();
                    UpdateSessionDisplay();
                    MessageBox.Show("Session ended successfully.", "Session Ended", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            else
            {
                MessageBox.Show("You do not have an active session to end.", "No Active Session", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void panelDashboard_Paint(object sender, PaintEventArgs e)
        {
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            _sessionTimer?.Stop();
            _sessionTimer?.Dispose();
            KioskService.ReportsChanged -= OnReportsChanged;
            base.OnFormClosing(e);
        }

        private void OnReportsChanged()
        {
            // Refresh report grid if visible
            if (panelReport.Visible)
            {
                this.Invoke((MethodInvoker)delegate
                {
                    LoadMyReports();
                });
            }
        }

        private void ShowPaymentDialog(WiFiPackage package)
        {
            // Check if user already has an active session
            if (_dataService.HasActiveSession(_currentUser.Username))
            {
                var activeSession = _dataService.GetActiveSession(_currentUser.Username);
                MessageBox.Show(
                    $"You already have an active session.\n\n" +
                    $"Package: {activeSession?.PackageName}\n" +
                    $"Remaining Time: {activeSession?.GetRemainingMinutes()} minutes\n\n" +
                    $"Please wait for your current session to expire before purchasing another package.",
                    "Active Session Exists",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning
                );
                return; // Don't show PurchaseSimulation
            }

            // No active session, show payment dialog
            using (PurchaseSimulation paymentForm = new PurchaseSimulation(package.Name, $"{package.Minutes} minutes", package.Price))
            {
                paymentForm.StartPosition = FormStartPosition.CenterParent;
                DialogResult result = paymentForm.ShowDialog();

                if (result == DialogResult.OK)
                {
                    ProcessPayment(package);
                }
            }
        }
        private void ProcessPayment(WiFiPackage package)
        {
            try
            {
                var transaction = _dataService.CreateTransaction(package);
                _dataService.AddTransactionToUser(_currentUser, transaction);
                _activeSession = _dataService.CreateSession(_currentUser.Username, package.Name, package.Minutes);

                MessageBox.Show(
                    $"✅ {package.Name} activated!\n\nWiFi access granted for {package.Minutes} minutes.\n\nEnjoy your connection!",
                    "Success",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );

                LoadUserData();
                CheckActiveSession();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    $"Purchase failed: {ex.Message}",
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }

        private void btnReport_Click(object sender, EventArgs e)
        {
            lblTitle.Text = $"Reports - {_currentKiosk.KioskName}";
            ShowPanel(panelReport);
            SetActiveButton(btnReport);
            LoadMyReports(); // This calls the method we made earlier to populate the grid!
        }

        private void LoadMyReports()
        {
            var kioskSvc = new KioskService(_dataService);
            dgvReports.DataSource = kioskSvc.GetUserReports(_currentUser.Username);

            // Hide the ReportID column so it looks clean
            if (dgvReports.Columns["ReportID"] != null)
                dgvReports.Columns["ReportID"].Visible = false;
            ApplyModernGridStyle(dgvReports);
        }

        // 3. Submit Button Click: Sends the issue to the database
        private void btnSubmitIssue_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtIssue.Text))
            {
                MessageBox.Show("Please describe the issue.", "Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var kioskSvc = new KioskService(_dataService);
            if (kioskSvc.SubmitReport(_currentKiosk.Id, _currentUser.Username, txtIssue.Text.Trim()))
            {
                MessageBox.Show("✅ Report submitted! Speak to the admin or wait for it to be marked Resolved.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtIssue.Clear();
                LoadMyReports(); // Instantly refreshes the grid so they see their "Pending" report
            }
        }

        // Add this helper method!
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
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.RowTemplate.Height = 40;
            grid.ReadOnly = true;
        }


        private void dgvReports_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return; 

            // 1. Grab the data from the clicked row
            string issue = dgvReports.Rows[e.RowIndex].Cells["Issue"].Value?.ToString() ?? "";
            string status = dgvReports.Rows[e.RowIndex].Cells["Status"].Value?.ToString() ?? "";
            string date = dgvReports.Rows[e.RowIndex].Cells["ReportDate"].Value?.ToString() ?? "";


            using (Form detailsForm = new Form())
            {
                detailsForm.Text = "My Report Details";
                detailsForm.Size = new Size(400, 350);
                detailsForm.StartPosition = FormStartPosition.CenterParent;
                detailsForm.FormBorderStyle = FormBorderStyle.FixedDialog;
                detailsForm.MaximizeBox = false;
                detailsForm.MinimizeBox = false;
                detailsForm.BackColor = Color.FromArgb(245, 247, 250);


                Label lblHeader = new Label
                {
                    Text = $"Submitted on: {date}\nStatus: {status}",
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
                    Top = 75,
                    Width = 340,
                    Height = 160,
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
                    Left = 260,
                    Top = 250,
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


                detailsForm.ShowDialog();
            }
        }
    }
}
