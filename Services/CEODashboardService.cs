using System;
using System.Collections.Generic;
using System.Linq;
using PisoWifiIncrement;

namespace PisoWifiIncrement.Services
{
    public class CEODashboardService
    {
        private readonly DataService _dataService;
        private readonly KioskService _kioskSvc;

        public CEODashboardService(DataService dataService, KioskService kioskSvc)
        {
            _dataService = dataService;
            _kioskSvc = kioskSvc;
        }

        public DashboardMetrics GetMetrics()
        {
            var allUsers = _dataService.GetAllUsers();
            var activeSessions = _dataService.GetActiveSessions();
            var allTimeStats = _kioskSvc.GetAllKioskStats(null, null);

            decimal totalRevenue = allTimeStats.Sum(s => s.Revenue);
            var leading = allTimeStats.OrderByDescending(s => s.Revenue).FirstOrDefault();

            return new DashboardMetrics
            {
                TotalUsers = allUsers.Count(),
                ActiveSessions = activeSessions.Count(),
                TotalRevenue = totalRevenue,
                TotalKiosks = allTimeStats.Count,
                LeadingKioskName = leading?.KioskName ?? "N/A"
            };
        }

        public List<KioskStats> GetLeaderboard(int topN = 10)
        {
            var stats = _kioskSvc.GetAllKioskStats(null, null)
                .OrderByDescending(s => s.Revenue)
                .Take(topN)
                .ToList();
            return stats;
        }

        /// <summary>
        /// Get revenue trend for a specific kiosk or all kiosks.
        /// Pass kioskId=0 for all kiosks combined.
        /// </summary>
        public List<(string Label, double Revenue)> GetRevenueTrend(int kioskId, DateTime? from, DateTime? to)
        {
            if (kioskId == 0)
            {
                // All kiosks: sum up all revenue trends
                var allKiosks = _kioskSvc.GetActiveKiosks();
                if (!allKiosks.Any()) return new List<(string, double)>();

                var allTrends = new Dictionary<string, double>();
                foreach (var k in allKiosks)
                {
                    var trend = _kioskSvc.GetKioskRevenueTrend(k.Id, from, to);
                    foreach (var (label, revenue) in trend)
                    {
                        if (allTrends.ContainsKey(label))
                            allTrends[label] += revenue;
                        else
                            allTrends[label] = revenue;
                    }
                }
                return allTrends.OrderBy(x => x.Key).Select(x => (x.Key, x.Value)).ToList();
            }
            else
            {
                return _kioskSvc.GetKioskRevenueTrend(kioskId, from, to);
            }
        }

        /// <summary>
        /// Get package distribution (what packages customers prefer).
        /// Pass kioskId=0 for all kiosks combined.
        /// </summary>
        public List<(string PackageName, int TransactionCount, decimal Revenue)> GetPackageDistribution(
            int kioskId, DateTime? from, DateTime? to)
        {
            if (kioskId == 0)
            {
                return _kioskSvc.GetAllPackageDistribution(from, to);
            }
            else
            {
                return _kioskSvc.GetPackageDistribution(kioskId, from, to);
            }
        }
    }

    public class DashboardMetrics
    {
        public int TotalUsers { get; set; }
        public int ActiveSessions { get; set; }
        public decimal TotalRevenue { get; set; }
        public int TotalKiosks { get; set; }
        public string LeadingKioskName { get; set; } = "";
    }
}
