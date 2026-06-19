using InventoryAPI.Data;
using InventoryAPI.Models;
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

        public async Task<IEnumerable<ProductCategory>> GetProductsCategories()
        {
            _logger.LogDebug("Obteniendo todas las categorías de productos");
            var categories = await _context.ProductsCategories.ToListAsync();
            _logger.LogInformation("Categorías de productos obtenidas - Count: {Count}", categories.Count);
            return categories;
        }

        public async Task<ProductCategory> GetProductCategory(int id)
        {
            _logger.LogDebug("Obteniendo categoría de producto por ID: {CategoryId}", id);
            var category = await _context.ProductsCategories.FindAsync(id);

            if (category == null)
                _logger.LogWarning("Categoría de producto no encontrada - ID: {CategoryId}", id);
            else
                _logger.LogInformation("Categoría de producto obtenida - ID: {CategoryId}, Name: {Name}", id, category.Name);

            return category;
        }

        public async Task<IActionResult> PutProductCategory(int id, ProductCategory productCategory)
        {
            _logger.LogInformation("Actualizando categoría de producto - ID: {CategoryId}, Name: {Name}", id, productCategory.Name);

            if (id != productCategory.Id_category)
            {
                _logger.LogWarning("ID mismatch al actualizar categoría - RequestID: {RequestId}, CategoryID: {CategoryId}", id, productCategory.Id_category);
                return new BadRequestResult();
            }

            _context.Entry(productCategory).State = EntityState.Modified;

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
                    return new NotFoundResult();
                }
                _logger.LogError("Error de concurrencia actualizando categoría - ID: {CategoryId}", id);
                throw;
            }

            return new NoContentResult();
        }

        public async Task<ActionResult<ProductCategory>> PostProductCategory(ProductCategory productCategory)
        {
            _logger.LogInformation("Creando categoría de producto - Name: {Name}", productCategory.Name);

            _context.ProductsCategories.Add(productCategory);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Categoría de producto creada - ID: {CategoryId}, Name: {Name}", productCategory.Id_category, productCategory.Name);
            return new CreatedAtActionResult("GetProductCategory", "ProductCategories", new { id = productCategory.Id_category }, productCategory);
        }

        public async Task<IActionResult> DeleteProductCategory(int id)
        {
            _logger.LogInformation("Eliminando categoría de producto - ID: {CategoryId}", id);

            var productCategory = await _context.ProductsCategories.FindAsync(id);
            if (productCategory == null)
            {
                _logger.LogWarning("Intento de eliminar categoría inexistente - ID: {CategoryId}", id);
                return new NotFoundResult();
            }

            _logger.LogInformation("Categoría de producto eliminada - ID: {CategoryId}, Name: {Name}", id, productCategory.Name);
            _context.ProductsCategories.Remove(productCategory);
            await _context.SaveChangesAsync();

            return new NoContentResult();
        }

        public bool ProductCategoryExists(int id)
        {
            return _context.ProductsCategories.Any(e => e.Id_category == id);
        }
    }
}