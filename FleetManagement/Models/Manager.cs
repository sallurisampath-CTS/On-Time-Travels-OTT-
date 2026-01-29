using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using FleetManagement.Models.Identity;

namespace FleetManagement.Models 
{
    public class Manager
    {
        [Key]
        public int ManagerID { get; set; }

        public string UserId { get; set; } = default!; // Identity IDs are strings
        
        [ForeignKey("UserId")]
        public virtual ApplicationUser User { get; set; } = default!;
    }
}
