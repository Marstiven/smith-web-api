using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using InventoryAPI.Common;
using InventoryAPI.Data;
using InventoryAPI.Models;
using InventoryAPI.DTOs;
using InventoryAPI.Hubs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.SignalR;
using System.Globalization;

namespace InventoryAPI.Services
{
    public class ProductService : IProductService
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<ProductService> _logger;
        private readonly IStockService _stockService;
        private readonly IHubContext<NotificationHub> _hubContext;

        public ProductService(ApplicationDBContext context, ILogger<ProductService> logger, IStockService stockService, IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _logger = logger;
            _stockService = stockService;
            _hubContext = hubContext;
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

            _logger.LogDebug("Obteniendo productos - Page: {Page}, PageSize: {PageSize}, Search: {Search}, Category: {Category}", page, pageSize, search, category);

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

            _logger.LogInformation("Productos obtenidos - Count: {Count}, Total: {Total}", products.Count, total);
            return new OkObjectResult(new { items = products, total });
        }

        public async Task<ActionResult<ApiResponseDto<ProductResponseDto>>> GetProduct(int id)
        {
            _logger.LogDebug("Obteniendo producto por ID: {ProductId}", id);

            var product = await _context.Products
                .Include(p => p.Category)
                .AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                _logger.LogWarning("Producto no encontrado - ID: {ProductId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<ProductResponseDto>(
                    Data: null, Success: false, Message: "El producto no existe en el inventario."
                ));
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

