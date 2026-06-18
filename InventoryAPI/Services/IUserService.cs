using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using InventoryAPI.DTOs;

namespace InventoryAPI.Services
{
    public interface IUserService
    {
        Task<ActionResult> GetProfile(int userId);
        Task<ActionResult> UpdateProfile(int userId, UpdateProfileDto dto);
        Task<ActionResult> IsAuthenticated(int userId);
        Task<IActionResult> PutUser(int id, User user);
        Task<ActionResult> GetUsers();
        Task<ActionResult> GetUserForAdmin(int id);
        Task<ActionResult> PostUser(UserDto userDto);
        Task<IActionResult> PutStatus(UpdateStatusDto dto);
        Task<IActionResult> ResetPasswordAdmin(int id, ResetPasswordDto dto);
    }
}
