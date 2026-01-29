using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FleetManagement.Models
{
    public class FuelLog
    {
        [Key]
        public int FuelLogID { get; set; }

        public int VehicleID { get; set; }
        [ForeignKey("VehicleID")]
        public virtual Vehicle Vehicle { get; set; } = default!;

        // ✅ Add BookingID to link fuel log to specific trip
        public int? BookingID { get; set; }
        [ForeignKey("BookingID")]
        public virtual Booking? Booking { get; set; }

        // ✅ Add DriverID to track who entered the fuel cost
        public int? DriverID { get; set; }
        [ForeignKey("DriverID")]
        public virtual Driver? Driver { get; set; }

        public decimal Liters { get; set; }
        public decimal Price { get; set; } // ✅ This is the fuel cost amount
        public double Kilometers { get; set; }
        public DateTime LogDate { get; set; } = DateTime.Now;
    }
}
