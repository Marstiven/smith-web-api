using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace InventoryAPI.Models
{
    [Table("SaleDetails")]
    public class SaleDetail
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [Column("id_sale")]
        public int SaleId { get; set; }

        [ForeignKey("SaleId")]
        [JsonIgnore]
        public Sale? Sale { get; set; }


        [Column("id_product")]
        public int? ProductId { get; set; }

        [ForeignKey("ProductId")]
        [JsonIgnore]
        public Product? Product { get; set; }

        [Column("id_service")]
        public int? ServiceId { get; set; }

        [ForeignKey("ServiceId")]
        [JsonIgnore]
        public Service? Service { get; set; }

        [Required]
        public int Quantity { get; set; }

        
        [Required]
        [StringLength(150)]
        public string ItemNameSnapshot { get; set; } = string.Empty; 

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal UnitPriceSnapshot { get; set; } 

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal CostPriceSnapshot { get; set; } 

        [Required]
        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalRow { get; set; } 
    }
}