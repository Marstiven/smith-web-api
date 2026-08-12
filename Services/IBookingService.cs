using InventoryAPI.Common;
using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface IBookingService
    {
        Task<ActionResult<object>> GetBookings(int userId, bool isAdmin, int page, int pageSize);
        Task<ActionResult<ApiResponseDto<object>>> GetDayFull(int? employeeId = null);
        Task<ActionResult<object>> GetBookingsByDay(int userId, bool isAdmin, int day, int page = 1, int pageSize = 50);
        Task<ActionResult<ApiResponseDto<object>>> GetHoursbyDay(string date, int? employeeId = null);
        Task<ActionResult<ApiResponseDto<BookingResponseDto>>> PostBooking(int userId, CreateBookingDto bookingDto);
        Task<ActionResult<ApiResponseDto<BookingResponseDto>>> GetBooking(int id, int userId, bool isAdmin);
        Task<IActionResult> CancelBooking(int id, int userId, bool isTechOrAdmin, CancelBookingDto dto);
        Task<IActionResult> ConfirmBooking(int id, int userId);
        Task<ActionResult<object>> GetCustomerBookings(int customerId, int page, int pageSize);
        Task<ActionResult<ApiResponseDto<object>>> GetTechnicians();
    }
}
