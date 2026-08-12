using InventoryAPI.Common;
using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface IAuthService
    {
        Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Register(CreateUserDto data);
        Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Login(LoginDto request);
        Task<IActionResult> Logout();
        string GenerateToken(int userId, string username, string role);
        void AppendAuthCookie(string token, HttpResponse response);
        void RemoveAuthCookie(HttpResponse response);
        bool VerifyPasswordHash(string password, byte[] passwordHash, byte[] passwordSalt);
    }
}
