using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Data.OleDb;
using System.IO;
using System.Text.RegularExpressions;
using BCrypt.Net;

namespace PisoWifiIncrement
{
    public interface IAuthenticatable
    {
        string Username { get; }
        bool Authenticate(string password);
        string GetRole();
    }

    public interface IDescribable
    {
        string GetDescription();
        string GetDetailedInfo();
    }

    public interface IValidatable
    {
        bool IsValid();
        IEnumerable<string> GetValidationErrors();
    }

    public static class Constants
    {
        public const string CANCEL_KEYWORD = "cancel";

        public const int USERNAME_MIN_LENGTH = 3;
        public const int USERNAME_MAX_LENGTH = 20;
        public const string USERNAME_PATTERN = @"^[a-zA-Z0-9]+$";

        public const int PASSWORD_MIN_LENGTH = 4;
        public const int PASSWORD_MAX_LENGTH = 30;
    }

    public abstract class Person : IAuthenticatable, IValidatable
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";

        private string _password = "";
        public string Password 
        { 
            get => _password;
            set 
            { 
                _password = value;
                if (!string.IsNullOrEmpty(value)) 
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(value); 
            } 
        }

        public string PasswordHash { get; set; } = "";

        protected Person() { }
        protected Person(string username, string password)
        {
            Username = username;
            Password = password;
        }

        public abstract string GetRole();
        public virtual bool Authenticate(string password) => BCrypt.Net.BCrypt.Verify(password, PasswordHash);
        public virtual bool IsValid() => !GetValidationErrors().Any();

        public static string NormalizeUsername(string username)
        {
            if (string.IsNullOrWhiteSpace(username)) return string.Empty;
            return username.Trim().ToLower();
        }

        public static List<string> ValidateCredentials(string username, string password, bool normalizeUsername = true)
        {
            var errors = new List<string>();
            string normalized = normalizeUsername ? NormalizeUsername(username) : username;

            if (normalized.Length < Constants.USERNAME_MIN_LENGTH)
                errors.Add($"Username must be at least {Constants.USERNAME_MIN_LENGTH} characters.");
            if (normalized.Length > Constants.USERNAME_MAX_LENGTH)
                errors.Add($"Username must not exceed {Constants.USERNAME_MAX_LENGTH} characters.");
            if (normalized.Contains(" "))
                errors.Add("Username cannot contain spaces.");
            if (!Regex.IsMatch(normalized, Constants.USERNAME_PATTERN))
                errors.Add("Username must be alphanumeric (letters and numbers only).");

            if (password.Length < Constants.PASSWORD_MIN_LENGTH)
                errors.Add($"Password must be at least {Constants.PASSWORD_MIN_LENGTH} characters.");
            if (password.Length > Constants.PASSWORD_MAX_LENGTH)
                errors.Add($"Password must not exceed {Constants.PASSWORD_MAX_LENGTH} characters.");
            if (password.Contains(" "))
                errors.Add("Password cannot contain spaces.");

            return errors;
        }

