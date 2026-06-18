using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace InventoryAPI.Models
{
    [Table("Services")]
    public class Service
    {
        [Key]
        public int Id { get; set; }

        [Required(ErrorMessage = "El nombre del servicio es obligatorio.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(500)]
        public string? Description { get; set; }

        [StringLength(255)]
        public string? ImageUrl { get; set; }

        [Required(ErrorMessage = "La categoría del servicio es obligatoria.")]
        [Column("id_category")]
        public int ServiceCategoryId { get; set; }

        [ForeignKey("ServiceCategoryId")]
        [JsonIgnore] 
        public ServiceCategory? Category { get; set; }

        [Required(ErrorMessage = "El precio es obligatorio.")]
        [Range(0.01, 100000, ErrorMessage = "El precio del servicio debe ser mayor a 0.")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Price { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal CostOfMaterials { get; set; } 

        [Required(ErrorMessage = "La duración estimada es obligatoria.")]
        [Range(5, 480, ErrorMessage = "La duración debe estar entre 5 y 480 minutos.")] 
        public int DurationMinutes { get; set; }

        public int MaxConcurrentClients { get; set; } = 1; 

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        [Column("lastUpdated")]
        [JsonPropertyName("lastUpdated")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public DateTime? lastUpdated { get; set; }

        public bool IsActive { get; set; } = true;
    }
}