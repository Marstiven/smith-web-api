using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using InventoryAPI.Common;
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
                return Unauthorized(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Sesión inválida."
                ));
            
            int userId = int.Parse(userIdClaim);
            bool isAdmin = User.IsInRole("Admin");

            var result = await _bookingService.GetBookings(userId, isAdmin, page, pageSize);
            return result;
        }

        [HttpGet("full-days")]
        public async Task<ActionResult<ApiResponseDto<object>>> GetDayFull([FromQuery] int? employeeId = null)
        {
            var result = await _bookingService.GetDayFull(employeeId);
            return result;
        }

        [HttpGet("hours-by-day")]
        public async Task<ActionResult<ApiResponseDto<object>>> GetHoursByDay([FromQuery] string date, [FromQuery] int? employeeId = null)
        {
            var result = await _bookingService.GetHoursbyDay(date, employeeId);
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

        [HttpGet("customer/{customerId}")]
        [Authorize(Roles = "Technician,Admin")]
        public async Task<ActionResult<object>> GetCustomerBookings(int customerId, [FromQuery] int page = 1, [FromQuery] int pageSize = 10)
        {
            var result = await _bookingService.GetCustomerBookings(customerId, page, pageSize);
            return result;
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponseDto<BookingResponseDto>>> PostBooking([FromBody] CreateBookingDto bookingDto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new ApiResponseDto<BookingResponseDto>(
                    Data: null, Success: false, Message: "Sesión inválida."
                ));
            
            int userId = int.Parse(userIdClaim);

            var result = await _bookingService.PostBooking(userId, bookingDto);
            return result;
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ApiResponseDto<BookingResponseDto>>> GetBooking(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new ApiResponseDto<BookingResponseDto>(
                    Data: null, Success: false, Message: "Sesión inválida."
                ));
            
            int userId = int.Parse(userIdClaim);
            bool isAdmin = User.IsInRole("Admin");

            var result = await _bookingService.GetBooking(id, userId, isAdmin);
            return result;
        }

        [HttpGet("technicians")]
        public async Task<ActionResult<ApiResponseDto<object>>> GetTechnicians()
        {
            var result = await _bookingService.GetTechnicians();
            return result;
        }

        [HttpPatch("{id}/cancel")]
        public async Task<IActionResult> CancelBooking(int id, [FromBody] CancelBookingDto cancelDto)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Sesión inválida."
                ));

            int userId = int.Parse(userIdClaim);
            bool isTechOrAdmin = User.IsInRole("Technician") || User.IsInRole("Admin");

            var result = await _bookingService.CancelBooking(id, userId, isTechOrAdmin, cancelDto);
            return result;
        }

        [HttpPatch("{id}/confirm")]
        public async Task<IActionResult> ConfirmBooking(int id)
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Sesión inválida."
                ));

            int userId = int.Parse(userIdClaim);
            var result = await _bookingService.ConfirmBooking(id, userId);
            return result;
        }
    }
}
