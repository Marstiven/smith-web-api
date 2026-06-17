using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace InventoryAPI.Models
{
    public class Product
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "La categoría del producto es obligatoria.")]
        [Column("id_product_category")]
        public int ProductCategoryId { get; set; }

        
        [ForeignKey("ProductCategoryId")]
        public ProductCategory? Category { get; set; }

        [Required]
        [Range(0.01, 10000, ErrorMessage = "El precio debe ser mayor a 0")]
        [Column(TypeName = "decimal(18,2)")] 
        public decimal Price { get; set; }

        public int Stock { get; set; }

        [Column("lastUpdated")]
        [JsonPropertyName("lastUpdated")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public DateTime? lastUpdated { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool IsActive { get; set; } = true;
    }
}