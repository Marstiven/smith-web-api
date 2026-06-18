using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using InventoryAPI.Data;
using InventoryAPI.Models;
using InventoryAPI.DTOs;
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
            {
                query = query.Where(p =>
                    p.Name.Contains(search) ||
                    p.Code.Contains(search) ||
                    (p.Description != null && p.Description.Contains(search)));
            }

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
                "stock" => isDesc ? query.OrderByDescending(p => p.Stock) : query.OrderBy(p => p.Stock),
                "category" => isDesc ? query.OrderByDescending(p => p.Category!.Name) : query.OrderBy(p => p.Category!.Name),
                "code" => isDesc ? query.OrderByDescending(p => p.Code) : query.OrderBy(p => p.Code),
                _ => isDesc ? query.OrderByDescending(p => p.Name) : query.OrderBy(p => p.Name)
            };

            var total = await query.CountAsync();

            var products = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new ProductListItemDto
                {
                    Id = p.Id,
                    Code = p.Code,
                    Name = p.Name,
                    ImageUrl = p.ImageUrl,
                    Price = p.Price,
                    Stock = p.Stock,
                    MinStock = p.MinStock,
                    IsActive = p.IsActive,
                    Category = p.Category != null ? new ProductCategoryDto
                    {
                        Id_category = p.Category.Id_category,
                        Name = p.Category.Name,
                        Description = p.Category.Description
                    } : null
                })
                .ToListAsync();

            return new OkObjectResult(new { items = products, total });
        }

        public async Task<ActionResult<ProductResponseDto>> GetProduct(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return new NotFoundObjectResult(new { message = "El producto no existe en el inventario." });
            }

            var response = new ProductResponseDto
            {
                Id = product.Id,
                Code = product.Code,
                Name = product.Name,
                Description = product.Description,
                ImageUrl = product.ImageUrl,
                ProductCategoryId = product.ProductCategoryId,
                Category = product.Category != null ? new ProductCategoryDto
                {
                    Id_category = product.Category.Id_category,
                    Name = product.Category.Name,
                    Description = product.Category.Description
                } : null,
                Price = product.Price,
                CostPrice = product.CostPrice,
                Stock = product.Stock,
                MinStock = product.MinStock,
                IsActive = product.IsActive,
                CreatedAt = product.CreatedAt,
                lastUpdated = product.lastUpdated
            };

            return new OkObjectResult(response);
        }

        public async Task<ActionResult<ProductResponseDto>> PostProduct(CreateProductDto productDto)
        {
            if (await _context.Products.AnyAsync(p => p.Code == productDto.Code))
            {
                return new BadRequestObjectResult(new { message = "Ya existe un producto con este código." });
            }

            var categoryExists = await _context.ProductsCategories.AnyAsync(c => c.Id_category == productDto.ProductCategoryId);
            if (!categoryExists)
            {
                return new BadRequestObjectResult(new { message = "La categoría seleccionada no existe." });
            }

            var product = new Product
            {
                Code = productDto.Code,
                Name = productDto.Name,
                Description = productDto.Description,
                ImageUrl = productDto.ImageUrl,
                ProductCategoryId = productDto.ProductCategoryId,
                Price = productDto.Price,
                CostPrice = productDto.CostPrice,
                Stock = productDto.Stock,
                MinStock = productDto.MinStock,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            await _context.Entry(product).Reference(p => p.Category).LoadAsync();

            var response = new ProductResponseDto
            {
                Id = product.Id,
                Code = product.Code,
                Name = product.Name,
                Description = product.Description,
                ImageUrl = product.ImageUrl,
                ProductCategoryId = product.ProductCategoryId,
                Category = product.Category != null ? new ProductCategoryDto
                {
                    Id_category = product.Category.Id_category,
                    Name = product.Category.Name,
                    Description = product.Category.Description
                } : null,
                Price = product.Price,
                CostPrice = product.CostPrice,
                Stock = product.Stock,
                MinStock = product.MinStock,
                IsActive = product.IsActive,
                CreatedAt = product.CreatedAt,
                lastUpdated = product.lastUpdated
            };

            return new CreatedAtActionResult(nameof(GetProduct), "Products", new { id = product.Id }, response);
        }

        public async Task<IActionResult> PutProduct(int id, UpdateProductDto productDto)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return new NotFoundObjectResult(new { message = "El producto no existe." });
            }

            if (!string.IsNullOrWhiteSpace(productDto.Code) && productDto.Code != product.Code)
            {
                if (await _context.Products.AnyAsync(p => p.Code == productDto.Code))
                {
                    return new BadRequestObjectResult(new { message = "Ya existe un producto con este código." });
                }
                product.Code = productDto.Code;
            }

            if (!string.IsNullOrWhiteSpace(productDto.Name))
                product.Name = productDto.Name;

            if (productDto.Description != null)
                product.Description = productDto.Description;

            if (productDto.ImageUrl != null)
                product.ImageUrl = productDto.ImageUrl;

            if (productDto.ProductCategoryId.HasValue)
            {
                var categoryExists = await _context.ProductsCategories.AnyAsync(c => c.Id_category == productDto.ProductCategoryId.Value);
                if (!categoryExists)
                {
                    return new BadRequestObjectResult(new { message = "La categoría seleccionada no existe." });
                }
                product.ProductCategoryId = productDto.ProductCategoryId.Value;
            }

            if (productDto.Price.HasValue)
            {
                if (productDto.Price.Value <= 0)
                    return new BadRequestObjectResult(new { message = "El precio debe ser mayor a 0." });
                product.Price = productDto.Price.Value;
            }

            if (productDto.CostPrice.HasValue)
            {
                if (productDto.CostPrice.Value < 0)
                    return new BadRequestObjectResult(new { message = "El costo no puede ser negativo." });
                product.CostPrice = productDto.CostPrice.Value;
            }

            if (productDto.Stock.HasValue)
            {
                if (productDto.Stock.Value < 0)
                    return new BadRequestObjectResult(new { message = "El stock no puede ser negativo." });
                product.Stock = productDto.Stock.Value;
            }

            if (productDto.MinStock.HasValue)
            {
                if (productDto.MinStock.Value < 0)
                    return new BadRequestObjectResult(new { message = "El stock mínimo no puede ser negativo." });
                product.MinStock = productDto.MinStock.Value;
            }

            if (productDto.IsActive.HasValue)
                product.IsActive = productDto.IsActive.Value;

            product.lastUpdated = DateTime.UtcNow;

            _context.Entry(product).State = EntityState.Modified;
            _context.Entry(product).Property(p => p.CreatedAt).IsModified = false;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductExists(id))
                {
                    return new NotFoundObjectResult(new { message = "El producto que intenta actualizar ya no existe." });
                }
                throw;
            }

            return new NoContentResult();
        }

        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return new NotFoundObjectResult(new { message = "No se puede eliminar un producto inexistente." });
            }

            var hasSales = await _context.SaleDetails.AnyAsync(sd => sd.ProductId == id);
            if (hasSales)
            {
                product.IsActive = false;
                product.lastUpdated = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                return new OkObjectResult(new { message = "El producto tiene ventas asociadas. Se ha desactivado en lugar de eliminar." });
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return new NoContentResult();
        }

        public async Task<IActionResult> ToggleProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return new NotFoundObjectResult(new { message = "Producto no encontrado." });
            }

            product.IsActive = !product.IsActive;
            product.lastUpdated = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            return new OkObjectResult(new { message = $"Producto {(product.IsActive ? "activado" : "desactivado")} correctamente.", isActive = product.IsActive });
        }

        public async Task<IActionResult> AdjustStock(int id, AdjustStockDto dto, int userId)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return new NotFoundObjectResult(new { message = "Producto no encontrado." });
            }

            var previousStock = product.Stock;
            var newStock = previousStock + dto.Quantity;

            if (newStock < 0)
            {
                return new BadRequestObjectResult(new { message = $"Stock insuficiente. Stock actual: {previousStock}, intentando reducir: {Math.Abs(dto.Quantity)}" });
            }

            product.Stock = newStock;
            product.lastUpdated = DateTime.UtcNow;

            var movement = new StockMovement
            {
                ProductId = product.Id,
                Type = dto.Quantity > 0 ? "In" : "Out",
                Quantity = Math.Abs(dto.Quantity),
                PreviousStock = previousStock,
                NewStock = newStock,
                Reason = dto.Reason,
                ReferenceId = dto.ReferenceId,
                ReferenceType = dto.ReferenceType,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.StockMovements.Add(movement);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductExists(id))
                {
                    return new NotFoundObjectResult(new { message = "El producto ya no existe." });
                }
                throw;
            }

            return new OkObjectResult(new
            {
                message = $"Stock ajustado correctamente. Stock anterior: {previousStock}, Stock nuevo: {newStock}",
                product = new
                {
                    product.Id,
                    product.Code,
                    product.Name,
                    product.Stock,
                    product.MinStock,
                    IsLowStock = product.Stock <= product.MinStock,
                    IsOutOfStock = product.Stock == 0
                }
            });
        }

        public async Task<ActionResult<object>> GetStockMovements(int productId, int page, int pageSize)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var productExists = await _context.Products.AnyAsync(p => p.Id == productId);
            if (!productExists)
            {
                return new NotFoundObjectResult(new { message = "Producto no encontrado." });
            }

            var query = _context.StockMovements
                .Include(sm => sm.User)
                .AsNoTracking()
                .Where(sm => sm.ProductId == productId)
                .OrderByDescending(sm => sm.CreatedAt);

            var total = await query.CountAsync();

            var movements = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(sm => new StockMovementDto
                {
                    Id = sm.Id,
                    ProductId = sm.ProductId,
                    ProductCode = sm.Product != null ? sm.Product.Code : "",
                    ProductName = sm.Product != null ? sm.Product.Name : "",
                    Type = sm.Type,
                    Quantity = sm.Quantity,
                    PreviousStock = sm.PreviousStock,
                    NewStock = sm.NewStock,
                    Reason = sm.Reason,
                    ReferenceId = sm.ReferenceId,
                    ReferenceType = sm.ReferenceType,
                    UserId = sm.UserId,
                    UserName = sm.User != null ? $"{sm.User.Name} {sm.User.LastName}" : "",
                    CreatedAt = sm.CreatedAt
                })
                .ToListAsync();

            return new OkObjectResult(new { items = movements, total });
        }

        public bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }

        private bool ValidateProduct(Product product)
        {
            if (string.IsNullOrWhiteSpace(product.Name)) return false;
            if (string.IsNullOrWhiteSpace(product.Code)) return false;
            if (product.Price <= 0) return false;
            if (product.CostPrice < 0) return false;
            if (product.Stock < 0) return false;
            if (product.MinStock < 0) return false;
            if (product.ProductCategoryId <= 0) return false;
            return true;
        }
    }
}