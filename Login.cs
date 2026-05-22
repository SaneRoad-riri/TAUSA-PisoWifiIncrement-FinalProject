using System;
using System.Linq;
using System.Windows.Forms;

namespace PisoWifiIncrement
{
    public partial class Login : Form
    {
        private readonly DataService _dataService;
        public static Login? CurrentLoginForm { get; private set; }
        public Login()
        {
            InitializeComponent();
            CurrentLoginForm = this;
            this.FormClosed += (s, e) => CurrentLoginForm = null;
            _dataService = new DataService();
        }
        private void LoadKiosks()
        {
            var kioskSvc = new KioskService(_dataService);
            var kiosks = kioskSvc.GetAllKiosks();

            if (!kiosks.Any())
            {
                var defaultKiosk = new Kiosk { KioskName = "Main Kiosk", IsActive = true };
                var (success, msg) = kioskSvc.AddKiosk(defaultKiosk);
                if (success) 
                {
                    kiosks = kioskSvc.GetAllKiosks();
                }
            }

            cbxKioskSelector.Items.Clear();
            foreach (var k in kiosks)
            {
                string displayName = k.IsActive ? k.KioskName : $"{k.KioskName} (Inactive)";
                cbxKioskSelector.Items.Add(new KioskDisplayItem { Kiosk = k, DisplayName = displayName });
            }
            if (kiosks.Any()) cbxKioskSelector.SelectedIndex = 0;

            cbxSignUpKioskSelector.Items.Clear();
            foreach (var k in kiosks)
            {
                string displayName = k.IsActive ? k.KioskName : $"{k.KioskName} (Inactive)";
                cbxSignUpKioskSelector.Items.Add(new KioskDisplayItem { Kiosk = k, DisplayName = displayName });
            }
            if (kiosks.Any()) cbxSignUpKioskSelector.SelectedIndex = 0;
        }

        private class KioskDisplayItem
        {
            public Kiosk Kiosk { get; set; }
            public string DisplayName { get; set; }
            public override string ToString() => DisplayName;
        }

