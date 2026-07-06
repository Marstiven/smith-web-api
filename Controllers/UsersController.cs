using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using InventoryAPI.Services;
using InventoryAPI.DTOs;
using System.Numerics;

namespace InventoryAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    [EnableRateLimiting("login_policy")]
    public class UsersController : ControllerBase
    {
        private readonly IUserService _userService;

        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        [HttpGet("profile")]
        public async Task<ActionResult> GetProfile()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new { message = "Token inv�lido o sin identificación." });

            int userId = int.Parse(userIdClaim);
            var result = await _userService.GetProfile(userId);
            return result;
        }

        [HttpPut("profile")]
        public async Task<ActionResult> UpdateProfile([FromBody] UpdateProfileDto dto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new { message = "Token inv�lido o sesi�n expirada." });

            int userId = int.Parse(userIdClaim);
            var result = await _userService.UpdateProfile(userId, dto);
            return result;
        }

        [HttpGet("me")]
        public async Task<ActionResult> IsAuthenticated()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new { message = "Token inv�lido o sin identificación" });

            int userId = int.Parse(userIdClaim);
            var result = await _userService.IsAuthenticated(userId);
            return result;
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> PutUser(int id, [FromBody] UpdateUserDto userDto)
        {
            var result = await _userService.PutUser(id, userDto);
            return result;
        }

        [HttpGet]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> GetUsers()
        {
            var result = await _userService.GetUsers();
            return result;
        }

        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> GetUserForAdmin()
        {
            var userIdString = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrEmpty(userIdString) || !int.TryParse(userIdString, out int userId))
            {
                return Unauthorized("El usuario no está autenticado o el ID es inválido.");
            }

            var result = await _userService.GetUserForAdmin(userId);
            return result;
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult> PostUser([FromBody] CreateUserAdminDto userDto)
        {
            var result = await _userService.PostUser(userDto);
            return result;
        }

        [HttpPut("put-status")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> PutStatus([FromBody] UpdateStatusDto dto)
        {
            var result = await _userService.PutStatus(dto);
            return result;
        }

        [HttpPut("reset-password/{id:int}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> ResetPasswordAdmin(int id, [FromBody] ResetPasswordDto dto)
        {
            var result = await _userService.ResetPasswordAdmin(id, dto);
            return result;
        }
    }
}
