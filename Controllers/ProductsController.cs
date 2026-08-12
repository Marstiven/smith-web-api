using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using InventoryAPI.Common;
using InventoryAPI.Services;
using InventoryAPI.DTOs;

namespace InventoryAPI.Controllers
{
    [EnableRateLimiting("api_policy")]
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly IProductService _productService;

        public ProductsController(IProductService productService)
        {
            _productService = productService;
        }

        [HttpGet]
        public async Task<ActionResult<object>> GetProducts(
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 10,
            [FromQuery] string? search = null,
            [FromQuery] string? category = null,
            [FromQuery] decimal? minPrice = null,
            [FromQuery] decimal? maxPrice = null,
            [FromQuery] string? sortBy = "name",
            [FromQuery] string? sortOrder = "asc")
        {
            var result = await _productService.GetProducts(page, pageSize, search, category, minPrice, maxPrice, sortBy, sortOrder);
            return result;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ApiResponseDto<ProductResponseDto>>> GetProduct(int id)
        {
            var result = await _productService.GetProduct(id);
            return result;
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponseDto<ProductResponseDto>>> PostProduct([FromBody] CreateProductDto productDto)
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new ApiResponseDto<ProductResponseDto>(
                    Data: null, Success: false, Message: "Sesión inválida."
                ));

            int userId = int.Parse(userIdClaim);
            var result = await _productService.PostProduct(productDto, userId);
            return result;
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutProduct(int id, [FromBody] UpdateProductDto productDto)
        {
            var result = await _productService.PutProduct(id, productDto);
            return result;
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var result = await _productService.DeleteProduct(id);
            return result;
        }

        [HttpPatch("{id}/toggle")]
        public async Task<IActionResult> ToggleProduct(int id)
        {
            var result = await _productService.ToggleProduct(id);
            return result;
        }

        [HttpPatch("{id}/stock")]
        public async Task<IActionResult> AdjustStock(int id, [FromBody] AdjustStockDto dto)
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Sesión inválida."
                ));

            int userId = int.Parse(userIdClaim);
            var result = await _productService.AdjustStock(id, dto, userId);
            return result;
        }

        [HttpGet("{id}/stock-movements")]
        public async Task<ActionResult<object>> GetStockMovements(
            int id,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20)
        {
            var result = await _productService.GetStockMovements(id, page, pageSize);
            return result;
        }

        [HttpPost("import")]
        [RequestSizeLimit(20 * 1024 * 1024)]
        public async Task<ActionResult<BatchImportResult>> ImportProducts(IFormFile file)
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Sesión inválida."
                ));

            int userId = int.Parse(userIdClaim);
            var result = await _productService.ImportProducts(file, userId);
            return result;
        }
    }
}