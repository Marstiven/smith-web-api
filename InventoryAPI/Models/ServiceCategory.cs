using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryAPI.Models
{
    public class ServiceCategory
    {
        [Key]
        [Column("Id_category")]
        public int Id_category { get; set; }
        [Required(ErrorMessage = "El nombre de la categoria es obligatorio.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }
    }
}
