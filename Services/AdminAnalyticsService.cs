using System;
using System.Collections.Generic;
using System.Linq;
using PisoWifiIncrement;

namespace PisoWifiIncrement.Services
{
    public class AdminAnalyticsService
    {
        private readonly DataService _dataService;
        private readonly KioskService _kioskSvc;

        public AdminAnalyticsService(DataService dataService, KioskService kioskSvc)
        {
            _dataService = dataService;
            _kioskSvc = kioskSvc;
        }

        public List<TransactionRecord> GetFilteredTransactions(int adminId, string period)
        {
            var (from, to) = KioskService.GetDateRange(period);
            var users = GetKioskUsers(adminId);

            var txs = users.SelectMany(u => u.Transactions
                .Select(t => new TransactionRecord
                {
                    Username = u.Username,
                    PackageName = t.PackageName,
                    Amount = t.Amount,
                    Minutes = t.Minutes,
                    DateTime = t.DateTime
                }));

            if (from.HasValue) txs = txs.Where(t => t.DateTime >= from.Value);
            if (to.HasValue) txs = txs.Where(t => t.DateTime <= to.Value);

            return txs.OrderByDescending(t => t.DateTime).ToList();
        }

        public decimal GetTotalRevenue(int adminId, string period)
        {
            var txs = GetFilteredTransactions(adminId, period);
            return txs.Sum(t => t.Amount);
        }

        public List<AnalyticsGroup> GetRevenueByPackage(int adminId, string period)
        {
            var txs = GetFilteredTransactions(adminId, period);
            return txs
                .GroupBy(t => t.PackageName)
                .Select(g => new AnalyticsGroup
                {
                    PackageName = g.Key,
                    Revenue = g.Sum(t => t.Amount),
                    TransactionCount = g.Count()
                })
                .OrderByDescending(g => g.Revenue)
                .ToList();
        }

        public List<AnalyticsGroup> GetRevenueByDay(int adminId, string period)
        {
            var txs = GetFilteredTransactions(adminId, period);
            return txs
                .GroupBy(t => t.DateTime.Date)
                .Select(g => new AnalyticsGroup
                {
                    PackageName = g.Key.ToString("MMM dd"),
                    Revenue = g.Sum(t => t.Amount),
                    TransactionCount = g.Count()
                })
                .OrderBy(g => g.PackageName)
                .ToList();
        }

        private List<User> GetKioskUsers(int adminId)
        {
            var adminInfo = _kioskSvc.GetAdminInfo(adminId);
            if (adminInfo?.KioskId == null) return new List<User>();

            int targetKioskId = adminInfo.KioskId.Value;
            return _dataService.GetAllUsers()
                .Where(u => u.KioskId == targetKioskId)
                .ToList();
        }
    }
}
