using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace PisoWifiIncrement
{
    public partial class AdminDashboardControl : UserControl
    {
        private readonly Admin _currentAdmin;
        private readonly DataService _dataService;
        private readonly KioskService _kioskSvc;

        // Stats labels
        private Label label10, label22, label26;
        private Label label40, label39;

        // Grids
        private DataGridView dataGridView1;
        private DataGridView dataGridView2;
        private Label lblRecentTx, lblActiveSess;

        public AdminDashboardControl(Admin admin, DataService dataService)
        {
            _currentAdmin = admin;
            _dataService = dataService;
            _kioskSvc = new KioskService(dataService);
            InitializeComponent();
            LoadDashboardStats();
        }

        private void InitializeComponent()
        {
           
        }

        private void LoadDashboardStats()
        {
            var adminInfo = _kioskSvc.GetAdminInfo(_currentAdmin.Id);
            if (adminInfo?.KioskId == null) return;
            int targetKioskId = adminInfo.KioskId.Value;

            var kioskUsers = _dataService.GetAllUsers().Where(u => u.KioskId == targetKioskId).ToList();
            label10.Text = kioskUsers.Count.ToString("D3");

            var kioskUserIds = new HashSet<int>(kioskUsers.Select(u => u.Id));
            label22.Text = _dataService.GetActiveSessions()
                .Where(s => kioskUserIds.Contains(s.UserId))
                .Count()
                .ToString("D3");

            var today = DateTime.Today;
            var todaysRevenue = kioskUsers
                .SelectMany(u => u.Transactions)
                .Where(t => t.DateTime.Date == today)
                .Sum(t => t.Amount);
            label26.Text = $"₱{todaysRevenue:F2}";

            LoadTodayTransactions();
            LoadActiveUsersGrid();
        }

        private void LoadTodayTransactions() { /* TODO */ }
        private void LoadActiveUsersGrid() { /* TODO */ }
    }
}
