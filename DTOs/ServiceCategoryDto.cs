using System.ComponentModel.DataAnnotations;

namespace InventoryAPI.DTOs
{
    public class CreateServiceCategoryDto
    {
        [Required(ErrorMessage = "El nombre de la categoría es obligatorio.")]
        [StringLength(100, ErrorMessage = "El nombre no puede exceder 100 caracteres.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "La descripción no puede exceder 500 caracteres.")]
        public string? Description { get; set; }
    }

    public class UpdateServiceCategoryDto
    {
        [StringLength(100, ErrorMessage = "El nombre no puede exceder 100 caracteres.")]
        public string? Name { get; set; }

        [StringLength(500, ErrorMessage = "La descripción no puede exceder 500 caracteres.")]
        public string? Description { get; set; }
    }

    public class ServiceCategoryResponseDto
    {
        public int Id_category { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public int ServicesCount { get; set; }
    }
}