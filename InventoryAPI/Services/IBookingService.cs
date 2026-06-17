using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Generic;

namespace InventoryAPI.Services
{
    public interface IBookingService
    {
        Task<ActionResult<object>> GetBookings(int userId, bool isAdmin, int page, int pageSize);
        Task<ActionResult<Dictionary<string, List<string>>>> GetDayFull();
        Task<ActionResult<IEnumerable<Booking>>> GetBookingsByDay(int userId, bool isAdmin, int day);
        Task<ActionResult<Booking>> PostBooking(int userId, Booking booking);
        Task<ActionResult<Booking>> GetBooking(int id, int userId, bool isAdmin);
        Task<IActionResult> DeleteBooking(int id, int userId, bool isAdmin);
    }
}
