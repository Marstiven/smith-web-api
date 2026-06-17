using InventoryAPI.Data;
using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Services
{
    public class ProductService : IProductService
    {
        private readonly ApplicationDBContext _context;

        public ProductService(ApplicationDBContext context)
        {
            _context = context;
        }

        public async Task<ActionResult<object>> GetProducts(
            int page,
            int pageSize,
            string? search,
            string? category,
            decimal? minPrice,
            decimal? maxPrice,
            string? sortBy,
            string? sortOrder)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 10;

            var query = _context.Products.Include(p => p.Category).AsNoTracking().AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(p => p.Name.Contains(search));

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(p => p.Category != null && p.Category.Name == category);
            }

            if (minPrice.HasValue)
                query = query.Where(p => p.Price >= minPrice.Value);

            if (maxPrice.HasValue)
                query = query.Where(p => p.Price <= maxPrice.Value);

            bool isDesc = !string.IsNullOrWhiteSpace(sortOrder) && sortOrder.ToLower() == "desc";

            string sortField = string.IsNullOrWhiteSpace(sortBy) ? "name" : sortBy.ToLower();

            query = sortField switch
            {
                "price" => isDesc ? query.OrderByDescending(p => p.Price) : query.OrderBy(p => p.Price),
                "category" => isDesc ? query.OrderByDescending(p => p.Category!.Name) : query.OrderBy(p => p.Category!.Name),
                _ => isDesc ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name)
            };

            var total = await query.CountAsync();
            var products = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new OkObjectResult(new { items = products, total });
        }

        public async Task<ActionResult<Product>> GetProduct(int id)
        {
            var product = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return new NotFoundObjectResult(new { message = "El producto no existe en el inventario del sal�n." });
            }

            return new OkObjectResult(product);
        }

        public async Task<IActionResult> PutProduct(int id, Product product)
        {
            if (id != product.Id)
            {
                return new BadRequestObjectResult(new { message = "El ID del producto no coincide." });
            }

            _context.Entry(product).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductExists(id))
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

        public async Task<ActionResult<Product>> PostProduct(Product product)
        {
            if (!ValidateProduct(product))
            {
                return new BadRequestObjectResult(new { message = "Datos de producto inv�lidos." });
            }

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return new CreatedAtActionResult(nameof(GetProduct), "Products", new { id = product.Id }, product);
        }

        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return new NotFoundObjectResult(new { message = "No se puede eliminar un producto inexistente." });
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return new NoContentResult();
        }

        public async Task<IActionResult> ToggleProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
                return new NotFoundResult();

            product.IsActive = !product.IsActive;
            product.lastUpdated = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return new OkObjectResult(product);
        }

        public bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }

        private bool ValidateProduct(Product product)
        {
            if (string.IsNullOrWhiteSpace(product.Name)) return false;
            if (product.Price <= 0) return false;
            if (product.ProductCategoryId <= 0) return false;
            return true;
        }
    }
}
