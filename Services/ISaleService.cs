using InventoryAPI.DTOs;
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
        Task<ActionResult<SaleResponseDto>> GetSale(int id);
        Task<ActionResult<SaleResponseDto>> PostSale(CreateSaleDto saleDto, int cashierId);
        Task<IActionResult> PutSale(int id, UpdateSaleDto saleDto);
        Task<IActionResult> DeleteSale(int id, int userId);
        Task<IActionResult> UpdateSaleStatus(int id, string status, int userId);
        Task<ActionResult<object>> GetSalesReport(DateTime? dateFrom, DateTime? dateTo);
        bool SaleExists(int id);
    }
}