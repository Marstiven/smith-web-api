using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface IProductCategoriesService
    {
        Task<IEnumerable<ProductCategory>> GetProductsCategories();
        Task<ProductCategory> GetProductCategory(int id);
        Task<IActionResult> PutProductCategory(int id, ProductCategory productCategory);
        Task<ActionResult<ProductCategory>> PostProductCategory(ProductCategory productCategory);
        Task<IActionResult> DeleteProductCategory(int id);
        bool ProductCategoryExists(int id);
    }
}