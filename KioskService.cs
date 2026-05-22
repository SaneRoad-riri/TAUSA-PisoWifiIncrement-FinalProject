using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.Linq;
using System.Text;

namespace PisoWifiIncrement
{
    public class KioskService
    {
        private readonly DataService _dataService;

        public static event Action? ReportsChanged;

        public KioskService(DataService dataService)
        {
            _dataService = dataService;
        }

        public Kiosk? GetKioskById(int id) =>
        GetAllKiosks().FirstOrDefault(k => k.Id == id);

        public (bool Success, string Message) DeleteKiosk(int kioskId) =>
        SetKioskActive(kioskId, false);

        public (bool Success, string Message) ResetUserPassword(string username, string newPassword)
        {
            if (newPassword.Length < 8)
                return (false, "Password must be at least 8 characters.");

            string hash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();
                using var cmd = new OleDbCommand("UPDATE Users SET PasswordHash=? WHERE Username=?", conn);
                cmd.Parameters.AddWithValue("?", hash);
                cmd.Parameters.AddWithValue("?", username);

                int rows = cmd.ExecuteNonQuery();
                if (rows > 0) return (true, "User password reset successfully.");
                else return (false, "User not found.");
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "ResetUserPassword failed");
                return (false, $"Database error: {ex.Message}");
            }
        }
        public static string[] DateRangeOptions => new[]
        {
            "All Time", "Today", "This Week", "This Month", "Last Month",
            "Last 3 Months", "Last 6 Months", "Last 1 Year", "Last 2 Years", "Last 3 Years", "Last 5 Years"
        };

        public static (DateTime? From, DateTime? To) GetDateRange(string option)
        {
            var now = DateTime.Now;
            var today = now.Date;
            switch (option)
            {
                case "Today": return (today, now);
                case "This Week":
                    return (today.AddDays(-(int)today.DayOfWeek), now);
                case "This Month": return (new DateTime(now.Year, now.Month, 1), now);
                case "Last Month":
                    var lm = now.AddMonths(-1);
                    var lmStart = new DateTime(lm.Year, lm.Month, 1);
                    return (lmStart, lmStart.AddMonths(1).AddSeconds(-1));
                case "Last 3 Months": return (now.AddMonths(-3), now);
                 case "Last 6 Months": return (now.AddMonths(-6), now);
                case "Last 1 Year": return (now.AddYears(-1), now);
                case "Last 2 Years": return (now.AddYears(-2), now);
                case "Last 3 Years": return (now.AddYears(-3), now);
                case "Last 5 Years": return (now.AddYears(-5), now);
                default: return (null, null);
            }
        }

        public List<Kiosk> GetAllKiosks()
        {
            var list = new List<Kiosk>();
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();
                using var cmd = new OleDbCommand("SELECT * FROM Kiosks ORDER BY KioskName", conn);
                using var r = cmd.ExecuteReader();
                while (r.Read()) list.Add(MapKiosk(r));
            }
            catch (Exception ex) { AppLog.Error(ex, "GetAllKiosks failed"); }
            return list;
        }

        public List<Kiosk> GetActiveKiosks() =>
            GetAllKiosks().Where(k => k.IsActive).ToList();

        public (bool Success, string Message) AddKiosk(Kiosk k)
        {
            if (string.IsNullOrWhiteSpace(k.KioskName))
                return (false, "Kiosk name is required.");
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();
                using var cmd = new OleDbCommand(
                    "INSERT INTO Kiosks (KioskName,Location,OwnerName,ContactNumber,Email,CreatedDate,IsActive,Notes)" +
                    " VALUES (?,?,?,?,?,?,?,?)", conn);
                cmd.Parameters.AddWithValue("?", k.KioskName.Trim());
                cmd.Parameters.AddWithValue("?", k.Location.Trim());
                cmd.Parameters.AddWithValue("?", k.OwnerName.Trim());
                cmd.Parameters.AddWithValue("?", k.ContactNumber.Trim());
                cmd.Parameters.AddWithValue("?", k.Email.Trim());
                cmd.Parameters.AddWithValue("?", k.CreatedDate.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("?", k.IsActive);
                cmd.Parameters.AddWithValue("?", k.Notes.Trim());
                cmd.ExecuteNonQuery();
                cmd.CommandText = "SELECT @@IDENTITY";
                k.Id = Convert.ToInt32(cmd.ExecuteScalar());
                return (true, "Kiosk added.");
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "AddKiosk failed");
                return (false, $"Database error: {ex.Message}");
            }
        }

        public (bool Success, string Message) UpdateKiosk(Kiosk k)
        {
            if (string.IsNullOrWhiteSpace(k.KioskName))
                return (false, "Kiosk name is required.");
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();
                using var cmd = new OleDbCommand(
                    "UPDATE Kiosks SET KioskName=?,Location=?,OwnerName=?,ContactNumber=?," +
                    "Email=?,IsActive=?,Notes=? WHERE KioskID=?", conn);
                cmd.Parameters.AddWithValue("?", k.KioskName.Trim());
                cmd.Parameters.AddWithValue("?", k.Location.Trim());
                cmd.Parameters.AddWithValue("?", k.OwnerName.Trim());
                cmd.Parameters.AddWithValue("?", k.ContactNumber.Trim());
                cmd.Parameters.AddWithValue("?", k.Email.Trim());
                cmd.Parameters.AddWithValue("?", k.IsActive);
                cmd.Parameters.AddWithValue("?", k.Notes.Trim());
                cmd.Parameters.AddWithValue("?", k.Id);
                cmd.ExecuteNonQuery();
                return (true, "Kiosk updated.");
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "UpdateKiosk failed");
                return (false, $"Database error: {ex.Message}");
            }
        }

        public (bool Success, string Message) SetKioskActive(int kioskId, bool active)
        {
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();
                using var cmd = new OleDbCommand("UPDATE Kiosks SET IsActive=? WHERE KioskID=?", conn);
                cmd.Parameters.AddWithValue("?", active);
                cmd.Parameters.AddWithValue("?", kioskId);
                cmd.ExecuteNonQuery();
                return (true, active ? "Kiosk activated." : "Kiosk deactivated.");
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "SetKioskActive failed");
                return (false, $"Database error: {ex.Message}");
            }
        }

        public KioskAdminInfo? GetAdminInfo(int adminId)
        {
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();
                using var cmd = new OleDbCommand(
                    "SELECT a.AdminID, a.Username, a.PasswordHash, a.KioskID, a.IsCEO, a.LastLogin, " +
                    "IIF(a.KioskID IS NULL,'',k.KioskName) AS KioskName " +
                    "FROM Admins a LEFT JOIN Kiosks k ON a.KioskID=k.KioskID " +
                    "WHERE a.AdminID=?", conn);
                cmd.Parameters.AddWithValue("?", adminId);
                using var r = cmd.ExecuteReader();
                if (r.Read()) return MapAdminInfo(r);
            }
            catch (Exception ex) { AppLog.Error(ex, "GetAdminInfo failed"); }
            return null;
        }

        public List<KioskAdminInfo> GetAllAdmins()
        {
            var list = new List<KioskAdminInfo>();
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();
                using var cmd = new OleDbCommand(
                    "SELECT a.AdminID, a.Username, a.PasswordHash, a.KioskID, a.IsCEO, a.LastLogin, " +
                    "IIF(a.KioskID IS NULL,'',k.KioskName) AS KioskName " +
                    "FROM Admins a LEFT JOIN Kiosks k ON a.KioskID=k.KioskID " +
                    "ORDER BY a.IsCEO DESC, a.Username", conn);
                using var r = cmd.ExecuteReader();
                while (r.Read()) list.Add(MapAdminInfo(r));
            }
            catch (Exception ex) { AppLog.Error(ex, "GetAllAdmins failed"); }
            return list;
        }

        public (bool Success, string Message) AddAdmin(string username, string password, int? kioskId, bool isCEO)
        {
            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
                return (false, "Username and password are required.");

            var errors = Person.ValidateCredentials(username, password);
            if (errors.Any()) return (false, string.Join("\n", errors));

            string normalized = Person.NormalizeUsername(username);
            string hash = BCrypt.Net.BCrypt.HashPassword(password);

            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();

                using (var check = new OleDbCommand("SELECT COUNT(*) FROM Admins WHERE Username=?", conn))
                {
                    check.Parameters.AddWithValue("?", normalized);
                    if ((int)check.ExecuteScalar() > 0)
                        return (false, "Username already exists.");
                }

                using var cmd = new OleDbCommand(
                    "INSERT INTO Admins (Username,PasswordHash,LastLogin,KioskID,IsCEO) VALUES (?,?,?,?,?)", conn);
                cmd.Parameters.AddWithValue("?", normalized);
                cmd.Parameters.AddWithValue("?", hash);
                cmd.Parameters.AddWithValue("?", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("?", kioskId.HasValue ? (object)kioskId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("?", isCEO);
                cmd.ExecuteNonQuery();
                return (true, "Admin account created.");
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "AddAdmin failed");
                return (false, $"Database error: {ex.Message}");
            }
        }

        public (bool Success, string Message) UpdateAdminAssignment(int adminId, int? kioskId, bool isCEO)
        {
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();
                using var cmd = new OleDbCommand(
                    "UPDATE Admins SET KioskID=?,IsCEO=? WHERE AdminID=?", conn);
                cmd.Parameters.AddWithValue("?", kioskId.HasValue ? (object)kioskId.Value : DBNull.Value);
                cmd.Parameters.AddWithValue("?", isCEO);
                cmd.Parameters.AddWithValue("?", adminId);
                cmd.ExecuteNonQuery();
                return (true, "Admin assignment updated.");
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "UpdateAdminAssignment failed");
                return (false, $"Database error: {ex.Message}");
            }
        }

        public (bool Success, string Message) ResetAdminPassword(int adminId, string newPassword)
        {
            if (newPassword.Length < Constants.PASSWORD_MIN_LENGTH)
                return (false, $"Password must be at least {Constants.PASSWORD_MIN_LENGTH} characters.");
            if (newPassword.Length > Constants.PASSWORD_MAX_LENGTH)
                return (false, $"Password must not exceed {Constants.PASSWORD_MAX_LENGTH} characters.");

            string hash = BCrypt.Net.BCrypt.HashPassword(newPassword);
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();
                using var cmd = new OleDbCommand("UPDATE Admins SET PasswordHash=? WHERE AdminID=?", conn);
                cmd.Parameters.AddWithValue("?", hash);
                cmd.Parameters.AddWithValue("?", adminId);
                cmd.ExecuteNonQuery();
                return (true, "Password reset successfully.");
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "ResetAdminPassword failed");
                return (false, $"Database error: {ex.Message}");
            }
        }

        public (bool Success, string Message) DeleteAdmin(int adminId)
        {
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();
                using var cmd = new OleDbCommand("DELETE FROM Admins WHERE AdminID=?", conn);
                cmd.Parameters.AddWithValue("?", adminId);
                cmd.ExecuteNonQuery();
                return (true, "Admin deleted.");
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "DeleteAdmin failed");
                return (false, $"Database error: {ex.Message}");
            }
        }

        public List<KioskStats> GetAllKioskStats(DateTime? from, DateTime? to)
        {
            var result = new List<KioskStats>();
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();

                var kiosks = new Dictionary<int, KioskStats>();
                using (var cmd = new OleDbCommand(
                    "SELECT KioskID,KioskName,Location FROM Kiosks WHERE IsActive=True", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        int id = Convert.ToInt32(r["KioskID"]);
                        kiosks[id] = new KioskStats
                        {
                            KioskId = id,
                            KioskName = r["KioskName"].ToString() ?? "",
                            Location = r["Location"].ToString() ?? ""
                        };
                    }

                if (!kiosks.Any()) return result;

                using (var cmd = new OleDbCommand(
                    "SELECT KioskID, COUNT(*) AS N FROM Users WHERE KioskID IS NOT NULL GROUP BY KioskID", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                    {
                        int kid = Convert.ToInt32(r["KioskID"]);
                        if (kiosks.ContainsKey(kid))
                            kiosks[kid].TotalUsers = Convert.ToInt32(r["N"]);
                    }

                var userKioskMap = new Dictionary<int, int>();
                using (var cmd = new OleDbCommand(
                    "SELECT UserID, KioskID FROM Users WHERE KioskID IS NOT NULL", conn))
                using (var r = cmd.ExecuteReader())
                    while (r.Read())
                        userKioskMap[Convert.ToInt32(r["UserID"])] = Convert.ToInt32(r["KioskID"]);

                foreach (var s in _dataService.GetActiveSessions())
                    if (userKioskMap.TryGetValue(s.UserId, out int kid) && kiosks.ContainsKey(kid))
                        kiosks[kid].ActiveSessions++;

                string wherePart = "";
                var dateParams = new List<string>();
                if (from.HasValue) { wherePart += " AND t.TransactionDate >= ?"; dateParams.Add(from.Value.ToString("yyyy-MM-dd HH:mm:ss")); }
                if (to.HasValue) { wherePart += " AND t.TransactionDate <= ?"; dateParams.Add(to.Value.ToString("yyyy-MM-dd HH:mm:ss")); }

                string sql =
                    "SELECT u.KioskID, COUNT(*) AS TxCnt, SUM(t.Amount) AS Rev " +
                    "FROM Transactions t INNER JOIN Users u ON t.UserID=u.UserID " +
                    $"WHERE u.KioskID IS NOT NULL{wherePart} " +
                    "GROUP BY u.KioskID";

                using (var cmd = new OleDbCommand(sql, conn))
                {
                    foreach (var p in dateParams) cmd.Parameters.AddWithValue("?", p);
                    using var r = cmd.ExecuteReader();
                    while (r.Read())
                    {
                        int kid = Convert.ToInt32(r["KioskID"]);
                        if (!kiosks.ContainsKey(kid)) continue;
                        kiosks[kid].TransactionCount = Convert.ToInt32(r["TxCnt"]);
                        kiosks[kid].Revenue = r["Rev"] != DBNull.Value ? Convert.ToDecimal(r["Rev"]) : 0m;
                    }
                }

                result.AddRange(kiosks.Values.OrderBy(k => k.KioskName));
            }
            catch (Exception ex) { AppLog.Error(ex, "GetAllKioskStats failed"); }
            return result;
        }

        public List<(string Label, double Revenue)> GetKioskRevenueTrend(
            int kioskId, DateTime? from, DateTime? to)
        {
            var raw = new List<(DateTime Date, decimal Amount)>();
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();

                string wherePart = "WHERE u.KioskID=?";
                var ps = new List<object> { kioskId };
                if (from.HasValue) { wherePart += " AND t.TransactionDate >= ?"; ps.Add(from.Value.ToString("yyyy-MM-dd HH:mm:ss")); }
                if (to.HasValue) { wherePart += " AND t.TransactionDate <= ?"; ps.Add(to.Value.ToString("yyyy-MM-dd HH:mm:ss")); }

                using var cmd = new OleDbCommand(
                    $"SELECT t.TransactionDate, t.Amount FROM Transactions t " +
                    $"INNER JOIN Users u ON t.UserID=u.UserID {wherePart}", conn);
                foreach (var p in ps) cmd.Parameters.AddWithValue("?", p);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                    raw.Add((Convert.ToDateTime(r["TransactionDate"]), Convert.ToDecimal(r["Amount"])));
            }
            catch (Exception ex) { AppLog.Error(ex, "GetKioskRevenueTrend failed"); }

            if (!raw.Any()) return new List<(string, double)>();

            bool groupByDay = !from.HasValue || (to ?? DateTime.Now).Subtract(from.Value).TotalDays < 31;

            if (groupByDay)
                return raw
                    .GroupBy(x => x.Date.Date)
                    .OrderBy(g => g.Key)
                    .Select(g => (g.Key.ToString("MMM d"), (double)g.Sum(x => x.Amount)))
                    .ToList();
            else
            {
                static DateTime WeekStart(DateTime d) => d.AddDays(-(int)d.DayOfWeek).Date;
                return raw
                    .GroupBy(x => WeekStart(x.Date))
                    .OrderBy(g => g.Key)
                    .Select(g => (g.Key.ToString("MMM d"), (double)g.Sum(x => x.Amount)))
                    .ToList();
            }
        }

        public List<(string PackageName, int TransactionCount, decimal Revenue)> GetPackageDistribution(
            int kioskId, DateTime? from, DateTime? to)
        {
            var result = new List<(string, int, decimal)>();
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();

                StringBuilder sql = new StringBuilder();
                sql.Append("SELECT t.PackageName, COUNT(*) AS TxCount, SUM(t.Amount) AS TotalRev ");
                sql.Append("FROM Transactions t INNER JOIN Users u ON t.UserID=u.UserID ");
                sql.Append("WHERE u.KioskID=?");

                if (from.HasValue)
                    sql.Append(" AND t.TransactionDate >= ?");
                if (to.HasValue)
                    sql.Append(" AND t.TransactionDate <= ?");

                sql.Append(" GROUP BY t.PackageName ORDER BY TxCount DESC");

                var cmd = new OleDbCommand(sql.ToString(), conn);

                cmd.Parameters.AddWithValue("?", kioskId);

                if (from.HasValue)
                    cmd.Parameters.AddWithValue("?", from.Value.ToString("yyyy-MM-dd HH:mm:ss"));
                if (to.HasValue)
                    cmd.Parameters.AddWithValue("?", to.Value.ToString("yyyy-MM-dd HH:mm:ss"));

                System.Diagnostics.Debug.WriteLine($"🔍 GetPackageDistribution (kioskId={kioskId})");
                System.Diagnostics.Debug.WriteLine($"🔍 SQL: {cmd.CommandText}");
                System.Diagnostics.Debug.WriteLine($"🔍 Parameters: Count={cmd.Parameters.Count}");

                using var r = cmd.ExecuteReader();
                int count = 0;
                while (r.Read())
                {
                    string pkgName = r["PackageName"].ToString() ?? "Unknown";
                    int txCount = Convert.ToInt32(r["TxCount"]);
                    decimal totalRev = r["TotalRev"] != DBNull.Value ? Convert.ToDecimal(r["TotalRev"]) : 0m;
                    result.Add((pkgName, txCount, totalRev));
                    count++;
                    System.Diagnostics.Debug.WriteLine($"  ✅ {pkgName}: {txCount} tx, ₱{totalRev}");
                }
                System.Diagnostics.Debug.WriteLine($"📊 Found {count} packages");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Error: {ex.Message}");
                AppLog.Error(ex, "GetPackageDistribution failed");
            }
            return result;
        }

        public List<(string PackageName, int TransactionCount, decimal Revenue)> GetAllPackageDistribution(
            DateTime? from, DateTime? to)
        {
            var result = new List<(string, int, decimal)>();
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();

                StringBuilder sql = new StringBuilder();
                sql.Append("SELECT t.PackageName, COUNT(*) AS TxCount, SUM(t.Amount) AS TotalRev ");
                sql.Append("FROM Transactions t INNER JOIN Users u ON t.UserID=u.UserID ");
                sql.Append("WHERE u.KioskID IS NOT NULL");

                if (from.HasValue)
                    sql.Append(" AND t.TransactionDate >= ?");
                if (to.HasValue)
                    sql.Append(" AND t.TransactionDate <= ?");

                sql.Append(" GROUP BY t.PackageName ORDER BY TxCount DESC");

                var cmd = new OleDbCommand(sql.ToString(), conn);

                if (from.HasValue)
                    cmd.Parameters.AddWithValue("?", from.Value.ToString("yyyy-MM-dd HH:mm:ss"));
                if (to.HasValue)
                    cmd.Parameters.AddWithValue("?", to.Value.ToString("yyyy-MM-dd HH:mm:ss"));

                System.Diagnostics.Debug.WriteLine($"🔍 GetAllPackageDistribution SQL: {cmd.CommandText}");
                System.Diagnostics.Debug.WriteLine($"🔍 Parameters: Count={cmd.Parameters.Count}, Values: {string.Join(", ", cmd.Parameters.Cast<OleDbParameter>().Select(p => $"{p.Value}"))}");

                using var r = cmd.ExecuteReader();
                int count = 0;
                while (r.Read())
                {
                    string pkgName = r["PackageName"].ToString() ?? "Unknown";
                    int txCount = Convert.ToInt32(r["TxCount"]);
                    decimal totalRev = r["TotalRev"] != DBNull.Value ? Convert.ToDecimal(r["TotalRev"]) : 0m;
                    result.Add((pkgName, txCount, totalRev));
                    count++;
                    System.Diagnostics.Debug.WriteLine($"  ✅ {pkgName}: {txCount} tx, ₱{totalRev}");
                }
                System.Diagnostics.Debug.WriteLine($"📊 Found {count} packages");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Error: {ex.Message}");
                AppLog.Error(ex, "GetAllPackageDistribution failed");
            }
            return result;
        }

        public List<(string PackageName, int TransactionCount, decimal Revenue)> GetTop5PopularPackages(
    int kioskId, DateTime? from, DateTime? to)
        {
            var result = new List<(string, int, decimal)>();
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();

                StringBuilder sql = new StringBuilder();
                sql.Append("SELECT t.PackageName, COUNT(*) AS TxCount, SUM(t.Amount) AS TotalRev ");
                sql.Append("FROM Transactions t INNER JOIN Users u ON t.UserID=u.UserID ");

                if (kioskId > 0)
                    sql.Append("WHERE u.KioskID=?");
                else
                    sql.Append("WHERE u.KioskID IS NOT NULL");

                if (from.HasValue)
                    sql.Append(" AND t.TransactionDate >= ?");
                if (to.HasValue)
                    sql.Append(" AND t.TransactionDate <= ?");

                sql.Append(" GROUP BY t.PackageName ORDER BY COUNT(*) DESC");

                using var cmd = new OleDbCommand(sql.ToString(), conn);

                if (kioskId > 0)
                    cmd.Parameters.AddWithValue("?", kioskId);

                if (from.HasValue)
                    cmd.Parameters.AddWithValue("?", from.Value.ToString("yyyy-MM-dd HH:mm:ss"));
                if (to.HasValue)
                    cmd.Parameters.AddWithValue("?", to.Value.ToString("yyyy-MM-dd HH:mm:ss"));

                System.Diagnostics.Debug.WriteLine($"🔍 GetTop5PopularPackages SQL: {cmd.CommandText}");

                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    string pkgName = r["PackageName"].ToString() ?? "Unknown";
                    int txCount = Convert.ToInt32(r["TxCount"]);
                    decimal totalRev = r["TotalRev"] != DBNull.Value ? Convert.ToDecimal(r["TotalRev"]) : 0m;
                    result.Add((pkgName, txCount, totalRev));
                }

                System.Diagnostics.Debug.WriteLine($"📊 Successfully loaded ALL {result.Count} packages");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Error: {ex.Message}");
                AppLog.Error(ex, "GetTop5PopularPackages failed");
            }
            return result;
        }

        public (int TotalTransactions, decimal TotalRevenue, int TotalUsers) GetAnalyticsSummary(
            int kioskId, DateTime? from, DateTime? to)
        {
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();

                StringBuilder sql = new StringBuilder();
                sql.Append("SELECT COUNT(*) AS TxCount, SUM(t.Amount) AS TotalRev ");
                sql.Append("FROM Transactions t INNER JOIN Users u ON t.UserID=u.UserID ");

                if (kioskId > 0)
                    sql.Append("WHERE u.KioskID=?");
                else
                    sql.Append("WHERE u.KioskID IS NOT NULL");

                if (from.HasValue)
                    sql.Append(" AND t.TransactionDate >= ?");
                if (to.HasValue)
                    sql.Append(" AND t.TransactionDate <= ?");

                using var cmd = new OleDbCommand(sql.ToString(), conn);

                if (kioskId > 0)
                    cmd.Parameters.AddWithValue("?", kioskId);

                if (from.HasValue)
                    cmd.Parameters.AddWithValue("?", from.Value.ToString("yyyy-MM-dd HH:mm:ss"));
                if (to.HasValue)
                    cmd.Parameters.AddWithValue("?", to.Value.ToString("yyyy-MM-dd HH:mm:ss"));

                int txCount = 0;
                decimal totalRev = 0m;

                using (var r = cmd.ExecuteReader())
                {
                    if (r.Read())
                    {
                        txCount = Convert.ToInt32(r["TxCount"]);
                        totalRev = r["TotalRev"] != DBNull.Value ? Convert.ToDecimal(r["TotalRev"]) : 0m;
                    }
                }

                string userSql = kioskId > 0
                    ? "SELECT COUNT(*) FROM Users WHERE KioskID=?"
                    : "SELECT COUNT(*) FROM Users WHERE KioskID IS NOT NULL";

                using var userCmd = new OleDbCommand(userSql, conn);
                if (kioskId > 0)
                    userCmd.Parameters.AddWithValue("?", kioskId);

                int userCount = Convert.ToInt32(userCmd.ExecuteScalar());

                System.Diagnostics.Debug.WriteLine($"📈 Summary - Transactions: {txCount}, Revenue: {totalRev}, Users: {userCount}");
                return (txCount, totalRev, userCount);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Error: {ex.Message}");
                AppLog.Error(ex, "GetAnalyticsSummary failed");
                return (0, 0, 0);
            }
        }

        private static Kiosk MapKiosk(OleDbDataReader r) => new Kiosk
        {
            Id = Convert.ToInt32(r["KioskID"]),
            KioskName = r["KioskName"].ToString() ?? "",
            Location = r["Location"].ToString() ?? "",
            OwnerName = r["OwnerName"].ToString() ?? "",
            ContactNumber = r["ContactNumber"].ToString() ?? "",
            Email = r["Email"].ToString() ?? "",
            CreatedDate = r["CreatedDate"] != DBNull.Value ? Convert.ToDateTime(r["CreatedDate"]) : DateTime.Now,
             IsActive = r["IsActive"] != DBNull.Value && Convert.ToBoolean(r["IsActive"]),
            Notes = r["Notes"].ToString() ?? ""
        };

        private static KioskAdminInfo MapAdminInfo(OleDbDataReader r) => new KioskAdminInfo
        {
            Id = Convert.ToInt32(r["AdminID"]),
            Username = r["Username"].ToString() ?? "",
            PasswordHash = r["PasswordHash"].ToString() ?? "",
            KioskId = r["KioskID"] != DBNull.Value ? (int?)Convert.ToInt32(r["KioskID"]) : null,
            IsCEO = r["IsCEO"] != DBNull.Value && Convert.ToBoolean(r["IsCEO"]),
            LastLogin = r["LastLogin"] != DBNull.Value ? Convert.ToDateTime(r["LastLogin"]) : DateTime.MinValue,
            KioskName = r["KioskName"].ToString() ?? ""
        };

        public class ReportItem
        {
            public int ReportID { get; set; }
            public string Username { get; set; }
            public string Issue { get; set; }
            public DateTime ReportDate { get; set; }
            public string Status { get; set; }
        }

        public bool SubmitReport(int kioskId, string username, string issue)
        {
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();
                using var cmd = new OleDbCommand("INSERT INTO Reports (KioskID, Username, Issue, ReportDate, Status) VALUES (?, ?, ?, ?, ?)", conn);
                cmd.Parameters.AddWithValue("?", kioskId);
                cmd.Parameters.AddWithValue("?", username);
                cmd.Parameters.AddWithValue("?", issue);
                cmd.Parameters.AddWithValue("?", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("?", "Pending");
                cmd.ExecuteNonQuery();
                ReportsChanged?.Invoke();
                return true;
            }
            catch (Exception ex) { AppLog.Error(ex, "SubmitReport failed"); return false; }
        }

        public List<ReportItem> GetKioskReports(int kioskId)
        {
            var list = new List<ReportItem>();
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();
                using var cmd = new OleDbCommand("SELECT ReportID, Username, Issue, ReportDate, Status FROM Reports WHERE KioskID=? ORDER BY ReportDate DESC", conn);
                cmd.Parameters.AddWithValue("?", kioskId);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new ReportItem
                    {
                        ReportID = Convert.ToInt32(r["ReportID"]),
                        Username = r["Username"].ToString() ?? "",
                        Issue = r["Issue"].ToString() ?? "",
                        ReportDate = Convert.ToDateTime(r["ReportDate"]),
                        Status = r["Status"].ToString() ?? ""
                    });
                }
            }
            catch (Exception ex) { AppLog.Error(ex, "GetKioskReports failed"); }
            return list;
        }

        public List<ReportItem> GetUserReports(string username)
        {
            var list = new List<ReportItem>();
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();
                using var cmd = new OleDbCommand("SELECT ReportID, Username, Issue, ReportDate, Status FROM Reports WHERE Username=? ORDER BY ReportDate DESC", conn);
                cmd.Parameters.AddWithValue("?", username);
                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    list.Add(new ReportItem
                    {
                        ReportID = Convert.ToInt32(r["ReportID"]),
                        Username = r["Username"].ToString() ?? "",
                        Issue = r["Issue"].ToString() ?? "",
                        ReportDate = Convert.ToDateTime(r["ReportDate"]),
                        Status = r["Status"].ToString() ?? ""
                    });
                }
            }
            catch (Exception ex) { AppLog.Error(ex, "GetUserReports failed"); }
            return list;
        }

        public bool ResolveReport(int reportId)
        {
            try
            {
                using var conn = _dataService.GetConnection();
                conn.Open();
                using var cmd = new OleDbCommand("UPDATE Reports SET Status='Resolved' WHERE ReportID=?", conn);
                cmd.Parameters.AddWithValue("?", reportId);
                cmd.ExecuteNonQuery();
                ReportsChanged?.Invoke();
                return true;
            }
            catch (Exception ex) { AppLog.Error(ex, "ResolveReport failed"); return false; }
        }
    }
}