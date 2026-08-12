using InventoryAPI.Common;
using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface IUserService
    {
        Task<ActionResult<ApiResponseDto<UserResponseDto>>> GetProfile(int userId);
        Task<ActionResult<ApiResponseDto<UserResponseDto>>> UpdateProfile(int userId, UpdateProfileDto dto);
        Task<ActionResult<ApiResponseDto<object>>> IsAuthenticated(int userId);
        Task<IActionResult> PutUser(int id, UpdateUserDto userDto);
        Task<ActionResult> GetUsers();
        Task<ActionResult<ApiResponseDto<object>>> GetUserForAdmin(int id);
        Task<ActionResult<ApiResponseDto<object>>> PostUser(CreateUserAdminDto userDto);
        Task<IActionResult> PutStatus(UpdateStatusDto dto);
        Task<IActionResult> ResetPasswordAdmin(int id, ResetPasswordDto dto);
    }
}
