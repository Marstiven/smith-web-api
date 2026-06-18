using System.ComponentModel.DataAnnotations;

namespace InventoryAPI.DTOs
{
    public class CreateProductDto
    {
        [Required(ErrorMessage = "El código del producto es obligatorio.")]
        [StringLength(50, ErrorMessage = "El código no puede exceder 50 caracteres.")]
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "El nombre es obligatorio.")]
        [StringLength(100, ErrorMessage = "El nombre no puede exceder 100 caracteres.")]
        public string Name { get; set; } = string.Empty;

        [StringLength(500, ErrorMessage = "La descripción no puede exceder 500 caracteres.")]
        public string? Description { get; set; }

        [StringLength(255, ErrorMessage = "La URL de la imagen no puede exceder 255 caracteres.")]
        public string? ImageUrl { get; set; }

        [Required(ErrorMessage = "La categoría es obligatoria.")]
        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una categoría válida.")]
        public int ProductCategoryId { get; set; }

        [Required(ErrorMessage = "El precio de venta es obligatorio.")]
        [Range(0.01, 100000, ErrorMessage = "El precio debe ser mayor a 0.")]
        public decimal Price { get; set; }

        [Range(0, 100000, ErrorMessage = "El costo no puede ser negativo.")]
        public decimal CostPrice { get; set; } = 0;

        [Required(ErrorMessage = "El stock inicial es obligatorio.")]
        [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo.")]
        public int Stock { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "El stock mínimo no puede ser negativo.")]
        public int MinStock { get; set; } = 3;
    }

    public class UpdateProductDto
    {
        [StringLength(50, ErrorMessage = "El código no puede exceder 50 caracteres.")]
        public string? Code { get; set; }

        [StringLength(100, ErrorMessage = "El nombre no puede exceder 100 caracteres.")]
        public string? Name { get; set; }

        [StringLength(500, ErrorMessage = "La descripción no puede exceder 500 caracteres.")]
        public string? Description { get; set; }

        [StringLength(255, ErrorMessage = "La URL de la imagen no puede exceder 255 caracteres.")]
        public string? ImageUrl { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una categoría válida.")]
        public int? ProductCategoryId { get; set; }

        [Range(0.01, 100000, ErrorMessage = "El precio debe ser mayor a 0.")]
        public decimal? Price { get; set; }

        [Range(0, 100000, ErrorMessage = "El costo no puede ser negativo.")]
        public decimal? CostPrice { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "El stock no puede ser negativo.")]
        public int? Stock { get; set; }

        [Range(0, int.MaxValue, ErrorMessage = "El stock mínimo no puede ser negativo.")]
        public int? MinStock { get; set; }

        public bool? IsActive { get; set; }
    }

    public class ProductResponseDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public int ProductCategoryId { get; set; }
        public ProductCategoryDto? Category { get; set; }
        public decimal Price { get; set; }
        public decimal CostPrice { get; set; }
        public int Stock { get; set; }
        public int MinStock { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? lastUpdated { get; set; }
        public bool IsLowStock => Stock <= MinStock;
        public bool IsOutOfStock => Stock == 0;
    }

    public class ProductCategoryDto
    {
        public int Id_category { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public class ProductListItemDto
    {
        public int Id { get; set; }
        public string Code { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string? ImageUrl { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public int MinStock { get; set; }
        public bool IsActive { get; set; }
        public ProductCategoryDto? Category { get; set; }
        public bool IsLowStock => Stock <= MinStock;
        public bool IsOutOfStock => Stock == 0;
    }

    public class AdjustStockDto
    {
        [Required]
        [Range(-10000, 10000, ErrorMessage = "Cantidad inválida.")]
        public int Quantity { get; set; }

        [Required]
        [StringLength(100)]
        public string Reason { get; set; } = string.Empty;

        public int? ReferenceId { get; set; }
        public string? ReferenceType { get; set; }
    }

    public class StockMovementDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public int PreviousStock { get; set; }
        public int NewStock { get; set; }
        public string Reason { get; set; } = string.Empty;
        public int? ReferenceId { get; set; }
        public string? ReferenceType { get; set; }
        public int UserId { get; set; }
        public string UserName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }
}