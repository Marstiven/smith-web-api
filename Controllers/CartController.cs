using System.Security.Claims;
using InventoryAPI.Common;
using InventoryAPI.DTOs;
using InventoryAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace InventoryAPI.Controllers
{
    [Authorize]
    [EnableRateLimiting("api_policy")]
    [Route("api/[controller]")]
    [ApiController]
    public class CartController : ControllerBase
    {
        private readonly ICartService _cartService;

        public CartController(ICartService cartService)
        {
            _cartService = cartService;
        }

        [HttpGet]
        public async Task<ActionResult<ApiResponseDto<CartResponseDto>>> GetCart()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new ApiResponseDto<CartResponseDto>(
                Data: null, Success: false, Message: "Sesión inválida."
            ));

            return await _cartService.GetCart(userId.Value);
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponseDto<CartItemResponseDto>>> AddToCart([FromBody] AddToCartDto dto)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new ApiResponseDto<CartItemResponseDto>(
                Data: null, Success: false, Message: "Sesión inválida."
            ));

            return await _cartService.AddToCart(userId.Value, dto);
        }

        [HttpPut("{itemId}")]
        public async Task<IActionResult> UpdateQuantity(int itemId, [FromBody] UpdateCartItemDto dto)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new ApiResponseDto<object>(
                Data: null, Success: false, Message: "Sesión inválida."
            ));

            return await _cartService.UpdateQuantity(userId.Value, itemId, dto);
        }

        [HttpDelete("{itemId}")]
        public async Task<IActionResult> RemoveItem(int itemId)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new ApiResponseDto<object>(
                Data: null, Success: false, Message: "Sesión inválida."
            ));

            return await _cartService.RemoveItem(userId.Value, itemId);
        }

        [HttpDelete]
        public async Task<IActionResult> ClearCart()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new ApiResponseDto<object>(
                Data: null, Success: false, Message: "Sesión inválida."
            ));

            return await _cartService.ClearCart(userId.Value);
        }

        [HttpGet("count")]
        public async Task<ActionResult<ApiResponseDto<int>>> GetCartCount()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new ApiResponseDto<int>(
                Data: 0, Success: false, Message: "Sesión inválida."
            ));

            return await _cartService.GetCartCount(userId.Value);
        }

        [HttpPost("checkout")]
        public async Task<ActionResult<ApiResponseDto<SaleResponseDto>>> Checkout([FromBody] CreateSaleDto saleInfo)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new ApiResponseDto<SaleResponseDto>(
                Data: null, Success: false, Message: "Sesión inválida."
            ));

            return await _cartService.Checkout(userId.Value, saleInfo);
        }

        private int? GetUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return null;
            return int.Parse(userIdClaim);
        }
    }
}
