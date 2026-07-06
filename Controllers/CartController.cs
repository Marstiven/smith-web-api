using System.Security.Claims;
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
        public async Task<ActionResult<CartResponseDto>> GetCart()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });

            return await _cartService.GetCart(userId.Value);
        }

        [HttpPost]
        public async Task<ActionResult<CartItemResponseDto>> AddToCart([FromBody] AddToCartDto dto)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });

            return await _cartService.AddToCart(userId.Value, dto);
        }

        [HttpPut("{itemId}")]
        public async Task<IActionResult> UpdateQuantity(int itemId, [FromBody] UpdateCartItemDto dto)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });

            return await _cartService.UpdateQuantity(userId.Value, itemId, dto);
        }

        [HttpDelete("{itemId}")]
        public async Task<IActionResult> RemoveItem(int itemId)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });

            return await _cartService.RemoveItem(userId.Value, itemId);
        }

        [HttpDelete]
        public async Task<IActionResult> ClearCart()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });

            return await _cartService.ClearCart(userId.Value);
        }

        [HttpGet("count")]
        public async Task<ActionResult<int>> GetCartCount()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });

            return await _cartService.GetCartCount(userId.Value);
        }

        [HttpPost("checkout")]
        public async Task<ActionResult<SaleResponseDto>> Checkout([FromBody] CreateSaleDto saleInfo)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });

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
