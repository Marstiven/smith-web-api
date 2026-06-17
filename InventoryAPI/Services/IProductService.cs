using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface IProductService
    {
        Task<ActionResult<object>> GetProducts(
            int page,
            int pageSize,
            string? search,
            string? category,
            decimal? minPrice,
            decimal? maxPrice,
            string? sortBy,
            string? sortOrder);
        Task<ActionResult<Product>> GetProduct(int id);
        Task<IActionResult> PutProduct(int id, Product product);
        Task<ActionResult<Product>> PostProduct(Product product);
        Task<IActionResult> DeleteProduct(int id);
        Task<IActionResult> ToggleProduct(int id);
        bool ProductExists(int id);
    }
}
