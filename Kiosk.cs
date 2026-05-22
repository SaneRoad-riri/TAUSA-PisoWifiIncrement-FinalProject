using System;

namespace PisoWifiIncrement
{
    // ═══════════════════════════════════════════════════════════════════════
    // KIOSK MODEL
    // Drop this file into your project. No changes to existing files needed
    // for the model itself.
    //
    // REQUIRED DATABASE CHANGES (run these in Access before using this):
    //
    //   1. CREATE TABLE Kiosks (
    //        KioskID    AUTOINCREMENT PRIMARY KEY,
    //        KioskName  TEXT(50)  NOT NULL,
    //        Location   TEXT(100),
    //        OwnerName  TEXT(50),
    //        ContactNumber TEXT(20),
    //        Email      TEXT(50),
    //        CreatedDate DATETIME,
    //        IsActive   YESNO DEFAULT TRUE,
    //        Notes      MEMO
    //      )
    //
    //   2. ALTER TABLE Admins ADD COLUMN KioskID LONG
    //   3. ALTER TABLE Admins ADD COLUMN IsCEO YESNO
    //      UPDATE Admins SET IsCEO = TRUE WHERE Username = 'adminFarah'
    //
    //   4. ALTER TABLE Users ADD COLUMN KioskID LONG
    //      INSERT INTO Kiosks (KioskName, Location, IsActive, CreatedDate)
    //          VALUES ('Main Kiosk', '', TRUE, Now())
    //      UPDATE Users SET KioskID = 1
    //
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>Represents a physical WiFi kiosk franchise location.</summary>
    public class Kiosk
    {
        public int Id { get; set; }
        public string KioskName { get; set; } = "";
        public string Location { get; set; } = "";
        public string OwnerName { get; set; } = "";
        public string ContactNumber { get; set; } = "";
        public string Email { get; set; } = "";
        public DateTime CreatedDate { get; set; } = DateTime.Now;
        public bool IsActive { get; set; } = true;
        public string Notes { get; set; } = "";

        public override string ToString() => KioskName;
    }

    /// <summary>
    /// Admin account in the franchise context, carrying IsCEO and KioskID
    /// which are not present on the existing Admin class.
    /// Used by KioskService for admin CRUD operations.
    /// </summary>
    public class KioskAdminInfo
    {
        public int Id { get; set; }
        public string Username { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public int? KioskId { get; set; }
        public bool IsCEO { get; set; }
        public DateTime LastLogin { get; set; }
        public string KioskName { get; set; } = ""; // populated by JOIN in KioskService
    }

    /// <summary>Aggregate snapshot of one kiosk for the analytics comparison table.</summary>
    public class KioskStats
    {
        public int KioskId { get; set; }
        public string KioskName { get; set; } = "";
        public string Location { get; set; } = "";
        public int TotalUsers { get; set; }
        public int ActiveSessions { get; set; }
        public decimal Revenue { get; set; }
        public int TransactionCount { get; set; }
    }
}