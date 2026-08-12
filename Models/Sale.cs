using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace InventoryAPI.Models
{
    [Table("Sales")]
    public class Sale
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string InvoiceNumber { get; set; } = string.Empty;

        [Column("id_customer")]
        public int? CustomerId { get; set; }

        [ForeignKey("CustomerId")]
        [JsonIgnore]
        public User? Customer { get; set; }

        [Required]
        [Column("id_cashier")]
        public int CashierId { get; set; }

        [ForeignKey("CashierId")]
        [JsonIgnore]
        public User? Cashier { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal SubTotal { get; set; }

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal Discount { get; set; } = 0.00m;

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalPayable { get; set; }

        [Required]
        [StringLength(30)]
        public string PaymentMethod { get; set; } = "Cash";

        [Required]
        [StringLength(20)]
        public string Status { get; set; } = "Completed";

        [Required]
        [StringLength(20)]
        public string SaleChannel { get; set; } = "POS";

        [Required]
        [StringLength(20)]
        public string DeliveryStatus { get; set; } = "Delivered";

        [StringLength(255)]
        public string? ShippingAddress { get; set; }

        [StringLength(100)]
        public string? ShippingCity { get; set; }

        [StringLength(50)]
        public string? TrackingNumber { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? lastUpdated { get; set; }

        public ICollection<SaleDetail> SaleDetails { get; set; } = new List<SaleDetail>();
    }
}