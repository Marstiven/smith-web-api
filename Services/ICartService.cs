using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface ICartService
    {
        Task<ActionResult<CartResponseDto>> GetCart(int userId);
        Task<ActionResult<CartItemResponseDto>> AddToCart(int userId, AddToCartDto dto);
        Task<IActionResult> UpdateQuantity(int userId, int itemId, UpdateCartItemDto dto);
        Task<IActionResult> RemoveItem(int userId, int itemId);
        Task<IActionResult> ClearCart(int userId);
        Task<ActionResult<int>> GetCartCount(int userId);
        Task<ActionResult<SaleResponseDto>> Checkout(int userId, CreateSaleDto saleInfo);
    }
}