        public virtual IEnumerable<string> GetValidationErrors()
        {
            return ValidateCredentials(Username, Password, normalizeUsername: false);
        }
    }

    public class User : Person
    {
        public List<Transaction> Transactions { get; set; } = new();
        public int KioskId { get; set; }  // or int? if nullable
        public User() { }
        public User(string username, string password) : base(username, password) { }
        public override string GetRole() => "Customer";
        public decimal GetTotalSpent() => Transactions.Sum(t => t.Amount);
        public int GetTotalMinutesPurchased() => Transactions.Sum(t => t.Minutes);
    }

    public class Admin : Person
    {
        public DateTime LastLogin { get; set; }
        public DateTime PreviousLogin { get; set; }

        public Admin() { }
        public Admin(string username, string password) : base(username, password) { }
        public override string GetRole() => "Administrator";

        public override bool Authenticate(string password)
        {
            bool success = base.Authenticate(password);
            // Notice: Login update is handled by DataService to track previous vs exact current.
            return success;
        }
    }

    public class Transaction : IDescribable, IValidatable
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string PackageName { get; set; } = "";
        public decimal Amount { get; set; }
        public int Minutes { get; set; }
        public DateTime DateTime { get; set; } = DateTime.Now;

        public Transaction() { }
        public Transaction(string packageName, decimal amount, int minutes)
        {
            PackageName = packageName;
            Amount = amount;
            Minutes = minutes;
            DateTime = DateTime.Now;
        }

        public string GetDescription() => $"{PackageName} - P{Amount}";
        public string GetDetailedInfo() => $"{PackageName} - P{Amount} ({Minutes} mins) on {DateTime:yyyy-MM-dd HH:mm}";
        public bool IsValid() => !string.IsNullOrWhiteSpace(PackageName) && Amount > 0 && Minutes > 0;

        public IEnumerable<string> GetValidationErrors()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(PackageName)) errors.Add("Package name cannot be empty");
            if (Amount <= 0) errors.Add("Amount must be greater than 0");
            if (Minutes <= 0) errors.Add("Minutes must be greater than 0");
            return errors;
        }
    }

    public class Session : IDescribable
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public string Username { get; set; } = "";
        public string PackageName { get; set; } = "";
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }

        public Session() { }
        public Session(string username, string packageName, int minutes)
        {
            Username = username;
            PackageName = packageName;
            StartTime = DateTime.Now;
            EndTime = StartTime.AddMinutes(minutes);
        }

        public int GetRemainingMinutes()
        {
            var remaining = (EndTime - DateTime.Now).TotalMinutes;
            return (int)Math.Max(0, Math.Ceiling(remaining));
        }

        public bool IsActive() => DateTime.Now < EndTime;
        public string GetDescription() => $"{Username} - {PackageName} ({GetRemainingMinutes()} mins left)";
        public string GetDetailedInfo() => $"User: {Username} | Package: {PackageName} | Started: {StartTime:HH:mm:ss} | Expires: {EndTime:HH:mm:ss} | Remaining: {GetRemainingMinutes()} mins";
    }

    public class WiFiPackage : IDescribable, IValidatable
    {
        public string Name { get; set; } = "";
        public int Minutes { get; set; }
        public decimal Price { get; set; }

        public WiFiPackage() { }
        public WiFiPackage(string name, int minutes, decimal price)
        {
            Name = name;
            Minutes = minutes;
            Price = price;
        }

        public string GetDescription() => $"{Name} - {Minutes} mins - P{Price}";
        public string GetDetailedInfo() => $"{Name} | Duration: {Minutes} mins | Price: P{Price} | Rate: P{GetPricePerMinute():F3}/min";
        public decimal GetPricePerMinute() => Minutes > 0 ? Price / Minutes : 0;
        public bool IsValid() => !string.IsNullOrWhiteSpace(Name) && Minutes > 0 && Price > 0;

        public IEnumerable<string> GetValidationErrors()
        {
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Name)) errors.Add("Package name cannot be empty");
            if (Minutes <= 0) errors.Add("Minutes must be greater than 0");
            if (Price <= 0) errors.Add("Price must be greater than 0");
            return errors;
        }
    }

    public class PisoWifiData
    {
        public List<User> Users { get; set; } = new();
        public List<Session> Sessions { get; set; } = new();
        public List<Transaction> AllTransactions { get; set; } = new();
        public Admin? AdminAccount { get; set; }
    }

    public partial class DataService
    {
        private const string ConnectionString = @"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=C:\Users\Farah\Documents\PisoWifiDB.accdb;Persist Security Info=False;";
        private readonly List<User> _users = new();
        private readonly Dictionary<string, User> _usersByUsername;
        private readonly List<Session> _sessions = new();
        private readonly Dictionary<string, Session> _activeSessionsByUser;
        private readonly List<WiFiPackage> _packages;
        private readonly List<Transaction> _transactions = new();
        private Admin? _admin;

        public event Action? ActiveSessionsChanged;

        public OleDbConnection GetConnection()
        {
            return new OleDbConnection(ConnectionString);
        }
        public Admin? AdminAccount => _admin;
        public Exception? LastLoadFromDatabaseError { get; private set; }

        public DataService()
        {
            _usersByUsername = new(StringComparer.OrdinalIgnoreCase);
            _activeSessionsByUser = new(StringComparer.OrdinalIgnoreCase);

            _packages = new List<WiFiPackage>
            {
                new WiFiPackage("Quick Browse - 10 mins", 10, 1m),
                new WiFiPackage("Standard - 1 hour", 60, 5m),
                new WiFiPackage("Work Day - 8 hours", 480, 10m),
                new WiFiPackage("Extended - 12 hours", 720, 15m),
                new WiFiPackage("Full Day - 24 hours", 1440, 25m),
                new WiFiPackage("Weekend - 2 days", 2880, 45m)
            };

            LoadFromDatabase();
        }

        public void LoadFromDatabase()
        {
            try
            {
                LastLoadFromDatabaseError = null;
                _users.Clear();
                _usersByUsername.Clear();
                _sessions.Clear();
                _activeSessionsByUser.Clear();
                _transactions.Clear();

                using var conn = new OleDbConnection(ConnectionString);
                conn.Open();

                using (var cmd = new OleDbCommand("SELECT * FROM Admins", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        _admin = new Admin
                        {
                            Id = Convert.ToInt32(reader["AdminID"]),
                            Username = reader["Username"].ToString() ?? "",
                            PasswordHash = reader["PasswordHash"].ToString() ?? "",
                            LastLogin = reader["LastLogin"] != DBNull.Value ? Convert.ToDateTime(reader["LastLogin"]) : DateTime.MinValue,
                            PreviousLogin = reader["LastLogin"] != DBNull.Value ? Convert.ToDateTime(reader["LastLogin"]) : DateTime.MinValue,
                        };
                        _admin.Password = "";
                        _admin.PasswordHash = reader["PasswordHash"].ToString() ?? "";
                    }
                }

                if (_admin == null)
                {
                    _admin = new Admin("adminFarah", "admin123");
                    using var cmd = new OleDbCommand("INSERT INTO Admins (Username, PasswordHash, LastLogin) VALUES (?, ?, ?)", conn);
                    cmd.Parameters.AddWithValue("?", _admin.Username);
                    cmd.Parameters.AddWithValue("?", _admin.PasswordHash);
                    cmd.Parameters.AddWithValue("?", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.ExecuteNonQuery();
                    cmd.CommandText = "SELECT @@IDENTITY";
                    _admin.Id = (int)cmd.ExecuteScalar();
                }

                var usersById = new Dictionary<int, User>();
                using (var cmd = new OleDbCommand("SELECT * FROM Users", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var user = new User
                        {
                            Id = Convert.ToInt32(reader["UserID"]),
                            Username = reader["Username"].ToString() ?? "",
                            PasswordHash = reader["PasswordHash"].ToString() ?? "",
                            KioskId = reader["KioskID"] != DBNull.Value
                            ? Convert.ToInt32(reader["KioskID"])
                            : 0
                        };
                        user.Password = "";

                        if (!_usersByUsername.ContainsKey(user.Username))
                        {
                            _users.Add(user);
                            _usersByUsername[user.Username] = user;
                        }
                        usersById[user.Id] = user;
                    }
                }

                using (var cmd = new OleDbCommand("SELECT * FROM Transactions", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var t = new Transaction
                        {
                            Id = Convert.ToInt32(reader["TransactionID"]),
                            UserId = Convert.ToInt32(reader["UserID"]),
                            PackageName = reader["PackageName"].ToString() ?? "",
                            Amount = Convert.ToDecimal(reader["Amount"]),
                            Minutes = Convert.ToInt32(reader["Minutes"]),
                            DateTime = Convert.ToDateTime(reader["TransactionDate"])
                        };
                        _transactions.Add(t);

                        if (usersById.TryGetValue(t.UserId, out var u))
                        {
                            u.Transactions.Add(t);
                        }
                    }
                }

                using (var cmd = new OleDbCommand("SELECT * FROM ActiveSessions", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int uId = Convert.ToInt32(reader["UserID"]);
                        if (!usersById.ContainsKey(uId)) continue;

                        var s = new Session
                        {
                            Id = Convert.ToInt32(reader["SessionID"]),
                            UserId = uId,
                            Username = usersById[uId].Username,
                            PackageName = reader["PackageName"].ToString() ?? "",
                            StartTime = Convert.ToDateTime(reader["StartTime"]),
                            EndTime = Convert.ToDateTime(reader["EndTime"])
                        };

                        if (s.IsActive())
                        {
                            _sessions.Add(s);
                            _activeSessionsByUser[s.Username] = s;
                        }
                        else
                        {
                            using var delCmd = new OleDbCommand("DELETE FROM ActiveSessions WHERE SessionID = ?", conn);
                            delCmd.Parameters.AddWithValue("?", s.Id);
                            delCmd.ExecuteNonQuery();
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LastLoadFromDatabaseError = ex;
                AppLog.Error(ex, "LoadFromDatabase failed");
            }
        }

        public void SaveToFile()
        {
        }

        public void RefreshTransactionsAndSessions()
        {
            try
            {
                _transactions.Clear();
                _sessions.Clear();
                _activeSessionsByUser.Clear();

                foreach (var user in _users)
                {
                    user.Transactions.Clear();
                }

                using var conn = new OleDbConnection(ConnectionString);
                conn.Open();

                using (var cmd = new OleDbCommand("SELECT * FROM Transactions", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var t = new Transaction
                        {
                            Id = Convert.ToInt32(reader["TransactionID"]),
                            UserId = Convert.ToInt32(reader["UserID"]),
                            PackageName = reader["PackageName"].ToString() ?? "",
                            Amount = Convert.ToDecimal(reader["Amount"]),
                            Minutes = Convert.ToInt32(reader["Minutes"]),
                            DateTime = Convert.ToDateTime(reader["TransactionDate"])
                        };
                        _transactions.Add(t);

                        if (_usersByUsername.Values.FirstOrDefault(u => u.Id == t.UserId) is User user)
                        {
                            user.Transactions.Add(t);
                        }
                    }
                }

                using (var cmd = new OleDbCommand("SELECT * FROM ActiveSessions", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        int uId = Convert.ToInt32(reader["UserID"]);
                        var user = _users.FirstOrDefault(u => u.Id == uId);
                        if (user == null) continue;

                        var s = new Session
                        {
                            Id = Convert.ToInt32(reader["SessionID"]),
                            UserId = uId,
                            Username = user.Username,
                            PackageName = reader["PackageName"].ToString() ?? "",
                            StartTime = Convert.ToDateTime(reader["StartTime"]),
                            EndTime = Convert.ToDateTime(reader["EndTime"])
                        };

                        if (s.IsActive())
                        {
                            _sessions.Add(s);
                            _activeSessionsByUser[user.Username] = s;
                        }
                        else
                        {
                            using var delCmd = new OleDbCommand("DELETE FROM ActiveSessions WHERE SessionID = ?", conn);
                            delCmd.Parameters.AddWithValue("?", s.Id);
                            delCmd.ExecuteNonQuery();
                        }
                    }
                }

                AppLog.Info("RefreshTransactionsAndSessions completed successfully");
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "RefreshTransactionsAndSessions failed");
            }
        }

        public void RefreshUsers()
        {
            try
            {
                _users.Clear();
                _usersByUsername.Clear();

                using var conn = new OleDbConnection(ConnectionString);
                conn.Open();

                using (var cmd = new OleDbCommand("SELECT * FROM Users", conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var user = new User
                        {
                            Id = Convert.ToInt32(reader["UserID"]),
                            Username = reader["Username"].ToString() ?? "",
                            PasswordHash = reader["PasswordHash"].ToString() ?? "",
                            KioskId = reader["KioskID"] != DBNull.Value
                                ? Convert.ToInt32(reader["KioskID"])
                                : 0
                        };
                        user.Password = "";

                        _users.Add(user);
                        _usersByUsername[user.Username] = user;
                    }
                }

                AppLog.Info("RefreshUsers completed successfully");
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "RefreshUsers failed");
            }
        }

        public (bool Success, string Message) AddUser(User user, int kioskId)
        {
            if (user == null) return (false, "User data is missing");
            if (!user.IsValid()) return (false, string.Join("\n", user.GetValidationErrors()));

            user.Username = User.NormalizeUsername(user.Username);
            if (_usersByUsername.ContainsKey(user.Username))
                return (false, "Username already exists.");

            try
            {
                using (var conn = new OleDbConnection(ConnectionString))
                {
                    conn.Open();
                    using var cmd = new OleDbCommand(
                "INSERT INTO Users (Username, PasswordHash, TotalMinutes, KioskID) VALUES (?, ?, 0, ?)",
                conn);
                    cmd.Parameters.AddWithValue("?", user.Username);
                    cmd.Parameters.AddWithValue("?", user.PasswordHash);
                    cmd.Parameters.AddWithValue("?", kioskId);
                    cmd.ExecuteNonQuery();
                    cmd.CommandText = "SELECT @@IDENTITY";
                    user.Id = (int)cmd.ExecuteScalar();
                }

                _users.Add(user);
                _usersByUsername[user.Username] = user;
                return (true, "Account created successfully!");
            }
            catch (Exception ex)
            {
                return (false, $"Database error: {ex.Message}");
            }
        }

        public bool UserExists(string username)
        {
            string normalized = Person.NormalizeUsername(username);
            return _usersByUsername.ContainsKey(normalized);
        }

        public (User? User, string Message) AuthenticateUser(string username, string password)
        {
            try
            {
                string normalized = Person.NormalizeUsername(username);
                if (!_usersByUsername.TryGetValue(normalized, out var user))
                    return (null, "Username not found.");

                if (user.Authenticate(password))
                {
                    return (user, "Login successful!");
                }
                else
                {
                    return (null, "Incorrect password.");
                }
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "AuthenticateUser failed");
                return (null, $"Database error: {ex.Message}");
            }
        }

        public (Admin? Admin, string Message) AuthenticateAdmin(string username, string password)
        {
            string normalized = Person.NormalizeUsername(username);

            try
            {
                using var conn = new OleDbConnection(ConnectionString);
                conn.Open();

                using var cmd = new OleDbCommand(
                    "SELECT * FROM Admins WHERE Username = ?", conn);
                cmd.Parameters.AddWithValue("?", normalized);

                using var reader = cmd.ExecuteReader();
                if (reader.Read())
                {
                    var admin = new Admin
                    {
                        Id = Convert.ToInt32(reader["AdminID"]),
                        Username = reader["Username"].ToString() ?? "",
                        PasswordHash = reader["PasswordHash"].ToString() ?? "",
                        LastLogin = reader["LastLogin"] != DBNull.Value
                            ? Convert.ToDateTime(reader["LastLogin"])
                            : DateTime.MinValue,
                        PreviousLogin = reader["LastLogin"] != DBNull.Value
                            ? Convert.ToDateTime(reader["LastLogin"])
                            : DateTime.MinValue,
                    };

                    if (admin.Authenticate(password))
                    {
                        UpdateAdminLoginById(admin.Id);
                        return (admin, "Admin login successful!");
                    }
                    return (null, "Incorrect admin password.");
                }
                return (null, "Admin username not found.");
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "AuthenticateAdmin failed");
                return (null, $"Database error: {ex.Message}");
            }
        }
        private void UpdateAdminLoginById(int adminId)
        {
            try
            {
                using var conn = new OleDbConnection(ConnectionString);
                conn.Open();
                using var cmd = new OleDbCommand(
                    "UPDATE Admins SET LastLogin = ? WHERE AdminID = ?", conn);
                cmd.Parameters.AddWithValue("?", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.Parameters.AddWithValue("?", adminId);
                cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                AppLog.Error(ex, "UpdateAdminLoginById failed");
            }
        }
        public IEnumerable<User> GetAllUsers() => _users.OrderBy(u => u.Username);

        public Session CreateSession(string username, string packageName, int minutes)
        {
            var user = _usersByUsername[username];
            var session = new Session(username, packageName, minutes) { UserId = user.Id };
            
             using (var conn = new OleDbConnection(ConnectionString))
             {
                 conn.Open();
                 using var cmd = new OleDbCommand("INSERT INTO ActiveSessions (UserID, PackageName, StartTime, EndTime) VALUES (?, ?, ?, ?)", conn);
                 cmd.Parameters.AddWithValue("?", session.UserId);
                 cmd.Parameters.AddWithValue("?", session.PackageName);
                 cmd.Parameters.AddWithValue("?", session.StartTime.ToString("yyyy-MM-dd HH:mm:ss"));
                 cmd.Parameters.AddWithValue("?", session.EndTime.ToString("yyyy-MM-dd HH:mm:ss"));
                 cmd.ExecuteNonQuery();
                 cmd.CommandText = "SELECT @@IDENTITY";
                 session.Id = (int)cmd.ExecuteScalar();
             }

             _sessions.Add(session);
             _activeSessionsByUser[username] = session;
             ActiveSessionsChanged?.Invoke();
             return session;
        }

        public Session? GetActiveSession(string username)
        {
            string normalized = User.NormalizeUsername(username);
            if (!_activeSessionsByUser.TryGetValue(normalized, out var session)) return null;
            if (!session.IsActive())
            {
                _activeSessionsByUser.Remove(normalized);
                EndSession(session.Username); 
                return null;
            }
            return session;
        }

        public bool HasActiveSession(string username) => GetActiveSession(username) != null;
        
        public void EndSession(string username)
        {
            if (_activeSessionsByUser.TryGetValue(username, out var session))
            {
                using (var conn = new OleDbConnection(ConnectionString))
                {
                    conn.Open();
                    using var cmd = new OleDbCommand("DELETE FROM ActiveSessions WHERE SessionID = ?", conn);
                    cmd.Parameters.AddWithValue("?", session.Id);
                    cmd.ExecuteNonQuery();
                }
                _activeSessionsByUser.Remove(username);
                _sessions.Remove(session);
            }
            ActiveSessionsChanged?.Invoke();
        }

        public IEnumerable<Session> GetActiveSessions() => _activeSessionsByUser.Values.Where(s => s.IsActive()).ToList();
        public IReadOnlyList<WiFiPackage> GetAllPackages() => _packages.AsReadOnly();
        public WiFiPackage? GetPackage(int index) => index >= 0 && index < _packages.Count ? _packages[index] : null;

        public Transaction CreateTransaction(WiFiPackage package)
        {
            if (package == null) throw new ArgumentNullException(nameof(package));
            return new Transaction(package.Name, package.Price, package.Minutes);
        }

        public void AddTransactionToUser(User user, Transaction transaction)
        {
            if (user == null) throw new ArgumentNullException(nameof(user));
            if (transaction == null) throw new ArgumentNullException(nameof(transaction));
            
            transaction.UserId = user.Id;

            using (var conn = new OleDbConnection(ConnectionString))
            {
                conn.Open();
                using var cmd = new OleDbCommand("INSERT INTO Transactions (UserID, PackageName, Amount, Minutes, TransactionDate) VALUES (?, ?, ?, ?, ?)", conn);
                cmd.Parameters.AddWithValue("?", transaction.UserId);
                cmd.Parameters.AddWithValue("?", transaction.PackageName);
                cmd.Parameters.AddWithValue("?", transaction.Amount);
                cmd.Parameters.AddWithValue("?", transaction.Minutes);
                cmd.Parameters.AddWithValue("?", transaction.DateTime.ToString("yyyy-MM-dd HH:mm:ss"));
                cmd.ExecuteNonQuery();
                cmd.CommandText = "SELECT @@IDENTITY";
                transaction.Id = (int)cmd.ExecuteScalar();

                using var updateCmd = new OleDbCommand("UPDATE Users SET TotalMinutes = TotalMinutes + ? WHERE UserID = ?", conn);
                updateCmd.Parameters.AddWithValue("?", transaction.Minutes);
                updateCmd.Parameters.AddWithValue("?", user.Id);
                updateCmd.ExecuteNonQuery();
            }

            user.Transactions.Add(transaction);
            _transactions.Add(transaction);
        }

        public void UpdateAdminLogin()
        {
            if (_admin != null)
            {
                _admin.LastLogin = DateTime.Now;
                try
                {
                    using var conn = new OleDbConnection(ConnectionString);
                    conn.Open();
                    using var cmd = new OleDbCommand("UPDATE Admins SET LastLogin = ? WHERE AdminID = ?", conn);
                    cmd.Parameters.AddWithValue("?", _admin.LastLogin.ToString("yyyy-MM-dd HH:mm:ss"));
                    cmd.Parameters.AddWithValue("?", _admin.Id);
                    cmd.ExecuteNonQuery();
                }
                catch (Exception ex)
                {
                    AppLog.Error(ex, "UpdateAdminLogin failed");
                }
            }
        }

        public decimal CalculateTotalRevenue() => _transactions.Sum(t => t.Amount);
        public decimal GetAverageTransactionValue() => _transactions.Any() ? _transactions.Average(t => t.Amount) : 0;

        public Dictionary<string, (int Count, decimal Revenue)> GetRevenueByPackage() =>
            _transactions.GroupBy(t => t.PackageName)
                .ToDictionary(g => g.Key, g => (g.Count(), g.Sum(t => t.Amount)));
    }
}