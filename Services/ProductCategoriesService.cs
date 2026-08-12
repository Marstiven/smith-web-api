using InventoryAPI.Common;
using InventoryAPI.Data;
using InventoryAPI.Models;
using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryAPI.Services
{
    public class ProductCategoriesService : IProductCategoriesService
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<ProductCategoriesService> _logger;

        public ProductCategoriesService(ApplicationDBContext context, ILogger<ProductCategoriesService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IEnumerable<ProductCategoryListItemDto>> GetProductsCategories()
        {
            _logger.LogDebug("Obteniendo todas las categorías de productos");
            var categories = await _context.ProductsCategories
                .Select(c => new ProductCategoryListItemDto
                {
                    Id_category = c.Id_category,
                    Name = c.Name,
                    Description = c.Description,
                    ProductsCount = _context.Products.Count(p => p.ProductCategoryId == c.Id_category)
                })
                .ToListAsync();
            _logger.LogInformation("Categorías de productos obtenidas - Count: {Count}", categories.Count);
            return categories;
        }

        public async Task<ActionResult<ApiResponseDto<ProductCategoryResponseDto>>> GetProductCategory(int id)
        {
            _logger.LogDebug("Obteniendo categoría de producto por ID: {CategoryId}", id);
            var category = await _context.ProductsCategories
                .Where(c => c.Id_category == id)
                .Select(c => new ProductCategoryResponseDto
                {
                    Id_category = c.Id_category,
                    Name = c.Name,
                    Description = c.Description
                })
                .FirstOrDefaultAsync();

            if (category == null)
            {
                _logger.LogWarning("Categoría de producto no encontrada - ID: {CategoryId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<ProductCategoryResponseDto>(
                    Data: null, Success: false, Message: "Categoría no encontrada."
                ));
            }

            _logger.LogInformation("Categoría de producto obtenida - ID: {CategoryId}, Name: {Name}", id, category.Name);
            return new OkObjectResult(new ApiResponseDto<ProductCategoryResponseDto>(
                Data: category, Message: ""
            ));
        }

        public async Task<IActionResult> PutProductCategory(int id, UpdateProductCategoryDto productCategoryDto)
        {
            _logger.LogInformation("Actualizando categoría de producto - ID: {CategoryId}", id);

            var category = await _context.ProductsCategories.FindAsync(id);
            if (category == null)
            {
                _logger.LogWarning("Categoría de producto no encontrada - ID: {CategoryId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Categoría no encontrada."
                ));
            }

            if (!string.IsNullOrWhiteSpace(productCategoryDto.Name)) category.Name = productCategoryDto.Name;
            if (!string.IsNullOrWhiteSpace(productCategoryDto.Description)) category.Description = productCategoryDto.Description;

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Categoría de producto actualizada - ID: {CategoryId}", id);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductCategoryExists(id))
                {
                    _logger.LogWarning("Conflicto de concurrencia - Categoría ya no existe - ID: {CategoryId}", id);
                    return new NotFoundObjectResult(new ApiResponseDto<object>(
                        Data: null, Success: false, Message: "Categoría no encontrada."
                    ));
                }
                _logger.LogError("Error de concurrencia actualizando categoría - ID: {CategoryId}", id);
                throw;
            }

            var response = new ProductCategoryResponseDto
            {
                Id_category = category.Id_category,
                Name = category.Name,
                Description = category.Description
            };

            return new OkObjectResult(new ApiResponseDto<ProductCategoryResponseDto>(
                Data: response, Message: "Categoría actualizada exitosamente."
            ));
        }

        public async Task<ActionResult<ApiResponseDto<ProductCategoryResponseDto>>> PostProductCategory(CreateProductCategoryDto productCategoryDto)
        {
            _logger.LogInformation("Creando categoría de producto - Name: {Name}", productCategoryDto.Name);

            var category = new ProductCategory
            {
                Name = productCategoryDto.Name,
                Description = productCategoryDto.Description
            };

            _context.ProductsCategories.Add(category);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Categoría de producto creada - ID: {CategoryId}, Name: {Name}", category.Id_category, category.Name);

            var response = new ProductCategoryResponseDto
            {
                Id_category = category.Id_category,
                Name = category.Name,
                Description = category.Description
            };

            return new CreatedAtActionResult(
                "GetProductCategory", "ProductCategories",
                new { id = category.Id_category },
                new ApiResponseDto<ProductCategoryResponseDto>(Data: response, Message: "Categoría creada exitosamente.")
            );
        }

        public async Task<IActionResult> DeleteProductCategory(int id)
        {
            _logger.LogInformation("Eliminando categoría de producto - ID: {CategoryId}", id);

            var productCategory = await _context.ProductsCategories.FindAsync(id);
            if (productCategory == null)
            {
                _logger.LogWarning("Intento de eliminar categoría inexistente - ID: {CategoryId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Categoría no encontrada."
                ));
            }

            _context.ProductsCategories.Remove(productCategory);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Categoría de producto eliminada - ID: {CategoryId}, Name: {Name}", id, productCategory.Name);
            return new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: "Categoría eliminada exitosamente."
            ));
        }

        public bool ProductCategoryExists(int id)
        {
            return _context.ProductsCategories.Any(e => e.Id_category == id);
        }
    }
}