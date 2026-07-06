using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface IProductCategoriesService
    {
        Task<IEnumerable<ProductCategoryListItemDto>> GetProductsCategories();
        Task<ProductCategoryResponseDto> GetProductCategory(int id);
        Task<IActionResult> PutProductCategory(int id, UpdateProductCategoryDto productCategoryDto);
        Task<ActionResult<ProductCategoryResponseDto>> PostProductCategory(CreateProductCategoryDto productCategoryDto);
        Task<IActionResult> DeleteProductCategory(int id);
        bool ProductCategoryExists(int id);
    }
}