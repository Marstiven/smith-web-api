using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface ISaleService
    {
        Task<ActionResult<object>> GetSales(
            int page,
            int pageSize,
            string? search,
            string? status,
            DateTime? dateFrom,
            DateTime? dateTo,
            string? sortBy,
            string? sortOrder);
        Task<ActionResult<Sale>> GetSale(int id);
        Task<ActionResult<Sale>> PostSale(Sale sale);
        Task<IActionResult> PutSale(int id, Sale sale);
        Task<IActionResult> DeleteSale(int id);
        Task<IActionResult> UpdateSaleStatus(int id, string status);
        Task<ActionResult<object>> GetSalesReport(DateTime? dateFrom, DateTime? dateTo);
        bool SaleExists(int id);
    }
}