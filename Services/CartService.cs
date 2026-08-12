using InventoryAPI.Common;
using InventoryAPI.Data;
using InventoryAPI.DTOs;
using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryAPI.Services
{
    public class CartService : ICartService
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<CartService> _logger;
        private readonly IStockService _stockService;

        public CartService(ApplicationDBContext context, ILogger<CartService> logger, IStockService stockService)
        {
            _context = context;
            _logger = logger;
            _stockService = stockService;
        }

        public async Task<ActionResult<ApiResponseDto<CartResponseDto>>> GetCart(int userId)
        {
            _logger.LogDebug("Obteniendo carrito - UserId: {UserId}", userId);

            var items = await _context.CartItems
                .Include(c => c.Product)
                    .ThenInclude(p => p.Category)
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .ToListAsync();

            var response = BuildCartResponse(items);
            _logger.LogInformation("Carrito obtenido - UserId: {UserId}, Items: {Count}", userId, response.ItemsCount);
            return new OkObjectResult(new ApiResponseDto<CartResponseDto>(
                Data: response, Message: ""
            ));
        }

        public async Task<ActionResult<ApiResponseDto<CartItemResponseDto>>> AddToCart(int userId, AddToCartDto dto)
        {
            _logger.LogInformation("Agregando al carrito - UserId: {UserId}, ProductId: {ProductId}, Quantity: {Quantity}",
                userId, dto.ProductId, dto.Quantity);

            var product = await _context.Products.AsNoTracking()
                .FirstOrDefaultAsync(p => p.Id == dto.ProductId);

            if (product == null)
            {
                _logger.LogWarning("Producto no encontrado al agregar al carrito - ProductId: {ProductId}", dto.ProductId);
                return new NotFoundObjectResult(new ApiResponseDto<CartItemResponseDto>(
                    Data: null, Success: false, Message: "Producto no encontrado."
                ));
            }

            if (!product.IsActive)
            {
                _logger.LogWarning("Producto inactivo al agregar al carrito - ProductId: {ProductId}", dto.ProductId);
                return new BadRequestObjectResult(new ApiResponseDto<CartItemResponseDto>(
                    Data: null, Success: false, Message: "El producto no está disponible."
                ));
            }

            var existingItem = await _context.CartItems
                .FirstOrDefaultAsync(c => c.UserId == userId && c.ProductId == dto.ProductId);

            if (existingItem != null)
            {
                existingItem.Quantity += dto.Quantity;
                _logger.LogDebug("Cantidad incrementada - ItemId: {ItemId}, NewQuantity: {Quantity}", existingItem.Id, existingItem.Quantity);
            }
            else
            {
                existingItem = new CartItem
                {
                    UserId = userId,
                    ProductId = dto.ProductId,
                    Quantity = dto.Quantity
                };
                _context.CartItems.Add(existingItem);
            }

            await _context.SaveChangesAsync();

            await _context.Entry(existingItem).Reference(c => c.Product).LoadAsync();

            _logger.LogInformation("Producto agregado al carrito - UserId: {UserId}, ItemId: {ItemId}", userId, existingItem.Id);
            return new OkObjectResult(new ApiResponseDto<CartItemResponseDto>(
                Data: BuildItemResponse(existingItem), Message: "Producto agregado al carrito."
            ));
        }

        public async Task<IActionResult> UpdateQuantity(int userId, int itemId, UpdateCartItemDto dto)
        {
            _logger.LogInformation("Actualizando cantidad - ItemId: {ItemId}, Quantity: {Quantity}", itemId, dto.Quantity);

            var item = await _context.CartItems
                .FirstOrDefaultAsync(c => c.Id == itemId && c.UserId == userId);

            if (item == null)
            {
                _logger.LogWarning("Item del carrito no encontrado - ItemId: {ItemId}", itemId);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Item del carrito no encontrado."
                ));
            }

            item.Quantity = dto.Quantity;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Cantidad actualizada - ItemId: {ItemId}, NewQuantity: {Quantity}", itemId, dto.Quantity);
            return new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: "Cantidad actualizada."
            ));
        }

        public async Task<IActionResult> RemoveItem(int userId, int itemId)
        {
            _logger.LogInformation("Eliminando item del carrito - ItemId: {ItemId}", itemId);

            var item = await _context.CartItems
                .FirstOrDefaultAsync(c => c.Id == itemId && c.UserId == userId);

            if (item == null)
            {
                _logger.LogWarning("Item del carrito no encontrado para eliminar - ItemId: {ItemId}", itemId);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Item del carrito no encontrado."
                ));
            }

            _context.CartItems.Remove(item);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Item eliminado del carrito - ItemId: {ItemId}", itemId);
            return new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: "Item eliminado del carrito."
            ));
        }

        public async Task<IActionResult> ClearCart(int userId)
        {
            _logger.LogInformation("Limpiando carrito - UserId: {UserId}", userId);

            var items = await _context.CartItems
                .Where(c => c.UserId == userId)
                .ToListAsync();

            if (!items.Any())
            {
                _logger.LogDebug("Carrito ya vacío - UserId: {UserId}", userId);
                return new OkObjectResult(new ApiResponseDto<object>(
                    Data: null, Message: "El carrito ya está vacío."
                ));
            }

            _context.CartItems.RemoveRange(items);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Carrito limpiado - UserId: {UserId}, ItemsRemoved: {Count}", userId, items.Count);
            return new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: "Carrito limpiado exitosamente."
            ));
        }

        public async Task<ActionResult<ApiResponseDto<int>>> GetCartCount(int userId)
        {
            var count = await _context.CartItems
                .AsNoTracking()
                .Where(c => c.UserId == userId)
                .SumAsync(c => c.Quantity);

            return new OkObjectResult(new ApiResponseDto<int>(
                Data: count, Message: ""
            ));
        }

        public async Task<ActionResult<ApiResponseDto<SaleResponseDto>>> Checkout(int userId, CreateSaleDto saleInfo)
        {
            _logger.LogInformation("Procesando checkout - UserId: {UserId}", userId);

            var cartItems = await _context.CartItems
                .Include(c => c.Product)
                .Where(c => c.UserId == userId)
                .ToListAsync();

            if (!cartItems.Any())
            {
                _logger.LogWarning("Checkout con carrito vacío - UserId: {UserId}", userId);
                return new BadRequestObjectResult(new ApiResponseDto<SaleResponseDto>(
                    Data: null, Success: false, Message: "El carrito está vacío."
                ));
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var sale = new Sale
                {
                    InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}-{new Random().Next(1000, 9999)}",
                    CashierId = userId,
                    CustomerId = saleInfo.CustomerId,
                    PaymentMethod = saleInfo.PaymentMethod,
                    SaleChannel = saleInfo.SaleChannel,
                    DeliveryStatus = "Pending",
                    ShippingAddress = saleInfo.ShippingAddress,
                    ShippingCity = saleInfo.ShippingCity,
                    TrackingNumber = saleInfo.TrackingNumber,
                    Discount = 0,
                    CreatedAt = DateTime.UtcNow,
                    SaleDetails = new List<SaleDetail>()
                };

                decimal subTotal = 0;

                foreach (var cartItem in cartItems)
                {
                    if (cartItem.Product == null)
                    {
                        await transaction.RollbackAsync();
                        return new BadRequestObjectResult(new ApiResponseDto<SaleResponseDto>(
                            Data: null, Success: false, Message: $"Producto ID {cartItem.ProductId} no encontrado."
                        ));
                    }

                    if (!cartItem.Product.IsActive)
                    {
                        await transaction.RollbackAsync();
                        return new BadRequestObjectResult(new ApiResponseDto<SaleResponseDto>(
                            Data: null, Success: false, Message: $"El producto '{cartItem.Product.Name}' no está disponible."
                        ));
                    }

                    if (cartItem.Product.Stock < cartItem.Quantity)
                    {
                        await transaction.RollbackAsync();
                        return new BadRequestObjectResult(new ApiResponseDto<SaleResponseDto>(
                            Data: null, Success: false, Message: $"Stock insuficiente para '{cartItem.Product.Name}'. Disponible: {cartItem.Product.Stock}"
                        ));
                    }

                    var detail = new SaleDetail
                    {
                        ProductId = cartItem.ProductId,
                        Quantity = cartItem.Quantity,
                        UnitPriceSnapshot = cartItem.Product.Price,
                        CostPriceSnapshot = cartItem.Product.CostPrice,
                        ItemNameSnapshot = cartItem.Product.Name,
                        TotalRow = cartItem.Product.Price * cartItem.Quantity
                    };

                    subTotal += detail.TotalRow;
                    sale.SaleDetails.Add(detail);
                }

                sale.SubTotal = subTotal;
                sale.TotalPayable = subTotal - sale.Discount;

                _context.Sales.Add(sale);
                await _context.SaveChangesAsync();

                foreach (var cartItem in cartItems)
                {
                    await _stockService.RemoveStockAsync(cartItem.ProductId, cartItem.Quantity, "Sale", "Sale", sale.Id, userId);
                }

                _context.CartItems.RemoveRange(cartItems);
                await _context.SaveChangesAsync();

                await transaction.CommitAsync();

                _logger.LogInformation("Checkout completado - UserId: {UserId}, SaleId: {SaleId}, Items: {Count}",
                    userId, sale.Id, cartItems.Count);

                var saleResponse = await BuildSaleResponse(sale.Id);
                if (saleResponse == null)
                {
                    return new NotFoundObjectResult(new ApiResponseDto<SaleResponseDto>(
                        Data: null, Success: false, Message: "La venta no existe."
                    ));
                }

                return new OkObjectResult(new ApiResponseDto<SaleResponseDto>(
                    Data: saleResponse, Message: "Compra realizada exitosamente."
                ));
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        private async Task<SaleResponseDto?> BuildSaleResponse(int saleId)
        {
            var sale = await _context.Sales
                .Include(s => s.Customer)
                .Include(s => s.Cashier)
                .Include(s => s.SaleDetails)
                    .ThenInclude(sd => sd.Product)
                .Include(s => s.SaleDetails)
                    .ThenInclude(sd => sd.Service)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == saleId);

            if (sale == null) return null;

            return new SaleResponseDto
            {
                Id = sale.Id,
                InvoiceNumber = sale.InvoiceNumber,
                CustomerId = sale.CustomerId,
                Customer = sale.Customer != null ? new UserSummaryDto
                {
                    Id = sale.Customer.Id,
                    Name = sale.Customer.Name,
                    LastName = sale.Customer.LastName,
                    Username = sale.Customer.Username,
                    Email = sale.Customer.Email
                } : null,
                CashierId = sale.CashierId,
                Cashier = sale.Cashier != null ? new UserSummaryDto
                {
                    Id = sale.Cashier.Id,
                    Name = sale.Cashier.Name,
                    LastName = sale.Cashier.LastName,
                    Username = sale.Cashier.Username,
                    Email = sale.Cashier.Email
                } : null,
                SubTotal = sale.SubTotal,
                Discount = sale.Discount,
                TotalPayable = sale.TotalPayable,
                PaymentMethod = sale.PaymentMethod,
                Status = sale.Status,
                SaleChannel = sale.SaleChannel,
                DeliveryStatus = sale.DeliveryStatus,
                ShippingAddress = sale.ShippingAddress,
                ShippingCity = sale.ShippingCity,
                TrackingNumber = sale.TrackingNumber,
                CreatedAt = sale.CreatedAt,
                Details = sale.SaleDetails.Select(d => new SaleDetailResponseDto
                {
                    Id = d.Id,
                    ProductId = d.ProductId ?? 0,
                    ProductCode = d.Product?.Code ?? "",
                    ProductName = d.Product?.Name ?? d.Service?.Name ?? "",
                    Quantity = d.Quantity,
                    UnitPrice = d.UnitPriceSnapshot,
                    Discount = 0,
                    Total = d.TotalRow
                }).ToList()
            };
        }

        private CartResponseDto BuildCartResponse(List<CartItem> items)
        {
            var itemDtos = items.Select(BuildItemResponse).ToList();

            return new CartResponseDto
            {
                Items = itemDtos,
                ItemsCount = itemDtos.Sum(i => i.Quantity),
                SubTotal = itemDtos.Sum(i => i.Subtotal),
                Total = itemDtos.Sum(i => i.Subtotal)
            };
        }

        private CartItemResponseDto BuildItemResponse(CartItem item)
        {
            var price = item.Product?.Price ?? 0;

            return new CartItemResponseDto
            {
                Id = item.Id,
                ProductId = item.ProductId,
                ProductCode = item.Product?.Code ?? "",
                ProductName = item.Product?.Name ?? "",
                ProductImage = item.Product?.ImageUrl,
                UnitPrice = price,
                Quantity = item.Quantity,
                Subtotal = price * item.Quantity,
                IsAvailable = item.Product?.IsActive ?? false,
                Stock = item.Product?.Stock ?? 0
            };
        }
    }
}
