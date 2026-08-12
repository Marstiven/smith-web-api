using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryAPI.Models
{
    [Table("Bookings")]
    public class Booking
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Column("id_customer")]
        public int UserId { get; set; }
        public User? User { get; set; }

        [Column("id_employee")]
        public int? EmployeeId { get; set; }
        public User? Employee { get; set; }

        [Required]
        [Column("id_service")]
        public int ServiceId { get; set; }
        public Service? Service { get; set; }

        [Required]
        public DateTime AppointmentDate { get; set; }

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Pending"; 

        [Required]
        [StringLength(100)]
        public string ServiceNameSnapshot { get; set; } = string.Empty; 

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal PriceCharged { get; set; } 

        [Required]
        public int DurationMinutesSnapshot { get; set; } 

        [StringLength(500)]
        public string? Notes { get; set; } 

        [StringLength(500)]
        public string? CancellationReason { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? lastUpdated { get; set; }
    }
}