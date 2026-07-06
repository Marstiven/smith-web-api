using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryAPI.Models
{
    [Table("AuditLogs")]
    public class AuditLog
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string EntityName { get; set; } = string.Empty; 

        [Required]
        [StringLength(20)]
        public string Action { get; set; } = string.Empty; 

        [Required]
        public string EntityId { get; set; } = string.Empty; 

        [Required]
        [Column("id_user_operator")]
        public int UserId { get; set; } 

        [Required]
        [StringLength(100)]
        public string UserEmail { get; set; } = string.Empty; 

        [ForeignKey("UserId")]
        public User? User { get; set; }


        public string? OldValues { get; set; } 

        public string? NewValues { get; set; } 

        [StringLength(255)]
        public string? IpAddress { get; set; } 

        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    }
}