using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using InventoryAPI.Services;
using InventoryAPI.DTOs;

namespace InventoryAPI.Controllers
{
    [Authorize]
    [EnableRateLimiting("api_policy")]
    [Route("api/[controller]")]
    [ApiController]
    public class BookingsController : ControllerBase
    {
        private readonly IBookingService _bookingService;

        public BookingsController(IBookingService bookingService)
        {
            _bookingService = bookingService;
        }

        [HttpGet]
        public async Task<ActionResult<object>> GetBookings(int page = 1, int pageSize = 10)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new { message = "Sesi�n inv�lida." });
            
            int userId = int.Parse(userIdClaim);
            bool isAdmin = User.IsInRole("Admin");

            var result = await _bookingService.GetBookings(userId, isAdmin, page, pageSize);
            return result;
        }

        [HttpGet("full-days")]
        public async Task<ActionResult<Dictionary<string, List<string>>>> GetDayFull()
        {
            var result = await _bookingService.GetDayFull();
            return result;
        }

        [HttpGet("day/{day}")]
        public async Task<ActionResult<object>> GetBookingsByDay(int day, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
        {
            var userId = int.Parse(User.FindFirst(ClaimTypes.NameIdentifier)?.Value!);
            bool isAdmin = User.IsInRole("Admin");

            var result = await _bookingService.GetBookingsByDay(userId, isAdmin, day, page, pageSize);
            return result;
        }

        [HttpPost]
        public async Task<ActionResult<BookingResponseDto>> PostBooking([FromBody] CreateBookingDto bookingDto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized();
            
            int userId = int.Parse(userIdClaim);

            var result = await _bookingService.PostBooking(userId, bookingDto);
            return result;
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<BookingResponseDto>> GetBooking(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized();
            
            int userId = int.Parse(userIdClaim);
            bool isAdmin = User.IsInRole("Admin");

            var result = await _bookingService.GetBooking(id, userId, isAdmin);
            return result;
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteBooking(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim)) return Unauthorized();
            
            int userId = int.Parse(userIdClaim);
            bool isAdmin = User.IsInRole("Admin");

            var result = await _bookingService.DeleteBooking(id, userId, isAdmin);
            return result;
        }
    }
}