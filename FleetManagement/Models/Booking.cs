using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FleetManagement.Models
{
    public class Booking
    {
        [Key]
        public int BookingID { get; set; }

        public int CustomerID { get; set; }
        public int VehicleID { get; set; }
        public int? DriverID { get; set; } // ✅ Made nullable - driver assigned by manager

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public string Status { get; set; } = default!;
        public string Source { get; set; } = default!;
        public string Destination { get; set; } = default!;

        public decimal TotalFare { get; set; }
        public DateTime CreatedAt { get; set; } = DateTime.Now;

        [ForeignKey("CustomerID")]
        public virtual Customer Customer { get; set; } = default!;

        [ForeignKey("VehicleID")]
        public virtual Vehicle Vehicle { get; set; } = default!;

        [ForeignKey("DriverID")]
        public virtual Driver? Driver { get; set; } // ✅ Made nullable
    }
}