using System;
using System.Collections.Generic;
using System.Linq;
using PisoWifiIncrement;

namespace PisoWifiIncrement.Services
{
    public class AdminSessionService
    {
        private readonly DataService _dataService;
        private readonly KioskService _kioskSvc;

        public AdminSessionService(DataService dataService, KioskService kioskSvc)
        {
            _dataService = dataService;
            _kioskSvc = kioskSvc;
        }

        public List<Session> GetActiveSessions(int adminId)
        {
            var adminInfo = _kioskSvc.GetAdminInfo(adminId);
            if (adminInfo?.KioskId == null) return new List<Session>();

            int targetKioskId = adminInfo.KioskId.Value;
            var validUsernames = new HashSet<string>(
                _dataService.GetAllUsers()
                    .Where(u => u.KioskId == targetKioskId)
                    .Select(u => u.Username),
                StringComparer.OrdinalIgnoreCase);

            return _dataService.GetActiveSessions()
                .Where(s => validUsernames.Contains(s.Username))
                .ToList();
        }

        public List<Session> FilterSessions(int adminId, string searchTerm, string dateFilter, string packageFilter)
        {
            var sessions = GetActiveSessions(adminId);

            // Search filter
            if (!string.IsNullOrWhiteSpace(searchTerm) && searchTerm != "Search Username")
            {
                sessions = sessions.Where(s =>
                    s.Username.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                    s.PackageName.Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
                ).ToList();
            }

            // Date/package filter - naive implementation, improve as needed
            if (packageFilter != "All Packages" && !string.IsNullOrEmpty(packageFilter))
            {
                sessions = sessions.Where(s => s.PackageName == packageFilter).ToList();
            }

            return sessions;
        }
    }
}
