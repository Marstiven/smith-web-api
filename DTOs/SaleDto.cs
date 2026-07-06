using System.ComponentModel.DataAnnotations;

namespace InventoryAPI.DTOs
{
    public class CreateSaleDetailDto
    {
        [Required(ErrorMessage = "El producto es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un producto válido.")]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "La cantidad es obligatoria.")]
        [Range(1, int.MaxValue, ErrorMessage = "La cantidad debe ser mayor a 0.")]
        public int Quantity { get; set; }

        [Required(ErrorMessage = "El precio unitario es obligatorio.")]
        [Range(0.01, 100000, ErrorMessage = "El precio debe ser mayor a 0.")]
        public decimal UnitPrice { get; set; }

        [Range(0, 100000, ErrorMessage = "El descuento no puede ser negativo.")]
        public decimal Discount { get; set; } = 0;
    }

    public class CreateSaleDto
    {
        [Required(ErrorMessage = "Al menos un detalle de venta es obligatorio.")]
        [MinLength(1, ErrorMessage = "Al menos un detalle de venta es obligatorio.")]
        public List<CreateSaleDetailDto> Details { get; set; } = new();

        [StringLength(30, ErrorMessage = "El método de pago no puede exceder 30 caracteres.")]
        public string PaymentMethod { get; set; } = "Cash";

        [StringLength(20, ErrorMessage = "El canal de venta no puede exceder 20 caracteres.")]
        public string SaleChannel { get; set; } = "POS";

        [StringLength(255, ErrorMessage = "La dirección de envío no puede exceder 255 caracteres.")]
        public string? ShippingAddress { get; set; }

        [StringLength(100, ErrorMessage = "La ciudad de envío no puede exceder 100 caracteres.")]
        public string? ShippingCity { get; set; }

        [StringLength(50, ErrorMessage = "El número de seguimiento no puede exceder 50 caracteres.")]
        public string? TrackingNumber { get; set; }

        public int? CustomerId { get; set; }
    }

    public class UpdateSaleDto
    {
        [StringLength(30, ErrorMessage = "El método de pago no puede exceder 30 caracteres.")]
        public string? PaymentMethod { get; set; }

        [StringLength(20, ErrorMessage = "El estado no puede exceder 20 caracteres.")]
        public string? Status { get; set; }

        [StringLength(20, ErrorMessage = "El estado de entrega no puede exceder 20 caracteres.")]
        public string? DeliveryStatus { get; set; }

        [StringLength(255, ErrorMessage = "La dirección de envío no puede exceder 255 caracteres.")]
        public string? ShippingAddress { get; set; }

        [StringLength(100, ErrorMessage = "La ciudad de envío no puede exceder 100 caracteres.")]
        public string? ShippingCity { get; set; }

        [StringLength(50, ErrorMessage = "El número de seguimiento no puede exceder 50 caracteres.")]
        public string? TrackingNumber { get; set; }

        [Range(0, 100000, ErrorMessage = "El descuento no puede ser negativo.")]
        public decimal? Discount { get; set; }
    }

    public class SaleDetailResponseDto
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; }
        public decimal Discount { get; set; }
        public decimal Total { get; set; }
    }

    public class SaleResponseDto
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public int? CustomerId { get; set; }
        public UserSummaryDto? Customer { get; set; }
        public int CashierId { get; set; }
        public UserSummaryDto? Cashier { get; set; }
        public decimal SubTotal { get; set; }
        public decimal Discount { get; set; }
        public decimal TotalPayable { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string SaleChannel { get; set; } = string.Empty;
        public string DeliveryStatus { get; set; } = string.Empty;
        public string? ShippingAddress { get; set; }
        public string? ShippingCity { get; set; }
        public string? TrackingNumber { get; set; }
        public DateTime CreatedAt { get; set; }
        public List<SaleDetailResponseDto> Details { get; set; } = new();
    }

    public class SaleListItemDto
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CashierName { get; set; } = string.Empty;
        public decimal TotalPayable { get; set; }
        public string Status { get; set; } = string.Empty;
        public string PaymentMethod { get; set; } = string.Empty;
        public string SaleChannel { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int ItemsCount { get; set; }
    }
}