using System.ComponentModel.DataAnnotations;

namespace FleetManagement.Models
{
    public class ContactMessage
    {
        [Key]
        public int MessageId { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = default!;

        [Required]
        [EmailAddress]
        [StringLength(100)]
        public string Email { get; set; } = default!;

        [StringLength(200)]
        public string? Subject { get; set; }

        [Required]
        [StringLength(1000)]
        public string Message { get; set; } = default!;

        public DateTime CreatedOn { get; set; } = DateTime.UtcNow;

        public bool IsRead { get; set; } = false;
    }
}