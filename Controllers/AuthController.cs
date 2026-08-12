using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using InventoryAPI.Common;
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
        public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Register([FromBody] CreateUserDto data)
        {
            var result = await _authService.Register(data);
            if (result.Result is OkObjectResult { Value: ApiResponseDto<AuthResponseDto> { Success: true } response })
            {
                _authService.AppendAuthCookie(response.Data!.Token, Response);
            }
            return result;
        }

        [HttpPost("login")]
        public async Task<ActionResult<ApiResponseDto<AuthResponseDto>>> Login([FromBody] LoginDto request)
        {
            var result = await _authService.Login(request);
            if (result.Result is OkObjectResult { Value: ApiResponseDto<AuthResponseDto> { Success: true } response })
            {
                _authService.AppendAuthCookie(response.Data!.Token, Response);
            }
            return result;
        }

        [HttpPost("logout")]
        [Authorize] 
        public async Task<IActionResult> Logout()
        {
            _authService.RemoveAuthCookie(Response);
            return await _authService.Logout();
        }
    }
}
