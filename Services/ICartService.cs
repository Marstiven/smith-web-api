using InventoryAPI.Common;
using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface ICartService
    {
        Task<ActionResult<ApiResponseDto<CartResponseDto>>> GetCart(int userId);
        Task<ActionResult<ApiResponseDto<CartItemResponseDto>>> AddToCart(int userId, AddToCartDto dto);
        Task<IActionResult> UpdateQuantity(int userId, int itemId, UpdateCartItemDto dto);
        Task<IActionResult> RemoveItem(int userId, int itemId);
        Task<IActionResult> ClearCart(int userId);
        Task<ActionResult<ApiResponseDto<int>>> GetCartCount(int userId);
        Task<ActionResult<ApiResponseDto<SaleResponseDto>>> Checkout(int userId, CreateSaleDto saleInfo);
    }
}
