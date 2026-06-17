using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using InventoryAPI.DTOs;

namespace InventoryAPI.Services
{
    public interface IAuthService
    {
        Task<ActionResult> Register(UserDto data);
        Task<ActionResult> Login(LoginDto request);
        Task<IActionResult> Logout();
        string GenerateToken(int userId, string username, string role);
        void AppendAuthCookie(string token, HttpResponse response);
        void RemoveAuthCookie(HttpResponse response);
        bool VerifyPasswordHash(string password, byte[] passwordHash, byte[] passwordSalt);
    }
}
