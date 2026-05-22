namespace PisoWifiIncrement.Services
{
    /// <summary>
    /// Simple DTO for analytics rows (no behavior).
    /// </summary>
    public class TransactionRecord
    {
        public string Username { get; set; } = "";
        public string PackageName { get; set; } = "";
        public decimal Amount { get; set; }
        public int Minutes { get; set; }
        public DateTime DateTime { get; set; }
    }

    /// <summary>
    /// Aggregate metric for a kiosk (admin view).
    /// </summary>
    public class DashboardStats
    {
        public int TotalUsers { get; set; }
        public int ActiveSessions { get; set; }
        public decimal TodayRevenue { get; set; }
        public string KioskName { get; set; } = "";
    }

    /// <summary>
    /// Grouped analytics result (by package or by day).
    /// </summary>
    public class AnalyticsGroup
    {
        public string PackageName { get; set; } = "";
        public decimal Revenue { get; set; }
        public int TransactionCount { get; set; }
    }
}
