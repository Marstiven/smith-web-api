using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface IUserService
    {
        Task<ActionResult> GetProfile(int userId);
        Task<ActionResult> UpdateProfile(int userId, UpdateProfileDto dto);
        Task<ActionResult> IsAuthenticated(int userId);
        Task<IActionResult> PutUser(int id, UpdateUserDto userDto);
        Task<ActionResult> GetUsers();
        Task<ActionResult> GetUserForAdmin(int id);
        Task<ActionResult> PostUser(CreateUserAdminDto userDto);
        Task<IActionResult> PutStatus(UpdateStatusDto dto);
        Task<IActionResult> ResetPasswordAdmin(int id, ResetPasswordDto dto);
    }
}
