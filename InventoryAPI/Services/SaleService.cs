using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using InventoryAPI.Data;
using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryAPI.Services
{
    public class SaleService : ISaleService
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<SaleService> _logger;

        public SaleService(ApplicationDBContext context, ILogger<SaleService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<ActionResult<object>> GetSales(
            int page,
            int pageSize,
            string? search,
            string? status,
            DateTime? dateFrom,
            DateTime? dateTo,
            string? sortBy,
            string? sortOrder)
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
            {
                query = query.Where(s => s.Status == status);
            }

            if (dateFrom.HasValue)
            {
                query = query.Where(s => s.CreatedAt >= dateFrom.Value);
            }

            if (dateTo.HasValue)
            {
                query = query.Where(s => s.CreatedAt <= dateTo.Value);
            }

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
                .Select(s => new
                {
                    s.Id,
                    s.InvoiceNumber,
                    s.CustomerId,
                    Customer = s.Customer != null ? new { s.Customer.Id, s.Customer.Name, s.Customer.LastName, s.Customer.Email } : null,
                    s.CashierId,
                    Cashier = s.Cashier != null ? new { s.Cashier.Id, s.Cashier.Name, s.Cashier.LastName } : null,
                    s.SubTotal,
                    s.Discount,
                    s.TotalPayable,
                    s.PaymentMethod,
                    s.Status,
                    s.SaleChannel,
                    s.DeliveryStatus,
                    s.ShippingAddress,
                    s.ShippingCity,
                    s.TrackingNumber,
                    s.CreatedAt
                })
                .ToListAsync();

            _logger.LogInformation("Ventas obtenidas - Count: {Count}, Total: {Total}, Page: {Page}, PageSize: {PageSize}", sales.Count, total, page, pageSize);
            return new OkObjectResult(new { items = sales, total });
        }

        public async Task<ActionResult<Sale>> GetSale(int id)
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
                return new NotFoundObjectResult(new { message = "La venta no existe." });
            }

            _logger.LogInformation("Venta obtenida - ID: {SaleId}, Invoice: {InvoiceNumber}, Total: {Total}", id, sale.InvoiceNumber, sale.TotalPayable);
            return new OkObjectResult(sale);
        }

        public async Task<ActionResult<Sale>> PostSale(Sale sale)
        {
            _logger.LogInformation("Creando venta - Invoice: {InvoiceNumber}, CashierId: {CashierId}, DetailsCount: {DetailsCount}", sale.InvoiceNumber, sale.CashierId, sale.SaleDetails?.Count ?? 0);

            if (!ValidateSale(sale))
            {
                _logger.LogWarning("Validación de venta fallida - Invoice: {InvoiceNumber}", sale.InvoiceNumber);
                return new BadRequestObjectResult(new { message = "Datos de venta inválidos. Verifique los detalles, productos/servicios y cantidades." });
            }

            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                sale.CreatedAt = DateTime.UtcNow;

                foreach (var detail in sale.SaleDetails)
                {
                    detail.ItemNameSnapshot = GetItemName(detail);
                    
                    if (detail.ProductId.HasValue)
                    {
                        var product = await _context.Products.FindAsync(detail.ProductId.Value);
                        if (product == null)
                        {
                            return new BadRequestObjectResult(new { message = $"Producto con ID {detail.ProductId} no encontrado." });
                        }
                        if (product.Stock < detail.Quantity)
                        {
                            return new BadRequestObjectResult(new { message = $"Stock insuficiente para '{product.Name}'. Disponible: {product.Stock}, Solicitado: {detail.Quantity}" });
                        }
                        detail.UnitPriceSnapshot = product.Price;
                        detail.CostPriceSnapshot = product.CostPrice;
                        product.Stock -= detail.Quantity;
                    }
else if (detail.ServiceId.HasValue)
                {
                    var service = await _context.Services.FindAsync(detail.ServiceId.Value);
                    if (service == null)
                    {
                        return new BadRequestObjectResult(new { message = $"Servicio con ID {detail.ServiceId} no encontrado." });
                    }
                    detail.UnitPriceSnapshot = service.Price;
                    detail.CostPriceSnapshot = service.CostOfMaterials;
                }

                    detail.TotalRow = detail.UnitPriceSnapshot * detail.Quantity;
                }

                sale.SubTotal = sale.SaleDetails.Sum(d => d.TotalRow);
                sale.TotalPayable = sale.SubTotal - sale.Discount;

                _context.Sales.Add(sale);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return new CreatedAtActionResult(nameof(GetSale), "Sales", new { id = sale.Id }, sale);
            }
            catch
            {
                _logger.LogError("Error creando venta - Invoice: {InvoiceNumber}, Error: {Error}", sale.InvoiceNumber, "Transaction rolled back");
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<IActionResult> PutSale(int id, Sale sale)
        {
            _logger.LogInformation("Actualizando venta - ID: {SaleId}, Status: {Status}", id, sale.Status);
            if (id != sale.Id)
            {
                return new BadRequestObjectResult(new { message = "El ID de la venta no coincide." });
            }

            var existingSale = await _context.Sales
                .Include(s => s.SaleDetails)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (existingSale == null)
            {
                _logger.LogWarning("Intento de actualizar venta inexistente - ID: {SaleId}", id);
                return new NotFoundObjectResult(new { message = "La venta no existe." });
            }

            existingSale.Status = sale.Status;
            existingSale.PaymentMethod = sale.PaymentMethod;
            existingSale.DeliveryStatus = sale.DeliveryStatus;
            existingSale.ShippingAddress = sale.ShippingAddress;
            existingSale.ShippingCity = sale.ShippingCity;
            existingSale.TrackingNumber = sale.TrackingNumber;

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Venta actualizada - ID: {SaleId}, Status: {Status}", id, sale.Status);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!SaleExists(id))
                {
                    return new NotFoundObjectResult(new { message = "La venta que intenta actualizar ya no existe." });
                }
                throw;
            }

            return new NoContentResult();
        }

        public async Task<IActionResult> DeleteSale(int id)
        {
            _logger.LogInformation("Eliminando venta - ID: {SaleId}", id);
            using var transaction = await _context.Database.BeginTransactionAsync();
            try
            {
                var sale = await _context.Sales
                    .Include(s => s.SaleDetails)
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (sale == null)
                {
                    _logger.LogWarning("Intento de eliminar venta inexistente - ID: {SaleId}", id);
                    return new NotFoundObjectResult(new { message = "No se puede eliminar una venta inexistente." });
                }

                if (sale.Status == "Completed")
                {
                    foreach (var detail in sale.SaleDetails)
                    {
                        if (detail.ProductId.HasValue)
                        {
                            var product = await _context.Products.FindAsync(detail.ProductId.Value);
                            if (product != null)
                            {
                                product.Stock += detail.Quantity;
                            }
                        }
                    }
                }

                _context.Sales.Remove(sale);
                await _context.SaveChangesAsync();
                await transaction.CommitAsync();

                return new NoContentResult();
            }
            catch
            {
                await transaction.RollbackAsync();
                throw;
            }
        }

        public async Task<IActionResult> UpdateSaleStatus(int id, string status)
        {
            _logger.LogInformation("Actualizando estado de venta - ID: {SaleId}, NewStatus: {Status}", id, status);
            var validStatuses = new[] { "Pending", "Completed", "Cancelled", "Refunded" };
            if (!validStatuses.Contains(status))
            {
                _logger.LogWarning("Estado inválido para venta - ID: {SaleId}, Status: {Status}", id, status);
                return new BadRequestObjectResult(new { message = "Estado inválido. Valores permitidos: Pending, Completed, Cancelled, Refunded" });
            }

            var sale = await _context.Sales
                .Include(s => s.SaleDetails)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (sale == null)
            {
                _logger.LogWarning("Intento de actualizar estado de venta inexistente - ID: {SaleId}", id);
                return new NotFoundObjectResult(new { message = "La venta no existe." });
            }

            var previousStatus = sale.Status;
            sale.Status = status;

            if (previousStatus == "Completed" && status == "Cancelled")
            {
                foreach (var detail in sale.SaleDetails)
                {
                    if (detail.ProductId.HasValue)
                    {
                        var product = await _context.Products.FindAsync(detail.ProductId.Value);
                        if (product != null)
                        {
                            product.Stock += detail.Quantity;
                        }
                    }
                }
            }
            else if (previousStatus == "Cancelled" && status == "Completed")
            {
                foreach (var detail in sale.SaleDetails)
                {
                    if (detail.ProductId.HasValue)
                    {
                        var product = await _context.Products.FindAsync(detail.ProductId.Value);
                        if (product != null)
                        {
                            if (product.Stock < detail.Quantity)
                            {
                                return new BadRequestObjectResult(new { message = $"Stock insuficiente para restaurar la venta. Producto: {product.Name}" });
                            }
                            product.Stock -= detail.Quantity;
                        }
                    }
                }
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Estado de venta actualizado - ID: {SaleId}, Previous: {Previous}, New: {New}", id, previousStatus, status);
            return new OkObjectResult(new { message = $"Estado actualizado a {status}", sale });
        }

        public async Task<ActionResult<object>> GetSalesReport(DateTime? dateFrom, DateTime? dateTo)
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
            return new OkObjectResult(new
            {
                totalSales,
                totalRevenue,
                totalDiscount,
                byStatus,
                byChannel,
                byPaymentMethod
            });
        }

        public bool SaleExists(int id)
        {
            return _context.Sales.Any(e => e.Id == id);
        }

        private bool ValidateSale(Sale sale)
        {
            if (string.IsNullOrWhiteSpace(sale.InvoiceNumber)) return false;
            if (sale.CashierId <= 0) return false;
            if (sale.SubTotal < 0) return false;
            if (sale.Discount < 0) return false;
            if (sale.TotalPayable < 0) return false;
            if (sale.SaleDetails == null || !sale.SaleDetails.Any()) return false;

            foreach (var detail in sale.SaleDetails)
            {
                if (detail.Quantity <= 0) return false;
                if (!detail.ProductId.HasValue && !detail.ServiceId.HasValue) return false;
                if (detail.ProductId.HasValue && detail.ServiceId.HasValue) return false;
            }

            return true;
        }

        private string GetItemName(SaleDetail detail)
        {
            if (detail.ProductId.HasValue)
            {
                return _context.Products.Where(p => p.Id == detail.ProductId.Value).Select(p => p.Name).FirstOrDefault() ?? "Producto";
            }
            if (detail.ServiceId.HasValue)
            {
                return _context.Services.Where(s => s.Id == detail.ServiceId.Value).Select(s => s.Name).FirstOrDefault() ?? "Servicio";
            }
            return "Item";
        }
    }
}