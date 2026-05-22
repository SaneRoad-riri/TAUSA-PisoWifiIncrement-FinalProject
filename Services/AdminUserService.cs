using System;
using System.Collections.Generic;
using System.Linq;
using PisoWifiIncrement;

namespace PisoWifiIncrement.Services
{
    public class AdminUserService
    {
        private readonly DataService _dataService;
        private readonly KioskService _kioskSvc;

        public AdminUserService(DataService dataService, KioskService kioskSvc)
        {
            _dataService = dataService;
            _kioskSvc = kioskSvc;
        }

        public List<User> GetKioskUsers(int adminId)
        {
            var adminInfo = _kioskSvc.GetAdminInfo(adminId);
            if (adminInfo?.KioskId == null) return new List<User>();
            return _dataService.GetAllUsers()
                .Where(u => u.KioskId == adminInfo.KioskId.Value)
                .ToList();
        }

        public List<User> SearchUsers(int adminId, string searchTerm)
        {
            var users = GetKioskUsers(adminId);
            if (string.IsNullOrWhiteSpace(searchTerm)) return users;

            return users.Where(u =>
                u.Username.Contains(searchTerm, StringComparison.OrdinalIgnoreCase) ||
                u.Id.ToString().Contains(searchTerm, StringComparison.OrdinalIgnoreCase)
            ).ToList();
        }
    }
}
