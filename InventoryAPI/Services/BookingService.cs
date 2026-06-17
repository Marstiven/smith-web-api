using InventoryAPI.Data;
using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;

namespace InventoryAPI.Services
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDBContext _context;

        public BookingService(ApplicationDBContext context)
        {
            _context = context;
        }

        public async Task<ActionResult<object>> GetBookings(int userId, bool isAdmin, int page, int pageSize)
        {
            var query = _context.Bookings
                .Include(b => b.Service)
                .Include(b => b.User)
                .AsQueryable();

            //if (!isAdmin)
            //    query = query.Where(b => b.UserId == userId);

            var totalCount = await query.CountAsync();

            var bookings = await query
                .OrderByDescending(b => b.AppointmentDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(b => new
                {
                    b.Id,
                    b.UserId,
                    b.ServiceId,
                    b.AppointmentDate,
                    b.Status,
                    b.CreatedAt,
                    Service = b.Service != null ? new { b.Service.Id, b.Service.Name } : null,
                    User = b.User != null ? new { b.User.Id, b.User.Name, b.User.LastName, b.User.Email } : null
                })
                .ToListAsync();

            return new OkObjectResult(new
            {
                data = bookings,
                totalCount,
                page,
                pageSize
            });
        }

        public async Task<ActionResult<Dictionary<string, List<string>>>> GetDayFull()
        {
            var allBookings = await _context.Bookings.ToListAsync();

            var availability = allBookings
                .GroupBy(b => b.AppointmentDate.ToString("yyyy-MM-dd"))
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(b => b.AppointmentDate.ToString("HH:mm")).ToList()
                );

            return new OkObjectResult(availability);
        }

        public async Task<ActionResult<IEnumerable<Booking>>> GetBookingsByDay(int userId, bool isAdmin, int day)
        {
            if (isAdmin)
            {
                return await _context.Bookings.Include(b => b.Service).ToListAsync();
            }

            return await _context.Bookings
                .Where(b => b.UserId == userId)
                .Include(b => b.Service)
                .ToListAsync();
        }

        public async Task<ActionResult<Booking>> PostBooking(int userId, Booking booking)
        {
            booking.UserId = userId;
            booking.Status = "Pending";
            booking.CreatedAt = DateTime.UtcNow;

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            await _context.Entry(booking).Reference(b => b.Service).LoadAsync();

            return new CreatedAtActionResult("GetBooking", "Bookings", new { id = booking.Id }, booking);
        }

        public async Task<ActionResult<Booking>> GetBooking(int id, int userId, bool isAdmin)
        {
            var booking = await _context.Bookings
                .Include(b => b.Service)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null) return new NotFoundResult();

            if (booking.UserId != userId && !isAdmin)
            {
                return new ForbidResult();
            }

            return new OkObjectResult(booking);
        }

        public async Task<IActionResult> DeleteBooking(int id, int userId, bool isAdmin)
        {
            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null) return new NotFoundResult();

            if (booking.UserId != userId && !isAdmin) return new ForbidResult();

            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();

            return new NoContentResult();
        }
    }
}
