using System.ComponentModel.DataAnnotations;

namespace InventoryAPI.DTOs
{
    public class CreateServiceDto
    {
        [Required(ErrorMessage = "El nombre del servicio es obligatorio.")]
        [StringLength(100, ErrorMessage = "El nombre no puede exceder 100 caracteres.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "La descripción no puede exceder 500 caracteres.")]
        public string? Description { get; set; }

        [StringLength(255, ErrorMessage = "La URL de la imagen no puede exceder 255 caracteres.")]
        public string? ImageUrl { get; set; }

        [Required(ErrorMessage = "La categoría del servicio es obligatoria.")]
        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una categoría válida.")]
        public int ServiceCategoryId { get; set; }

        [Required(ErrorMessage = "El precio es obligatorio.")]
        [Range(0.01, 100000, ErrorMessage = "El precio del servicio debe ser mayor a 0.")]
        public decimal Price { get; set; }

        [Range(0, 100000, ErrorMessage = "El costo de materiales no puede ser negativo.")]
        public decimal CostOfMaterials { get; set; } = 0;

        [Required(ErrorMessage = "La duración estimada es obligatoria.")]
        [Range(5, 480, ErrorMessage = "La duración debe estar entre 5 y 480 minutos.")]
        public int DurationMinutes { get; set; }

        [Range(1, 100, ErrorMessage = "El máximo de clientes concurrentes debe estar entre 1 y 100.")]
        public int MaxConcurrentClients { get; set; } = 1;
    }

    public class UpdateServiceDto
    {
        [StringLength(100, ErrorMessage = "El nombre no puede exceder 100 caracteres.")]
        public string? Name { get; set; }

        [StringLength(500, ErrorMessage = "La descripción no puede exceder 500 caracteres.")]
        public string? Description { get; set; }

        [StringLength(255, ErrorMessage = "La URL de la imagen no puede exceder 255 caracteres.")]
        public string? ImageUrl { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una categoría válida.")]
        public int? ServiceCategoryId { get; set; }

        [Range(0.01, 100000, ErrorMessage = "El precio del servicio debe ser mayor a 0.")]
        public decimal? Price { get; set; }

        [Range(0, 100000, ErrorMessage = "El costo de materiales no puede ser negativo.")]
        public decimal? CostOfMaterials { get; set; }

        [Range(5, 480, ErrorMessage = "La duración debe estar entre 5 y 480 minutos.")]
        public int? DurationMinutes { get; set; }

        [Range(1, 100, ErrorMessage = "El máximo de clientes concurrentes debe estar entre 1 y 100.")]
        public int? MaxConcurrentClients { get; set; }

        public bool? IsActive { get; set; }
    }

    public class ServiceResponseDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public int ServiceCategoryId { get; set; }
        public ServiceCategoryDto? Category { get; set; }
        public decimal Price { get; set; }
        public decimal CostOfMaterials { get; set; }
        public int DurationMinutes { get; set; }
        public int MaxConcurrentClients { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastUpdated { get; set; }
    }

    public class ServiceListItemDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public decimal Price { get; set; }
        public int DurationMinutes { get; set; }
        public int MaxConcurrentClients { get; set; }
        public bool IsActive { get; set; }
        public ServiceCategoryDto? Category { get; set; }
    }

    public class ServiceCategoryDto
    {
        public int Id_category { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }
}