        private void Login_Load(object sender, EventArgs e)
        {
            ShowLoginView();
            SetupPasswordMasking();
            this.AcceptButton = btnLogin;
            LoadKiosks();

            if (_dataService.LastLoadFromDatabaseError != null)
            {
                var msg =
                    "Database failed to load.\n\n" +
                    "Please make sure your Access database file exists and is accessible.\n\n" +
                    "A detailed error log was written to:\n" +
                    AppLog.LogFilePath;

                MessageBox.Show(msg, "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);

                btnLogin.Enabled = false;
                btnLoginasAdmin.Enabled = false;
                btnSignUp.Enabled = false;
            }
        }

        private void SetupPasswordMasking()
        {
            tbxLoginPassword.PasswordChar = '*';
            tbxSignUpPassword.PasswordChar = '*';
            tbxSignUpConfirmPassword.PasswordChar = '*';
            tbxAdminPassword.PasswordChar = '*';

            cbxLoginShowPassword.CheckedChanged += (s, e) => tbxLoginPassword.PasswordChar = cbxLoginShowPassword.Checked ? '\0' : '*';
            cbxSignUpShowPassword.CheckedChanged += (s, e) =>
            {
                var mask = cbxSignUpShowPassword.Checked ? '\0' : '*';
                tbxSignUpPassword.PasswordChar = mask;
                tbxSignUpConfirmPassword.PasswordChar = mask;
            };
            cbxAdminShowPassword.CheckedChanged += (s, e) => tbxAdminPassword.PasswordChar = cbxAdminShowPassword.Checked ? '\0' : '*';
        }

        private void ShowLoginView()
        {
            _dataService.RefreshUsers();
            _dataService.RefreshTransactionsAndSessions();

            pnlLoginDetails.Visible = true;
            pnlSignUpDetails.Visible = false;
            pnlAdminLoginDetails.Visible = false;
            pnlLoginFooter.Visible = true;
            pnlSignUpFooter.Visible = false;
            pnlAdminLoginFooter.Visible = false;
            label2.Text = "Welcome Back!";
            label1.Text = "Login to your account to get started.";
            this.AcceptButton = btnLogin;
        }

        private void ShowSignUpView()
        {
            pnlLoginDetails.Visible = false;
            pnlSignUpDetails.Visible = true;
            pnlAdminLoginDetails.Visible = false;
            pnlLoginFooter.Visible = false;
            pnlSignUpFooter.Visible = true;
            pnlAdminLoginFooter.Visible = false;
            label2.Text = "Create Account";
            label1.Text = "Fill in the details to join.";
            this.AcceptButton = btnSignUp;
        }

        private void ShowAdminView()
        {
            pnlLoginDetails.Visible = false;
            pnlSignUpDetails.Visible = false;
            pnlAdminLoginDetails.Visible = true;
            pnlLoginFooter.Visible = false;
            pnlSignUpFooter.Visible = false;
            pnlAdminLoginFooter.Visible = true;
            label2.Text = "Admin Access";
            label1.Text = "Authorize to manage the system.";
            this.AcceptButton = btnLoginasAdmin;
        }

        private void btnLogin_Click(object sender, EventArgs e)
        {
            if (cbxKioskSelector.SelectedItem is not KioskDisplayItem displayItem)
            {
                MessageBox.Show("Please select a kiosk.", "Validation Error",
                               MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedKiosk = displayItem.Kiosk;

            if (!selectedKiosk.IsActive)
            {
                MessageBox.Show($"This kiosk ({selectedKiosk.KioskName}) is currently deactivated and cannot be used.", 
                               "Kiosk Inactive", 
                               MessageBoxButtons.OK, 
                               MessageBoxIcon.Warning);
                return;
            }

            string username = tbxLoginUsername.Text.Trim();
            string password = tbxLoginPassword.Text;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Please enter both username and password.", "Validation Error",
                               MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var (user, message) = _dataService.AuthenticateUser(username, password);

            if (user == null)
            {
                MessageBox.Show(message, "Login Failed",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (user.KioskId != selectedKiosk.Id)
            {
                string kioskName = GetKioskName(user.KioskId);
                MessageBox.Show($"This account belongs to a different kiosk. Please select '{kioskName}'.",
                               "Wrong Kiosk", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var dashboard = new CustomerDashboard(user, _dataService, selectedKiosk);
            dashboard.Show();

            tbxLoginUsername.Text = "";
            tbxLoginPassword.Text = "";
            tbxLoginUsername.Focus();
        }

        private string GetKioskName(int kioskId)
        {
            var kiosk = cbxKioskSelector.Items.Cast<Kiosk>().FirstOrDefault(k => k.Id == kioskId);
            return kiosk?.KioskName ?? $"Kiosk #{kioskId}";
        }

        public void RefreshLoginForms()
        {
            LoadKiosks();

            _dataService.RefreshUsers();
            _dataService.RefreshTransactionsAndSessions();

            MessageBox.Show("✅ Login form refreshed with latest data.", "Refresh Complete", 
                           MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void btnLoginSignUp_Click(object sender, EventArgs e)
        {
            ShowSignUpView();
        }

        private void linkLoginAsAdmin_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            ShowAdminView();
        }

        private void btnLoginasAdmin_Click(object sender, EventArgs e)
        {
            string username = tbxAdminUsername.Text.Trim();
            string password = tbxAdminPassword.Text;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Please enter admin credentials.", "Validation Error",
                               MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var (admin, msg) = _dataService.AuthenticateAdmin(username, password);

            if (admin != null)
            {
                // 1. Create KioskService to check the database flags
                var kioskSvc = new KioskService(_dataService);
                var adminInfo = kioskSvc.GetAdminInfo(admin.Id);

                // 2. Route based on IsCEO flag
                if (adminInfo?.IsCEO == true)
                {
                    // CEO gets the full Dashboard (FormCEO1) - pass Login reference for sync
                    new FormCEO1(admin, _dataService, this).Show();
                }
                else
                {
                    // Kiosk Admin gets the filtered view (FormAdmin)
                    new FormAdmin(admin, _dataService).Show();
                }

                tbxAdminUsername.Text = "";
                tbxAdminPassword.Text = "";
                tbxAdminUsername.Focus();
            }
            else
            {
                MessageBox.Show(msg, "Access Denied", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSignUp_Click(object sender, EventArgs e)
        {
            string username = tbxSignUpUsername.Text.Trim();
            string password = tbxSignUpPassword.Text;
            string confirm = tbxSignUpConfirmPassword.Text;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("Please fill in all fields.", "Validation Error",
                               MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (password != confirm)
            {
                MessageBox.Show("Passwords do not match.", "Validation Error",
                               MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var errors = Person.ValidateCredentials(username, password);
            if (errors.Any())
            {
                MessageBox.Show(string.Join("\n", errors), "Invalid Input",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (_dataService.UserExists(username))
            {
                MessageBox.Show("Username already exists. Please choose another.", "Registration Failed",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (cbxSignUpKioskSelector.SelectedItem is not KioskDisplayItem displayItem)
            {
                MessageBox.Show("Please select a kiosk.", "Validation Error",
                               MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var selectedKiosk = displayItem.Kiosk;

            if (!selectedKiosk.IsActive)
            {
                MessageBox.Show($"This kiosk ({selectedKiosk.KioskName}) is currently deactivated and cannot be used.", 
                               "Kiosk Inactive", 
                               MessageBoxButtons.OK, 
                               MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var newUser = new User(username, password);
                var (success, msg) = _dataService.AddUser(newUser, selectedKiosk.Id);

                if (success)
                {
                    MessageBox.Show(
                        "✅ Account created successfully!\n\nPlease login with your new credentials.",
                        "Registration Successful",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information
                    );

                    tbxSignUpUsername.Text = "";
                    tbxSignUpPassword.Text = "";
                    tbxSignUpConfirmPassword.Text = "";

                    ShowLoginView();
                }
                else
                {
                    MessageBox.Show(msg, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Registration failed: {ex.Message}", "Error",
                               MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void linkSignUpGoBack_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            ShowLoginView();
        }

        private void linkAdminGoBack_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            ShowLoginView();
        }
    }
}