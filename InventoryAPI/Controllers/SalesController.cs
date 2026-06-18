using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using InventoryAPI.Services;
using InventoryAPI.Models;

namespace InventoryAPI.Controllers
{
    [EnableRateLimiting("api_policy")]
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class SalesController : ControllerBase
    {
        private readonly ISaleService _saleService;

        public SalesController(ISaleService saleService)
        {
            _saleService = saleService;
        }

        [HttpGet]
        public async Task<ActionResult<object>> GetSales(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            [FromQuery] string? status = null,
            [FromQuery] DateTime? dateFrom = null,
            [FromQuery] DateTime? dateTo = null,
            [FromQuery] string? sortBy = "createdat",
            [FromQuery] string? sortOrder = "desc")
        {
            var result = await _saleService.GetSales(page, pageSize, search, status, dateFrom, dateTo, sortBy, sortOrder);
            return result;
        }

        [HttpGet("report")]
        public async Task<ActionResult<object>> GetSalesReport(
            [FromQuery] DateTime? dateFrom = null,
            [FromQuery] DateTime? dateTo = null)
        {
            var result = await _saleService.GetSalesReport(dateFrom, dateTo);
            return result;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Sale>> GetSale(int id)
        {
            var result = await _saleService.GetSale(id);
            return result;
        }

        [HttpPost]
        public async Task<ActionResult<Sale>> PostSale([FromBody] Sale sale)
        {
            var result = await _saleService.PostSale(sale);
            return result;
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutSale(int id, [FromBody] Sale sale)
        {
            var result = await _saleService.PutSale(id, sale);
            return result;
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSale(int id)
        {
            var result = await _saleService.DeleteSale(id);
            return result;
        }

        [HttpPatch("{id}/status")]
        public async Task<IActionResult> UpdateSaleStatus(int id, [FromBody] UpdateSaleStatusDto dto)
        {
            var result = await _saleService.UpdateSaleStatus(id, dto.Status);
            return result;
        }
    }

    public class UpdateSaleStatusDto
    {
        public string Status { get; set; } = string.Empty;
    }
}