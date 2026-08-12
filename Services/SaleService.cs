using InventoryAPI.Common;
using InventoryAPI.Data;
using InventoryAPI.Models;
using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryAPI.Services
{
    public class SaleService : ISaleService
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<SaleService> _logger;
        private readonly IStockService _stockService;

        public SaleService(ApplicationDBContext context, ILogger<SaleService> logger, IStockService stockService)
        {
            _context = context;
            _logger = logger;
            _stockService = stockService;
        }

        public async Task<ActionResult<object>> GetSales(
            int page, int pageSize, string? search, string? status,
            DateTime? dateFrom, DateTime? dateTo, string? sortBy, string? sortOrder)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 10;

            var query = _context.Sales
                .Include(s => s.Customer)
                .Include(s => s.Cashier)
                .AsNoTracking()
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(s =>
                    s.InvoiceNumber.Contains(search) ||
                    (s.Customer != null && (s.Customer.Name.Contains(search) || s.Customer.LastName.Contains(search))) ||
                    (s.Cashier != null && (s.Cashier.Name.Contains(search) || s.Cashier.LastName.Contains(search))));
            }

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(s => s.Status == status);
            if (dateFrom.HasValue)
                query = query.Where(s => s.CreatedAt >= dateFrom.Value);
            if (dateTo.HasValue)
                query = query.Where(s => s.CreatedAt <= dateTo.Value);
            bool isDesc = !string.IsNullOrWhiteSpace(sortOrder) && sortOrder.ToLower() == "desc";
            string sortField = string.IsNullOrWhiteSpace(sortBy) ? "createdat" : sortBy.ToLower();
            
            query = sortField switch
            {
                "invoicenumber" => isDesc ? query.OrderByDescending(s => s.InvoiceNumber) : query.OrderBy(s => s.InvoiceNumber),
                "totalpayable" => isDesc ? query.OrderByDescending(s => s.TotalPayable) : query.OrderBy(s => s.TotalPayable),
                "status" => isDesc ? query.OrderByDescending(s => s.Status) : query.OrderBy(s => s.Status),
                "customername" => isDesc ? query.OrderByDescending(s => s.Customer != null ? s.Customer.Name : "") : query.OrderBy(s => s.Customer != null ? s.Customer.Name : ""),
                _ => isDesc ? query.OrderByDescending(s => s.CreatedAt) : query.OrderBy(s => s.CreatedAt)
            };
            
            var total = await query.CountAsync();
            
            var sales = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(s => new SaleListItemDto
                {
                    Id = s.Id,
                    InvoiceNumber = s.InvoiceNumber,
                    CustomerName = s.Customer != null ? $"{s.Customer.Name} {s.Customer.LastName}" : "",
                    CashierName = s.Cashier != null ? $"{s.Cashier.Name} {s.Cashier.LastName}" : "",
                    TotalPayable = s.TotalPayable,
                    Status = s.Status,
                    PaymentMethod = s.PaymentMethod,
                    SaleChannel = s.SaleChannel,
                    CreatedAt = s.CreatedAt,
                    ItemsCount = s.SaleDetails.Count
                })
                .ToListAsync();
            _logger.LogInformation("Ventas obtenidas - Count: {Count}, Total: {Total}", sales.Count, total);
            return new OkObjectResult(new { items = sales, total });
        }

        public async Task<ActionResult<ApiResponseDto<SaleResponseDto>>> GetSale(int id)
        {
            _logger.LogDebug("Obteniendo venta por ID: {SaleId}", id);
           
            var sale = await _context.Sales
                .Include(s => s.Customer)
                .Include(s => s.Cashier)
                .Include(s => s.SaleDetails)
                    .ThenInclude(sd => sd.Product)
                .Include(s => s.SaleDetails)
                    .ThenInclude(sd => sd.Service)
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == id);
            
            if (sale == null)
            {
                _logger.LogWarning("Venta no encontrada - ID: {SaleId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<SaleResponseDto>(
                    Data: null, Success: false, Message: "La venta no existe."
                ));
            }

            _logger.LogInformation("Venta obtenida - ID: {SaleId}", id);
            return new OkObjectResult(new ApiResponseDto<SaleResponseDto>(
                Data: BuildSaleResponseDto(sale), Message: ""
            ));
        }

        public async Task<ActionResult<ApiResponseDto<SaleResponseDto>>> PostSale(CreateSaleDto saleDto, int cashierId)
        {
            _logger.LogInformation("Creando venta - DetailsCount: {Count}", saleDto.Details.Count);

            if (saleDto.Details == null || !saleDto.Details.Any())
            {
                return new BadRequestObjectResult(new ApiResponseDto<SaleResponseDto>(
                    Data: null, Success: false, Message: "Al menos un detalle es obligatorio."
                ));
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var sale = new Sale
                {
                    InvoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMddHHmmss}-{new Random().Next(1000, 9999)}",
                    CashierId = cashierId,
                    CustomerId = saleDto.CustomerId,
                    PaymentMethod = saleDto.PaymentMethod,
                    SaleChannel = saleDto.SaleChannel,
                    DeliveryStatus = "Pending",
                    ShippingAddress = saleDto.ShippingAddress,
                    ShippingCity = saleDto.ShippingCity,
                    TrackingNumber = saleDto.TrackingNumber,
                    Discount = 0,
                    CreatedAt = DateTime.UtcNow,
                    SaleDetails = new List<SaleDetail>()
                };

                var stockItems = new List<(int ProductId, int Quantity)>();

                decimal subTotal = 0;
                foreach (var detailDto in saleDto.Details)
                {
                    var detail = new SaleDetail
                    {
                        Quantity = detailDto.Quantity,
                        UnitPriceSnapshot = detailDto.UnitPrice,
                        TotalRow = detailDto.UnitPrice * detailDto.Quantity
                    };

                    if (detailDto.ProductId > 0)
                    {
                        detail.ProductId = detailDto.ProductId;
                        var product = await _context.Products.FindAsync(detailDto.ProductId);
                        if (product == null)
                            return new BadRequestObjectResult(new ApiResponseDto<SaleResponseDto>(
                                Data: null, Success: false, Message: $"Producto ID {detailDto.ProductId} no encontrado"
                            ));
                        if (product.Stock < detailDto.Quantity)
                            return new BadRequestObjectResult(new ApiResponseDto<SaleResponseDto>(
                                Data: null, Success: false, Message: $"Stock insuficiente para {product.Name}"
                            ));
                        detail.ItemNameSnapshot = product.Name;
                        stockItems.Add((product.Id, detailDto.Quantity));
                    }

                    subTotal += detail.TotalRow;
                    sale.SaleDetails.Add(detail);
                }

                sale.SubTotal = subTotal;
                sale.TotalPayable = subTotal - sale.Discount;

                _context.Sales.Add(sale);
                await _context.SaveChangesAsync();

                foreach (var (productId, quantity) in stockItems)
                {
                    await _stockService.RemoveStockAsync(productId, quantity, "Sale", "Sale", sale.Id, cashierId);
                }

                await transaction.CommitAsync();

                await _context.Entry(sale).Reference(s => s.Customer).LoadAsync();
                await _context.Entry(sale).Reference(s => s.Cashier).LoadAsync();
                await _context.Entry(sale).Collection(s => s.SaleDetails).LoadAsync();
                foreach (var detail in sale.SaleDetails)
                {
                    await _context.Entry(detail).Reference(d => d.Product).LoadAsync();
                    await _context.Entry(detail).Reference(d => d.Service).LoadAsync();
                }

                return new OkObjectResult(new ApiResponseDto<SaleResponseDto>(
                    Data: BuildSaleResponseDto(sale), Message: "Venta creada exitosamente."
                ));
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<IActionResult> PutSale(int id, UpdateSaleDto saleDto)
        {
            var sale = await _context.Sales.FindAsync(id);
            if (sale == null)
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "La venta no existe."
                ));

            if (!string.IsNullOrWhiteSpace(saleDto.PaymentMethod)) sale.PaymentMethod = saleDto.PaymentMethod;
            if (!string.IsNullOrWhiteSpace(saleDto.Status)) sale.Status = saleDto.Status;
            if (!string.IsNullOrWhiteSpace(saleDto.DeliveryStatus)) sale.DeliveryStatus = saleDto.DeliveryStatus;
            if (saleDto.ShippingAddress != null) sale.ShippingAddress = saleDto.ShippingAddress;
            if (saleDto.ShippingCity != null) sale.ShippingCity = saleDto.ShippingCity;
            if (saleDto.TrackingNumber != null) sale.TrackingNumber = saleDto.TrackingNumber;
            if (saleDto.Discount.HasValue) sale.Discount = saleDto.Discount.Value;

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Venta actualizada - ID: {SaleId}", id);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!SaleExists(id))
                    return new NotFoundObjectResult(new ApiResponseDto<object>(
                        Data: null, Success: false, Message: "La venta ya no existe."
                    ));
                throw;
            }

            return new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: "Venta actualizada exitosamente."
            ));
        }

        public async Task<IActionResult> UpdateSaleStatus(int id, string status, int userId)
        {
            _logger.LogInformation("Actualizando estado de venta - ID: {SaleId}, NewStatus: {Status}", id, status);

            var validStatuses = new[] { "Pending", "Completed", "Cancelled" };
            if (!validStatuses.Contains(status))
            {
                _logger.LogWarning("Estado inválido - ID: {SaleId}, Status: {Status}", id, status);
                return new BadRequestObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Estado inválido. Valores permitidos: Pending, Completed, Cancelled"
                ));
            }

            var sale = await _context.Sales
                .Include(s => s.SaleDetails)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sale == null)
            {
                _logger.LogWarning("Venta no encontrada - ID: {SaleId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "La venta no existe."
                ));
            }

            if (sale.Status == "Cancelled")
            {
                _logger.LogWarning("Venta ya cancelada - ID: {SaleId}", id);
                return new BadRequestObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "La venta ya está cancelada, no se puede modificar."
                ));
            }

            if (sale.Status == status)
            {
                _logger.LogWarning("Mismo estado - ID: {SaleId}, Status: {Status}", id, status);
                return new BadRequestObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "La venta ya tiene ese estado."
                ));
            }

            var previousStatus = sale.Status;
            sale.Status = status;
            sale.lastUpdated = DateTime.UtcNow;

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                if (previousStatus == "Completed" && status == "Cancelled")
                {
                    foreach (var detail in sale.SaleDetails)
                    {
                        if (detail.ProductId.HasValue)
                        {
                            await _stockService.AddStockAsync(detail.ProductId.Value, detail.Quantity, "SaleCancelled", "Sale", sale.Id, userId);
                        }
                    }
                }

                await _context.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            catch (InvalidOperationException ex)
            {
                await transaction.RollbackAsync();
                return new BadRequestObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: ex.Message
                ));
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }

            _logger.LogInformation("Estado de venta actualizado - ID: {SaleId}, Previous: {Previous}, New: {New}", id, previousStatus, status);
            return new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: $"Estado actualizado a {status}"
            ));
        }

        public async Task<ActionResult<ApiResponseDto<object>>> GetSalesReport(DateTime? dateFrom, DateTime? dateTo)
        {
            _logger.LogDebug("Generando reporte de ventas - DateFrom: {DateFrom}, DateTo: {DateTo}", dateFrom, dateTo);

            var query = _context.Sales.AsNoTracking().AsQueryable();
            
            if (dateFrom.HasValue)
                query = query.Where(s => s.CreatedAt >= dateFrom.Value);
            
            if (dateTo.HasValue)
                query = query.Where(s => s.CreatedAt <= dateTo.Value);
            
            var totalSales = await query.CountAsync();
            var totalRevenue = await query.Where(s => s.Status == "Completed").SumAsync(s => s.TotalPayable);
            var totalDiscount = await query.Where(s => s.Status == "Completed").SumAsync(s => s.Discount);
            var byStatus = await query.GroupBy(s => s.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync();
            var byChannel = await query.GroupBy(s => s.SaleChannel).Select(g => new { Channel = g.Key, Count = g.Count() }).ToListAsync();
            var byPaymentMethod = await query.GroupBy(s => s.PaymentMethod).Select(g => new { Method = g.Key, Count = g.Count() }).ToListAsync();
            
            _logger.LogInformation("Reporte de ventas generado - TotalSales: {TotalSales}, TotalRevenue: {TotalRevenue}", totalSales, totalRevenue);
            return new OkObjectResult(new ApiResponseDto<object>(
                Data: new { totalSales, totalRevenue, totalDiscount, byStatus, byChannel, byPaymentMethod }, Message: ""
            ));
        }

        public bool SaleExists(int id)
        {
            return _context.Sales.Any(e => e.Id == id);
        }

        private SaleResponseDto BuildSaleResponseDto(Sale sale)
        {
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
    }
}
