using InventoryAPI.Data;
using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Services
{
    public class ProductCategoriesService : IProductCategoriesService
    {
        private readonly ApplicationDBContext _context;

        public ProductCategoriesService(ApplicationDBContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ProductCategory>> GetProductsCategories()
        {
            return await _context.ProductsCategories.ToListAsync();
        }

        public async Task<ProductCategory> GetProductCategory(int id)
        {
            return await _context.ProductsCategories.FindAsync(id);
        }

        public async Task<IActionResult> PutProductCategory(int id, ProductCategory productCategory)
        {
            if (id != productCategory.Id_category)
            {
                return new BadRequestResult();
            }

            _context.Entry(productCategory).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductCategoryExists(id))
                {
                    return new NotFoundResult();
                }
                else
                {
                    throw;
                }
            }

            return new NoContentResult();
        }

        public async Task<ActionResult<ProductCategory>> PostProductCategory(ProductCategory productCategory)
        {
            _context.ProductsCategories.Add(productCategory);
            await _context.SaveChangesAsync();

            return new CreatedAtActionResult("GetProductCategory", "ProductCategories", new { id = productCategory.Id_category }, productCategory);
        }

        public async Task<IActionResult> DeleteProductCategory(int id)
        {
            var productCategory = await _context.ProductsCategories.FindAsync(id);
            if (productCategory == null)
            {
                return new NotFoundResult();
            }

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