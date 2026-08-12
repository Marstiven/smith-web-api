using InventoryAPI.Common;
using InventoryAPI.Models;
using InventoryAPI.DTOs;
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
        Task<ActionResult<ApiResponseDto<ProductResponseDto>>> GetProduct(int id);
        Task<IActionResult> PutProduct(int id, UpdateProductDto productDto);
        Task<ActionResult<ApiResponseDto<ProductResponseDto>>> PostProduct(CreateProductDto productDto, int userId);
        Task<IActionResult> DeleteProduct(int id);
        Task<IActionResult> ToggleProduct(int id);
        Task<IActionResult> AdjustStock(int id, AdjustStockDto dto, int userId);
        Task<ActionResult<object>> GetStockMovements(int productId, int page, int pageSize);
        Task<ActionResult<BatchImportResult>> ImportProducts(IFormFile file, int userId);
        bool ProductExists(int id);
    }
}
