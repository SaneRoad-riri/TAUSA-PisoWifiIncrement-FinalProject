using System;
using System.Collections.Generic;
using System.Linq;
using PisoWifiIncrement;

namespace PisoWifiIncrement.Services
{
    public class AdminDashboardService
    {
        private readonly DataService _dataService;
        private readonly KioskService _kioskSvc;

        public AdminDashboardService(DataService dataService, KioskService kioskSvc)
        {
            _dataService = dataService;
            _kioskSvc = kioskSvc;
        }

        public DashboardStats GetStats(int adminId)
        {
            var adminInfo = _kioskSvc.GetAdminInfo(adminId);
            if (adminInfo?.KioskId == null) return new DashboardStats();

            int targetKioskId = adminInfo.KioskId.Value;
            var allUsers = _dataService.GetAllUsers().ToList();
            var kioskUsers = allUsers.Where(u => u.KioskId == targetKioskId).ToList();
            var kioskUserIds = new HashSet<int>(kioskUsers.Select(u => u.Id));

            var activeSessions = _dataService.GetActiveSessions()
                .Where(s => kioskUserIds.Contains(s.UserId))
                .Count();

            var today = DateTime.Today;
            var todayRevenue = kioskUsers
                .SelectMany(u => u.Transactions)
                .Where(t => t.DateTime.Date == today)
                .Sum(t => t.Amount);

            return new DashboardStats
            {
                TotalUsers = kioskUsers.Count,
                ActiveSessions = activeSessions,
                TodayRevenue = todayRevenue,
                KioskName = adminInfo.KioskName ?? ""
            };
        }

        public List<User> GetKioskUsers(int adminId)
        {
            var adminInfo = _kioskSvc.GetAdminInfo(adminId);
            if (adminInfo?.KioskId == null) return new List<User>();
            return _dataService.GetAllUsers()
                .Where(u => u.KioskId == adminInfo.KioskId.Value)
                .ToList();
        }

        public List<TransactionRecord> GetTodayTransactions(int adminId)
        {
            var kioskUsers = GetKioskUsers(adminId);
            var today = DateTime.Today;
            return kioskUsers
                .SelectMany(u => u.Transactions
                    .Where(t => t.DateTime.Date == today)
                    .Select(t => new TransactionRecord
                    {
                        Username = u.Username,
                        PackageName = t.PackageName,
                        Amount = t.Amount,
                        DateTime = t.DateTime
                    }))
                .OrderByDescending(t => t.DateTime)
                .ToList();
        }

        public List<Session> GetActiveSessionsForKiosk(int adminId)
        {
            var adminInfo = _kioskSvc.GetAdminInfo(adminId);
            if (adminInfo?.KioskId == null) return new List<Session>();

            var kioskUserIds = new HashSet<int>(
                _dataService.GetAllUsers()
                    .Where(u => u.KioskId == adminInfo.KioskId.Value)
                    .Select(u => u.Id));

            return _dataService.GetActiveSessions()
                .Where(s => kioskUserIds.Contains(s.UserId))
                .ToList();
        }
    }
}
