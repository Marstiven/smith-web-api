using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using InventoryAPI.Services;
using InventoryAPI.DTOs;

namespace InventoryAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    
    public class AuthController : ControllerBase
    {
        private readonly IAuthService _authService;

        public AuthController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpPost("register")]
        public async Task<ActionResult> Register([FromBody] CreateUserDto data)
        {
            var result = await _authService.Register(data);
            if (result is OkObjectResult okResult)
            {
                var response = okResult.Value;
                var token = response.GetType().GetProperty("token")?.GetValue(response)?.ToString();
                if (!string.IsNullOrEmpty(token))
                {
                    _authService.AppendAuthCookie(token, Response);
                }
            }
            return result;
        }

        [HttpPost("login")]
        public async Task<ActionResult> Login([FromBody] LoginDto request)
        {
            var result = await _authService.Login(request);
            if (result is OkObjectResult okResult)
            {
                var response = okResult.Value;
                var token = response.GetType().GetProperty("token")?.GetValue(response)?.ToString();
                if (!string.IsNullOrEmpty(token))
                {
                    _authService.AppendAuthCookie(token, Response);
                }
            }
            return result;
        }

        [HttpPost("logout")]
        [Authorize] 
        public IActionResult Logout()
        {
            _authService.RemoveAuthCookie(Response);
            return _authService.Logout().Result;
        }
    }
}