            _logger.LogInformation("Producto obtenido - ID: {ProductId}, Code: {Code}, Name: {Name}", id, product.Code, product.Name);
            return new OkObjectResult(new ApiResponseDto<ProductResponseDto>(
                Data: response, Message: ""
            ));
        }

        public async Task<ActionResult<ApiResponseDto<ProductResponseDto>>> PostProduct(CreateProductDto productDto, int userId)
        {
            _logger.LogInformation("Creando producto - Code: {Code}, Name: {Name}, CategoryId: {CategoryId}", productDto.Code, productDto.Name, productDto.ProductCategoryId);

            if (await _context.Products.AnyAsync(p => p.Code == productDto.Code))
            {
                _logger.LogWarning("Intento de crear producto con código duplicado - Code: {Code}", productDto.Code);
                return new BadRequestObjectResult(new ApiResponseDto<ProductResponseDto>(
                    Data: null, Success: false, Message: "Ya existe un producto con este código."
                ));
            }

            var categoryExists = await _context.ProductsCategories.AnyAsync(c => c.Id_category == productDto.ProductCategoryId);
            if (!categoryExists)
            {
                _logger.LogWarning("Categoría no existe para nuevo producto - CategoryId: {CategoryId}", productDto.ProductCategoryId);
                return new BadRequestObjectResult(new ApiResponseDto<ProductResponseDto>(
                    Data: null, Success: false, Message: "La categoría seleccionada no existe."
                ));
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

            if (productDto.Stock > 0)
            {
                await _stockService.AddStockAsync(product.Id, productDto.Stock, "Initial stock", "ProductCreation", product.Id, userId);
            }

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

            _logger.LogInformation("Producto creado exitosamente - ID: {ProductId}, Code: {Code}", product.Id, product.Code);
            return new CreatedAtActionResult(
                nameof(GetProduct), "Products",
                new { id = product.Id },
                new ApiResponseDto<ProductResponseDto>(Data: response, Message: "Producto creado exitosamente.")
            );
        }

        public async Task<IActionResult> PutProduct(int id, UpdateProductDto productDto)
        {
            _logger.LogInformation("Actualizando producto - ID: {ProductId}", id);

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                _logger.LogWarning("Intento de actualizar producto inexistente - ID: {ProductId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "El producto no existe."
                ));
            }

            var oldPrice = product.Price;
            var oldIsActive = product.IsActive;

            var changes = new List<string>();

            if (!string.IsNullOrWhiteSpace(productDto.Code) && productDto.Code != product.Code)
            {
                if (await _context.Products.AnyAsync(p => p.Code == productDto.Code))
                {
                    _logger.LogWarning("Código duplicado al actualizar producto - ID: {ProductId}, Code: {Code}", id, productDto.Code);
                    return new BadRequestObjectResult(new ApiResponseDto<object>(
                        Data: null, Success: false, Message: "Ya existe un producto con este código."
                    ));
                }
                product.Code = productDto.Code;
                changes.Add($"Code: {productDto.Code}");
            }

            if (!string.IsNullOrWhiteSpace(productDto.Name))
            {
                product.Name = productDto.Name;
                changes.Add($"Name: {productDto.Name}");
            }

            if (productDto.Description != null)
            {
                product.Description = productDto.Description;
                changes.Add("Description updated");
            }

            if (productDto.ImageUrl != null)
            {
                product.ImageUrl = productDto.ImageUrl;
                changes.Add("ImageUrl updated");
            }

            if (productDto.ProductCategoryId.HasValue)
            {
                var categoryExists = await _context.ProductsCategories.AnyAsync(c => c.Id_category == productDto.ProductCategoryId.Value);
                if (!categoryExists)
                {
                    _logger.LogWarning("Categoría no existe al actualizar producto - ID: {ProductId}, CategoryId: {CategoryId}", id, productDto.ProductCategoryId.Value);
                    return new BadRequestObjectResult(new ApiResponseDto<object>(
                        Data: null, Success: false, Message: "La categoría seleccionada no existe."
                    ));
                }
                product.ProductCategoryId = productDto.ProductCategoryId.Value;
                changes.Add($"CategoryId: {productDto.ProductCategoryId.Value}");
            }

            if (productDto.Price.HasValue)
            {
                if (productDto.Price.Value <= 0)
                    return new BadRequestObjectResult(new ApiResponseDto<object>(
                        Data: null, Success: false, Message: "El precio debe ser mayor a 0."
                    ));
                product.Price = productDto.Price.Value;
                changes.Add($"Price: {productDto.Price.Value}");
            }

            if (productDto.CostPrice.HasValue)
            {
                if (productDto.CostPrice.Value < 0)
                    return new BadRequestObjectResult(new ApiResponseDto<object>(
                        Data: null, Success: false, Message: "El costo no puede ser negativo."
                    ));
                product.CostPrice = productDto.CostPrice.Value;
                changes.Add($"CostPrice: {productDto.CostPrice.Value}");
            }

            if (productDto.MinStock.HasValue)
            {
                if (productDto.MinStock.Value < 0)
                    return new BadRequestObjectResult(new ApiResponseDto<object>(
                        Data: null, Success: false, Message: "El stock mínimo no puede ser negativo."
                    ));
                product.MinStock = productDto.MinStock.Value;
                changes.Add($"MinStock: {productDto.MinStock.Value}");
            }

            if (productDto.IsActive.HasValue)
            {
                product.IsActive = productDto.IsActive.Value;
                changes.Add($"IsActive: {productDto.IsActive.Value}");
            }

            product.lastUpdated = DateTime.UtcNow;

            _context.Entry(product).State = EntityState.Modified;
            _context.Entry(product).Property(p => p.CreatedAt).IsModified = false;

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Producto actualizado - ID: {ProductId}, Changes: {Changes}", id, string.Join(", ", changes));

                var affectedUserIds = await _context.CartItems
                    .Where(c => c.ProductId == id)
                    .Select(c => c.UserId)
                    .Distinct()
                    .ToListAsync();

                if (affectedUserIds.Count > 0)
                {
                    if (productDto.Price.HasValue && productDto.Price.Value != oldPrice)
                    {
                        await _hubContext.Clients.All.SendAsync("CartProductPriceChanged", new
                        {
                            productId = id,
                            productName = product.Name,
                            oldPrice = oldPrice,
                            newPrice = product.Price,
                            userIds = affectedUserIds
                        });
                    }

                    if (oldIsActive && !product.IsActive)
                    {
                        await _hubContext.Clients.All.SendAsync("CartProductDisabled", new
                        {
                            productId = id,
                            productName = product.Name,
                            userIds = affectedUserIds
                        });
                    }
                }
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ProductExists(id))
                {
                    _logger.LogWarning("Conflicto de concurrencia - Producto ya no existe - ID: {ProductId}", id);
                    return new NotFoundObjectResult(new ApiResponseDto<object>(
                        Data: null, Success: false, Message: "El producto que intenta actualizar ya no existe."
                    ));
                }
                _logger.LogError("Error de concurrencia actualizando producto - ID: {ProductId}", id);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al procesar actualización de producto o notificación SignalR {ProductId}", id);
            }

            return new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: "Producto actualizado exitosamente."
            ));
        }

        public async Task<IActionResult> DeleteProduct(int id)
        {
            _logger.LogInformation("Eliminando producto - ID: {ProductId}", id);

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                _logger.LogWarning("Intento de eliminar producto inexistente - ID: {ProductId}", id);
                return new NotFoundObjectResult(new { message = "No se puede eliminar un producto inexistente." });
            }

            var hasSales = await _context.SaleDetails.AnyAsync(sd => sd.ProductId == id);
            if (hasSales)
            {
                product.IsActive = false;
                product.lastUpdated = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                var affectedUserIds = await _context.CartItems
                    .Where(c => c.ProductId == id)
                    .Select(c => c.UserId)
                    .Distinct()
                    .ToListAsync();

                if (affectedUserIds.Count > 0)
                {
                    await _hubContext.Clients.All.SendAsync("CartProductDisabled", new
                    {
                        productId = id,
                        productName = product.Name,
                        userIds = affectedUserIds
                    });
                }

                _logger.LogWarning("Producto desactivado (tiene ventas asociadas) - ID: {ProductId}, Code: {Code}", id, product.Code);
                return new OkObjectResult(new { message = "El producto tiene ventas asociadas. Se ha desactivado en lugar de eliminar." });
            }

            var affectedUserIdsDel = await _context.CartItems
                .Where(c => c.ProductId == id)
                .Select(c => c.UserId)
                .Distinct()
                .ToListAsync();

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            if (affectedUserIdsDel.Count > 0)
            {
                await _hubContext.Clients.All.SendAsync("CartProductDisabled", new
                {
                    productId = id,
                    productName = product.Name,
                    userIds = affectedUserIdsDel
                });
            }

            _logger.LogInformation("Producto eliminado permanentemente - ID: {ProductId}, Code: {Code}", id, product.Code);
            return new NoContentResult();
        }

        public async Task<IActionResult> ToggleProduct(int id)
        {
            _logger.LogInformation("Toggling producto - ID: {ProductId}", id);

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                _logger.LogWarning("Intento de toggle producto inexistente - ID: {ProductId}", id);
                return new NotFoundObjectResult(new { message = "Producto no encontrado." });
            }

            var previousState = product.IsActive;
            product.IsActive = !product.IsActive;
            product.lastUpdated = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var affectedUserIds = await _context.CartItems
                .Where(c => c.ProductId == id)
                .Select(c => c.UserId)
                .Distinct()
                .ToListAsync();

            if (affectedUserIds.Count > 0 && previousState && !product.IsActive)
            {
                await _hubContext.Clients.All.SendAsync("CartProductDisabled", new
                {
                    productId = id,
                    productName = product.Name,
                    userIds = affectedUserIds
                });
            }

            _logger.LogInformation("Producto toggled - ID: {ProductId}, Code: {Code}, Previous: {Previous}, New: {New}", id, product.Code, previousState, product.IsActive);
            return new OkObjectResult(new { message = $"Producto {(product.IsActive ? "activado" : "desactivado")} correctamente.", isActive = product.IsActive });
        }

        public async Task<IActionResult> AdjustStock(int id, AdjustStockDto dto, int userId)
        {
            _logger.LogInformation("Ajustando stock - ProductID: {ProductId}, Quantity: {Quantity}, UserID: {UserId}, Reason: {Reason}", id, dto.Quantity, userId, dto.Reason);

            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                _logger.LogWarning("Intento de ajustar stock de producto inexistente - ID: {ProductId}", id);
                return new NotFoundObjectResult(new { message = "Producto no encontrado." });
            }

            if (dto.Quantity == 0)
            {
                return new BadRequestObjectResult(new { message = "La cantidad debe ser diferente de cero." });
            }

            try
            {
                if (dto.Quantity > 0)
                {
                    await _stockService.AddStockAsync(id, dto.Quantity, dto.Reason, dto.ReferenceType, dto.ReferenceId, userId);
                }
                else
                {
                    await _stockService.RemoveStockAsync(id, Math.Abs(dto.Quantity), dto.Reason, dto.ReferenceType, dto.ReferenceId, userId);
                }
            }
            catch (KeyNotFoundException)
            {
                return new NotFoundObjectResult(new { message = "Producto no encontrado." });
            }
            catch (InvalidOperationException ex)
            {
                return new BadRequestObjectResult(new { message = ex.Message });
            }

            await _context.Entry(product).ReloadAsync();

            _logger.LogInformation("Stock ajustado - ProductID: {ProductId}, Code: {Code}, NewStock: {NewStock}", id, product.Code, product.Stock);

            return new OkObjectResult(new
            {
                message = $"Stock ajustado correctamente. Stock nuevo: {product.Stock}",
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
            _logger.LogDebug("Obteniendo movimientos de stock - ProductID: {ProductId}, Page: {Page}, PageSize: {PageSize}", productId, page, pageSize);

            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var productExists = await _context.Products.AnyAsync(p => p.Id == productId);
            if (!productExists)
            {
                _logger.LogWarning("Intento de obtener movimientos de producto inexistente - ID: {ProductId}", productId);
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

            _logger.LogInformation("Movimientos de stock obtenidos - ProductID: {ProductId}, Count: {Count}, Total: {Total}", productId, movements.Count, total);
            return new OkObjectResult(new { items = movements, total });
        }

        public async Task<ActionResult<BatchImportResult>> ImportProducts(IFormFile file, int userId)
        {
            _logger.LogInformation("Importando productos desde archivo - FileName: {FileName}, Size: {Size}", file.FileName, file.Length);

            if (file == null || file.Length == 0)
                return new BadRequestObjectResult(new { message = "El archivo está vacío." });

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (ext != ".csv" && ext != ".xlsx")
                return new BadRequestObjectResult(new { message = "Formato no soportado. Use .csv o .xlsx." });

            var parser = new FileParserService();
            List<Dictionary<string, string>> rows;

            try
            {
                rows = parser.Parse(file);
            }
            catch (Exception ex)
            {
                return new BadRequestObjectResult(new { message = $"Error al leer el archivo: {ex.Message}" });
            }

            if (rows.Count == 0)
                return new BadRequestObjectResult(new { message = "El archivo no contiene datos." });

            var errors = new List<ImportError>();
            var createdProducts = new List<Product>();
            var categories = await _context.ProductsCategories.ToListAsync();
            var existingCodes = (await _context.Products.Select(p => p.Code).ToListAsync()).ToHashSet();
            const int batchSize = 50;

            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var rowNum = i + 2;

                try
                {
                    var code = row.GetValueOrDefault("Code", string.Empty);
                    if (string.IsNullOrWhiteSpace(code))
                    {
                        errors.Add(new ImportError { Row = rowNum, Message = "Code es obligatorio." });
                        continue;
                    }
                    if (existingCodes.Contains(code))
                    {
                        errors.Add(new ImportError { Row = rowNum, Message = $"El código '{code}' ya existe." });
                        continue;
                    }

                    var name = row.GetValueOrDefault("Name", string.Empty);
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        errors.Add(new ImportError { Row = rowNum, Message = "Name es obligatorio." });
                        continue;
                    }

                    var categoryName = row.GetValueOrDefault("CategoryName", string.Empty);
                    if (string.IsNullOrWhiteSpace(categoryName))
                    {
                        errors.Add(new ImportError { Row = rowNum, Message = "CategoryName es obligatorio." });
                        continue;
                    }
                    var category = categories.FirstOrDefault(c => c.Name.Equals(categoryName, StringComparison.OrdinalIgnoreCase));
                    if (category == null)
                    {
                        errors.Add(new ImportError { Row = rowNum, Message = $"Categoría '{categoryName}' no encontrada." });
                        continue;
                    }

                    if (!decimal.TryParse(row.GetValueOrDefault("Price"), NumberStyles.Any, CultureInfo.InvariantCulture, out var price) || price <= 0)
                    {
                        errors.Add(new ImportError { Row = rowNum, Message = "Price debe ser un número mayor a 0." });
                        continue;
                    }

                    if (!int.TryParse(row.GetValueOrDefault("Stock"), NumberStyles.Any, CultureInfo.InvariantCulture, out var stock) || stock < 0)
                    {
                        errors.Add(new ImportError { Row = rowNum, Message = "Stock debe ser un número entero >= 0." });
                        continue;
                    }

                    decimal costPrice = 0;
                    if (!string.IsNullOrWhiteSpace(row.GetValueOrDefault("CostPrice")))
                    {
                        decimal.TryParse(row.GetValueOrDefault("CostPrice"), NumberStyles.Any, CultureInfo.InvariantCulture, out costPrice);
                    }

                    int minStock = 3;
                    if (!string.IsNullOrWhiteSpace(row.GetValueOrDefault("MinStock")))
                    {
                        int.TryParse(row.GetValueOrDefault("MinStock"), NumberStyles.Any, CultureInfo.InvariantCulture, out minStock);
                    }

                    var product = new Product
                    {
                        Code = code,
                        Name = name,
                        Description = row.GetValueOrDefault("Description"),
                        ImageUrl = null,
                        ProductCategoryId = category.Id_category,
                        Price = price,
                        CostPrice = costPrice,
                        Stock = stock,
                        MinStock = minStock,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow
                    };

                    _context.Products.Add(product);
                    createdProducts.Add(product);
                    existingCodes.Add(code);
                }
                catch (Exception ex)
                {
                    errors.Add(new ImportError { Row = rowNum, Message = $"Error inesperado: {ex.Message}" });
                }

                if ((i + 1) % batchSize == 0 || i == rows.Count - 1)
                {
                    await _context.SaveChangesAsync();

                    foreach (var p in createdProducts)
                    {
                        await _stockService.AddStockAsync(p.Id, p.Stock, "Initial stock", "ProductCreation", p.Id, userId);
                    }
                    createdProducts.Clear();
                }
            }

            _logger.LogInformation("Importación de productos completada - Total: {Total}, Created: {Created}, Failed: {Failed}", rows.Count, rows.Count - errors.Count, errors.Count);

            return new OkObjectResult(new BatchImportResult
            {
                Total = rows.Count,
                Created = rows.Count - errors.Count,
                Failed = errors.Count,
                Errors = errors,
                EntityType = "Product"
            });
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