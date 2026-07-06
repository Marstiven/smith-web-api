using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using InventoryAPI.Services;
using InventoryAPI.DTOs;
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
        public async Task<ActionResult<SaleResponseDto>> GetSale(int id)
        {
            var result = await _saleService.GetSale(id);
            return result;
        }
        [HttpPost]
        public async Task<ActionResult<SaleResponseDto>> PostSale([FromBody] CreateSaleDto saleDto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new { message = "Sesión inválida." });

            int cashierId = int.Parse(userIdClaim);
            var result = await _saleService.PostSale(saleDto, cashierId);
            return result;
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> PutSale(int id, [FromBody] UpdateSaleDto saleDto)
        {
            var result = await _saleService.PutSale(id, saleDto);
            return result;
        }
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteSale(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new { message = "Sesión inválida." });

            int userId = int.Parse(userIdClaim);
            var result = await _saleService.DeleteSale(id, userId);
            return result;
        }
        [HttpPatch("{id}/status")]
        public async Task<IActionResult> UpdateSaleStatus(int id, [FromBody] UpdateSaleStatusDto dto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new { message = "Sesión inválida." });

            int userId = int.Parse(userIdClaim);
            var result = await _saleService.UpdateSaleStatus(id, dto.Status, userId);
            return result;
        }
    }
    public class UpdateSaleStatusDto
    {
        public string Status { get; set; } = string.Empty;
    }
}