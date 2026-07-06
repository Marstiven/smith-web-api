using InventoryAPI.Models;

namespace InventoryAPI.Services
{
    public interface IStockService
    {
        Task<StockMovement> AddStockAsync(int productId, int quantity, string reason, string referenceType, int? referenceId, int userId);
        Task<StockMovement> RemoveStockAsync(int productId, int quantity, string reason, string referenceType, int? referenceId, int userId);
    }
}
