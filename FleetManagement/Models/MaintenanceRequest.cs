using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace FleetManagement.Models
{
    public class MaintenanceRequest
    {
        [Key]
        public int MaintenanceRequestID { get; set; }

        // Link to the Vehicle being reported
        [Required]
        public int VehicleID { get; set; }
        [ForeignKey("VehicleID")]
        public virtual Vehicle Vehicle { get; set; } = default!;

        // Link to the Driver who reported it (nullable for manager-initiated maintenance)
        public int? DriverID { get; set; }
        [ForeignKey("DriverID")]
        public virtual Driver? Driver { get; set; }

        // Who requested/initiated the maintenance (User ID - can be manager or driver)
        public string? RequestedBy { get; set; }

        [Required]
        [StringLength(100)]
        public string IssueType { get; set; } = default!; // e.g., Engine, Oil, Tires, Regular Service

        [Required]
        [StringLength(1000)]
        public string Description { get; set; } = default!;

        public DateTime ReportedDate { get; set; } = DateTime.Now;

        // Scheduled date for maintenance (can be set by manager)
        public DateTime? ScheduledDate { get; set; }

        // When maintenance was actually completed
        public DateTime? CompletionDate { get; set; }

        // Who completed the maintenance (User ID)
        public string? CompletedBy { get; set; }

        // Status for the Manager to track (Pending, Scheduled, In Progress, Completed)
        [StringLength(50)]
        public string Status { get; set; } = "Pending";

        // Priority level (Low, Medium, High, Critical)
        [StringLength(20)]
        public string Priority { get; set; } = "Medium";

        // To match your Manager UI "Urgent" badge
        public bool IsUrgent { get; set; } = false;

        // Cost tracking
        [Column(TypeName = "decimal(10,2)")]
        public decimal? EstimatedCost { get; set; }

        [Column(TypeName = "decimal(10,2)")]
        public decimal? ActualCost { get; set; }

        // Additional notes from mechanic or manager
        [StringLength(2000)]
        public string? Notes { get; set; }

        // Service provider/mechanic name
        [StringLength(200)]
        public string? ServiceProvider { get; set; }
    }
}