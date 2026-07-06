using InventoryAPI.Data;
using InventoryAPI.Models;
using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Collections.Generic;

namespace InventoryAPI.Services
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<BookingService> _logger;

        public BookingService(ApplicationDBContext context, ILogger<BookingService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<ActionResult<object>> GetBookings(int userId, bool isAdmin, int page, int pageSize)
        {
            _logger.LogDebug("Obteniendo citas - UserId: {UserId}, IsAdmin: {IsAdmin}, Page: {Page}, PageSize: {PageSize}", userId, isAdmin, page, pageSize);

            var query = _context.Bookings
                .Include(b => b.Service)
                .Include(b => b.User)
                .AsQueryable();

            if (!isAdmin)
                query = query.Where(b => b.UserId == userId);

            var totalCount = await query.CountAsync();

            var bookings = await query
                .OrderByDescending(b => b.AppointmentDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(b => new BookingListItemDto
                {
                    Id = b.Id,
                    AppointmentDate = b.AppointmentDate,
                    Status = b.Status,
                    ServiceName = b.Service != null ? b.Service.Name : string.Empty,
                    PriceCharged = b.Service != null ? b.Service.Price : 0,
                    DurationMinutes = b.Service != null ? b.Service.DurationMinutes : 0,
                    CustomerName = b.User != null ? $"{b.User.Name} {b.User.LastName}" : string.Empty,
                    EmployeeName = null
                })
                .ToListAsync();

            _logger.LogInformation("Citas obtenidas - Count: {Count}, Total: {Total}", bookings.Count, totalCount);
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
            _logger.LogDebug("Obteniendo disponibilidad completa de días");
            var allBookings = await _context.Bookings.ToListAsync();

            var availability = allBookings
                .GroupBy(b => b.AppointmentDate.ToString("yyyy-MM-dd"))
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(b => b.AppointmentDate.ToString("HH:mm")).ToList()
                );

            _logger.LogInformation("Disponibilidad de días obtenida - Days: {Days}", availability.Count);
            return new OkObjectResult(availability);
        }

        public async Task<ActionResult<object>> GetBookingsByDay(int userId, bool isAdmin, int day, int page = 1, int pageSize = 50)
        {
            _logger.LogDebug("Obteniendo citas por día - UserId: {UserId}, IsAdmin: {IsAdmin}, Day: {Day}, Page: {Page}", userId, isAdmin, day, page);

            var query = _context.Bookings
                .Include(b => b.Service)
                .Include(b => b.User)
                .AsQueryable();

            var targetDate = DateTime.Today.AddDays(day);
            query = query.Where(b => b.AppointmentDate.Date == targetDate.Date);

            if (!isAdmin)
                query = query.Where(b => b.UserId == userId);

            var totalCount = await query.CountAsync();

            var bookings = await query
                .OrderBy(b => b.AppointmentDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            _logger.LogInformation("Citas por día obtenidas - Day: {Day}, Count: {Count}, Total: {Total}", day, bookings.Count, totalCount);
            return new OkObjectResult(new
            {
                data = bookings,
                totalCount,
                page,
                pageSize
            });
        }

        public async Task<ActionResult<BookingResponseDto>> PostBooking(int userId, CreateBookingDto bookingDto)
        {
            _logger.LogInformation("Creando cita - UserId: {UserId}, ServiceId: {ServiceId}, AppointmentDate: {AppointmentDate}", userId, bookingDto.ServiceId, bookingDto.AppointmentDate);

            var service = await _context.Services.FindAsync(bookingDto.ServiceId);
            if (service == null)
            {
                return new BadRequestObjectResult(new { message = "Servicio no encontrado." });
            }

            var booking = new Booking
            {
                UserId = userId,
                ServiceId = bookingDto.ServiceId,
                AppointmentDate = bookingDto.AppointmentDate,
                Status = "Pending",
                CreatedAt = DateTime.UtcNow,
                ServiceNameSnapshot = service.Name,
                PriceCharged = service.Price,
                DurationMinutesSnapshot = service.DurationMinutes,
                Notes = bookingDto.Notes
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();

            await _context.Entry(booking).Reference(b => b.Service).LoadAsync();

            _logger.LogInformation("Cita creada - ID: {BookingId}, UserId: {UserId}, Status: {Status}", booking.Id, userId, booking.Status);

            var response = new BookingResponseDto
            {
                Id = booking.Id,
                UserId = booking.UserId,
                ServiceId = booking.ServiceId,
                AppointmentDate = booking.AppointmentDate,
                Status = booking.Status,
                ServiceNameSnapshot = booking.ServiceNameSnapshot,
                PriceCharged = booking.PriceCharged,
                DurationMinutesSnapshot = booking.DurationMinutesSnapshot,
                Notes = booking.Notes,
                CreatedAt = booking.CreatedAt,
                Service = booking.Service != null ? new ServiceSummaryDto
                {
                    Id = booking.Service.Id,
                    Name = booking.Service.Name,
                    Price = booking.Service.Price,
                    DurationMinutes = booking.Service.DurationMinutes
                } : null
            };

            return new CreatedAtActionResult("GetBooking", "Bookings", new { id = booking.Id }, response);
        }

        public async Task<ActionResult<BookingResponseDto>> GetBooking(int id, int userId, bool isAdmin)
        {
            _logger.LogDebug("Obteniendo cita - ID: {BookingId}, UserId: {UserId}, IsAdmin: {IsAdmin}", id, userId, isAdmin);

            var booking = await _context.Bookings
                .Include(b => b.Service)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                _logger.LogWarning("Cita no encontrada - ID: {BookingId}", id);
                return new NotFoundResult();
            }

            if (booking.UserId != userId && !isAdmin)
            {
                _logger.LogWarning("Acceso denegado a cita - BookingId: {BookingId}, UserId: {UserId}, OwnerId: {OwnerId}", id, userId, booking.UserId);
                return new ForbidResult();
            }

            _logger.LogInformation("Cita obtenida - ID: {BookingId}", id);

            var response = new BookingResponseDto
            {
                Id = booking.Id,
                UserId = booking.UserId,
                ServiceId = booking.ServiceId,
                AppointmentDate = booking.AppointmentDate,
                Status = booking.Status,
                ServiceNameSnapshot = booking.ServiceNameSnapshot,
                PriceCharged = booking.PriceCharged,
                DurationMinutesSnapshot = booking.DurationMinutesSnapshot,
                Notes = booking.Notes,
                CreatedAt = booking.CreatedAt,
                Service = booking.Service != null ? new ServiceSummaryDto
                {
                    Id = booking.Service.Id,
                    Name = booking.Service.Name,
                    Price = booking.Service.Price,
                    DurationMinutes = booking.Service.DurationMinutes
                } : null,
                User = booking.User != null ? new UserSummaryDto
                {
                    Id = booking.User.Id,
                    Name = booking.User.Name,
                    LastName = booking.User.LastName,
                    Username = booking.User.Username,
                    Email = booking.User.Email
                } : null
            };

            return new OkObjectResult(response);
        }

        public async Task<IActionResult> DeleteBooking(int id, int userId, bool isAdmin)
        {
            _logger.LogInformation("Eliminando cita - ID: {BookingId}, UserId: {UserId}, IsAdmin: {IsAdmin}", id, userId, isAdmin);

            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
            {
                _logger.LogWarning("Intento de eliminar cita inexistente - ID: {BookingId}", id);
                return new NotFoundResult();
            }

            if (booking.UserId != userId && !isAdmin)
            {
                _logger.LogWarning("Acceso denegado al eliminar cita - BookingId: {BookingId}, UserId: {UserId}, OwnerId: {OwnerId}", id, userId, booking.UserId);
                return new ForbidResult();
            }

            _context.Bookings.Remove(booking);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Cita eliminada - ID: {BookingId}", id);
            return new NoContentResult();
        }
    }
}
