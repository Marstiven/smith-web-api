using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryAPI.Models
{
    [Table("StockMovements")]
    public class StockMovement
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Column("id_product")]
        public int ProductId { get; set; }

        [ForeignKey("ProductId")]
        public Product? Product { get; set; }

        [Required]
        [StringLength(20)]
        public string Type { get; set; } = string.Empty;

        [Required]
        public int Quantity { get; set; }

        [Required]
        public int PreviousStock { get; set; }

        [Required]
        public int NewStock { get; set; }

        [Required]
        [StringLength(200)]
        public string Reason { get; set; } = string.Empty;

        [Column("id_reference")]
        public int? ReferenceId { get; set; }

        [StringLength(50)]
        public string? ReferenceType { get; set; }

        [Required]
        [Column("id_user")]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User? User { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}