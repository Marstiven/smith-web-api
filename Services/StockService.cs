using InventoryAPI.Data;
using InventoryAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Services
{
    public class StockService : IStockService
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<StockService> _logger;

        public StockService(ApplicationDBContext context, ILogger<StockService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<StockMovement> AddStockAsync(int productId, int quantity, string reason, string referenceType, int? referenceId, int userId)
        {
            _logger.LogDebug("Adding stock - ProductId: {ProductId}, Quantity: {Quantity}, Reason: {Reason}, UserId: {UserId}", productId, quantity, reason, userId);

            var product = await _context.Products.FindAsync(productId)
                ?? throw new KeyNotFoundException($"Producto {productId} no encontrado.");

            var previousStock = product.Stock;
            product.Stock += quantity;
            product.lastUpdated = DateTime.UtcNow;

            var movement = new StockMovement
            {
                ProductId = productId,
                Type = "In",
                Quantity = quantity,
                PreviousStock = previousStock,
                NewStock = product.Stock,
                Reason = reason,
                ReferenceType = referenceType,
                ReferenceId = referenceId,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.StockMovements.Add(movement);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Stock added - ProductId: {ProductId}, Previous: {Previous}, New: {New}", productId, previousStock, product.Stock);
            return movement;
        }

        public async Task<StockMovement> RemoveStockAsync(int productId, int quantity, string reason, string referenceType, int? referenceId, int userId)
        {
            _logger.LogDebug("Removing stock - ProductId: {ProductId}, Quantity: {Quantity}, Reason: {Reason}, UserId: {UserId}", productId, quantity, reason, userId);

            var product = await _context.Products.FindAsync(productId)
                ?? throw new KeyNotFoundException($"Producto {productId} no encontrado.");

            if (product.Stock < quantity)
            {
                _logger.LogWarning("Insufficient stock - ProductId: {ProductId}, CurrentStock: {CurrentStock}, Requested: {Requested}", productId, product.Stock, quantity);
                throw new InvalidOperationException($"Stock insuficiente para '{product.Name}'. Stock actual: {product.Stock}, requerido: {quantity}.");
            }

            var previousStock = product.Stock;
            product.Stock -= quantity;
            product.lastUpdated = DateTime.UtcNow;

            var movement = new StockMovement
            {
                ProductId = productId,
                Type = "Out",
                Quantity = quantity,
                PreviousStock = previousStock,
                NewStock = product.Stock,
                Reason = reason,
                ReferenceType = referenceType,
                ReferenceId = referenceId,
                UserId = userId,
                CreatedAt = DateTime.UtcNow
            };

            _context.StockMovements.Add(movement);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Stock removed - ProductId: {ProductId}, Previous: {Previous}, New: {New}", productId, previousStock, product.Stock);
            return movement;
        }
    }
}
