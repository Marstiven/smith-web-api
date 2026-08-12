using InventoryAPI.Common;
using InventoryAPI.Data;
using InventoryAPI.Models;
using InventoryAPI.DTOs;
using InventoryAPI.Hubs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.SignalR;

namespace InventoryAPI.Services
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<BookingService> _logger;
        private readonly IHubContext<NotificationHub> _hubContext;

        public BookingService(ApplicationDBContext context, ILogger<BookingService> logger, IHubContext<NotificationHub> hubContext)
        {
            _context = context;
            _logger = logger;
            _hubContext = hubContext;
        }

        public async Task<ActionResult<object>> GetBookings(int userId, bool isAdmin, int page, int pageSize)
        {
            _logger.LogDebug("Obteniendo citas - UserId: {UserId}, IsAdmin: {IsAdmin}, Page: {Page}, PageSize: {PageSize}", userId, isAdmin, page, pageSize);

            var query = _context.Bookings
                .Include(b => b.Service)
                .Include(b => b.User)
                .Include(b => b.Employee)
                .AsQueryable();

            if (!isAdmin)
                query = query.Where(b => b.UserId == userId || b.EmployeeId == userId);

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
                    EmployeeId = b.EmployeeId,
                    EmployeeName = b.Employee != null ? $"{b.Employee.Name} {b.Employee.LastName}" : null,
                    CancellationReason = b.CancellationReason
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

        public async Task<ActionResult<ApiResponseDto<object>>> GetDayFull(int? employeeId = null)
        {
            try
            {
                var hoy = DateTime.Today;
                var tresMesesDespues = hoy.AddMonths(3);
                const int LimiteMinutosDia = 480;

                var query = _context.Bookings
                    .Where(b => b.Status != "Cancelled" && b.AppointmentDate >= hoy && b.AppointmentDate < tresMesesDespues);

                int totalTechnicians = 1;
                if (employeeId.HasValue)
                {
                    query = query.Where(b => b.EmployeeId == employeeId.Value);
                }
                else
                {
                    var techCount = await _context.Users
                        .CountAsync(u => u.RoleId == 1 || u.RoleId == 2 || (u.Role != null && (u.Role.Name == "Technician" || u.Role.Name == "Admin")));
                    if (techCount > 0) totalTechnicians = techCount;
                }

                var bookings = await query.ToListAsync();

                var fullDays = bookings
                    .GroupBy(b => b.AppointmentDate.Date)
                    .Where(g => g.Sum(b => b.DurationMinutesSnapshot) >= (LimiteMinutosDia * totalTechnicians))
                    .Select(g => g.Key.ToString("yyyy-MM-dd"))
                    .ToList();

                return new OkObjectResult(new ApiResponseDto<object>(
                    Data: fullDays, Message: ""
                ));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al obtener días llenos");
                return new OkObjectResult(new ApiResponseDto<object>(
                    Data: new List<string>(), Message: ""
                ));
            }
        }

        public async Task<ActionResult<ApiResponseDto<object>>> GetHoursbyDay(string date, int? employeeId = null)
        {
            _logger.LogDebug("Obteniendo horas ocupadas - Date: {Date}, EmployeeId: {EmployeeId}", date, employeeId);

            if (!DateTime.TryParse(date, out DateTime targetDate))
            {
                _logger.LogWarning("Formato de fecha inválido - Date: {Date}", date);
                return new BadRequestObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Formato de fecha inválido. Use yyyy-MM-dd"
                ));
            }

            var dayStart = targetDate.Date;
            var dayEnd = dayStart.AddDays(1);

            var activeBookings = await _context.Bookings
                .Where(b => b.Status != "Cancelled" && b.AppointmentDate >= dayStart && b.AppointmentDate < dayEnd)
                .ToListAsync();

            if (employeeId.HasValue)
            {
                var bookingsTech = activeBookings
                    .Where(b => b.EmployeeId == employeeId.Value)
                    .OrderBy(b => b.AppointmentDate)
                    .Select(b => new
                    {
                        inicio = b.AppointmentDate.ToString("HH:mm"),
                        fin = b.AppointmentDate.AddMinutes(b.DurationMinutesSnapshot).ToString("HH:mm")
                    })
                    .ToList();

                return new OkObjectResult(new ApiResponseDto<object>(
                    Data: bookingsTech, Message: ""
                ));
            }

            var activeTechs = await _context.Users
                .Where(u => u.RoleId == 1 || u.RoleId == 2 || (u.Role != null && (u.Role.Name == "Technician" || u.Role.Name == "Admin")))
                .Select(u => u.Id)
                .ToListAsync();

            if (activeTechs.Count == 0)
            {
                return new OkObjectResult(new ApiResponseDto<object>(Data: new List<object>(), Message: ""));
            }

            var blockedIntervals = new List<object>();
            var ranges = new int[][] { new[] { 7, 10 }, new[] { 14, 17 } };
            foreach (var range in ranges)
            {
                for (int hour = range[0]; hour <= range[1]; hour++)
                {
                    foreach (int minute in new[] { 0, 30 })
                    {
                        var slotStart = new DateTime(targetDate.Year, targetDate.Month, targetDate.Day, hour, minute, 0);
                        var slotEnd = slotStart.AddMinutes(30);

                        var busyTechIds = activeBookings
                            .Where(b => b.EmployeeId.HasValue &&
                                        b.AppointmentDate < slotEnd &&
                                        b.AppointmentDate.AddMinutes(b.DurationMinutesSnapshot) > slotStart)
                            .Select(b => b.EmployeeId!.Value)
                            .Distinct()
                            .ToList();

                        var unassignedCount = activeBookings
                            .Count(b => !b.EmployeeId.HasValue &&
                                        b.AppointmentDate < slotEnd &&
                                        b.AppointmentDate.AddMinutes(b.DurationMinutesSnapshot) > slotStart);

                        int totalOccupiedSlots = busyTechIds.Count + unassignedCount;

                        if (totalOccupiedSlots >= activeTechs.Count)
                        {
                            blockedIntervals.Add(new
                            {
                                inicio = slotStart.ToString("HH:mm"),
                                fin = slotEnd.ToString("HH:mm")
                            });
                        }
                    }
                }
            }

            return new OkObjectResult(new ApiResponseDto<object>(
                Data: blockedIntervals, Message: ""
            ));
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

        public async Task<ActionResult<ApiResponseDto<BookingResponseDto>>> PostBooking(int userId, CreateBookingDto bookingDto)
        {
            _logger.LogInformation("Creando cita - UserId: {UserId}, ServiceId: {ServiceId}, AppointmentDate: {AppointmentDate}", userId, bookingDto.ServiceId, bookingDto.AppointmentDate);

            try
            {
                var service = await _context.Services.FindAsync(bookingDto.ServiceId);
                if (service == null)
                {
                    return new BadRequestObjectResult(new ApiResponseDto<BookingResponseDto>(
                        Data: null, Success: false, Message: "Servicio no encontrado."
                    ));
                }

                var startTime = bookingDto.AppointmentDate;
                var endTime = startTime.AddMinutes(service.DurationMinutes);
                var dayStart = startTime.Date;
                var dayEnd = dayStart.AddDays(1);

                var dayBookings = await _context.Bookings
                    .Where(b => b.Status != "Cancelled" && b.AppointmentDate >= dayStart.AddHours(-2) && b.AppointmentDate < dayEnd.AddHours(2))
                    .ToListAsync();

                int? assignedEmployeeId = bookingDto.EmployeeId;

                if (assignedEmployeeId.HasValue)
                {
                    var employee = await _context.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == assignedEmployeeId.Value);
                    if (employee == null)
                    {
                        return new BadRequestObjectResult(new ApiResponseDto<BookingResponseDto>(
                            Data: null, Success: false, Message: "El empleado seleccionado no existe."
                        ));
                    }

                    var isBusy = dayBookings.Any(b =>
                        b.EmployeeId == assignedEmployeeId.Value &&
                        b.AppointmentDate < endTime &&
                        b.AppointmentDate.AddMinutes(b.DurationMinutesSnapshot) > startTime);

                    if (isBusy)
                    {
                        return new BadRequestObjectResult(new ApiResponseDto<BookingResponseDto>(
                            Data: null, Success: false, Message: "El técnico seleccionado no está disponible en ese horario."
                        ));
                    }
                }
                else
                {
                    var activeTechs = await _context.Users
                        .Where(u => u.RoleId == 1 || u.RoleId == 2 || (u.Role != null && (u.Role.Name == "Technician" || u.Role.Name == "Admin")))
                        .ToListAsync();

                    User? availableTech = null;
                    if (activeTechs.Count > 0)
                    {
                        foreach (var tech in activeTechs)
                        {
                            var isBusy = dayBookings.Any(b =>
                                b.EmployeeId == tech.Id &&
                                b.AppointmentDate < endTime &&
                                b.AppointmentDate.AddMinutes(b.DurationMinutesSnapshot) > startTime);

                            if (!isBusy)
                            {
                                availableTech = tech;
                                break;
                            }
                        }
                        if (availableTech != null)
                        {
                            assignedEmployeeId = availableTech.Id;
                        }
                    }

                    if (assignedEmployeeId == null && activeTechs.Count > 0)
                    {
                        return new BadRequestObjectResult(new ApiResponseDto<BookingResponseDto>(
                            Data: null, Success: false, Message: "No hay ningún técnico disponible en el horario seleccionado."
                        ));
                    }
                }

                var booking = new Booking
                {
                    UserId = userId,
                    ServiceId = bookingDto.ServiceId,
                    EmployeeId = assignedEmployeeId,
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
                if (booking.EmployeeId.HasValue)
                {
                    await _context.Entry(booking).Reference(b => b.Employee).LoadAsync();
                }

                _logger.LogInformation("Cita creada - ID: {BookingId}, UserId: {UserId}, EmployeeId: {EmployeeId}, Status: {Status}", booking.Id, userId, booking.EmployeeId, booking.Status);

                try
                {
                    await _context.Entry(booking).Reference(b => b.User).LoadAsync();
                    var customerName = booking.User != null ? $"{booking.User.Name} {booking.User.LastName}" : "Cliente";

                    await _hubContext.Clients.All.SendAsync("NewBookingCreated", new
                    {
                        bookingId = booking.Id,
                        customerName,
                        serviceName = booking.ServiceNameSnapshot,
                        appointmentDate = booking.AppointmentDate.ToString("yyyy-MM-dd HH:mm"),
                        employeeId = booking.EmployeeId,
                        message = $"Nueva cita agendada por {customerName} para \"{booking.ServiceNameSnapshot}\" el {booking.AppointmentDate:dd/MM/yyyy} a las {booking.AppointmentDate:HH:mm} hs."
                    });
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error al enviar notificación SignalR de nueva cita {BookingId}", booking.Id);
                }

                var response = new BookingResponseDto
                {
                    Id = booking.Id,
                    UserId = booking.UserId,
                    ServiceId = booking.ServiceId,
                    EmployeeId = booking.EmployeeId,
                    Employee = booking.Employee != null ? new UserSummaryDto
                    {
                        Id = booking.Employee.Id,
                        Name = booking.Employee.Name,
                        LastName = booking.Employee.LastName,
                        Username = booking.Employee.Username,
                        Email = booking.Employee.Email
                    } : null,
                    AppointmentDate = booking.AppointmentDate,
                    Status = booking.Status,
                    ServiceNameSnapshot = booking.ServiceNameSnapshot,
                    PriceCharged = booking.PriceCharged,
                    DurationMinutesSnapshot = booking.DurationMinutesSnapshot,
                    Notes = booking.Notes,
                    CancellationReason = booking.CancellationReason,
                    CreatedAt = booking.CreatedAt,
                    Service = booking.Service != null ? new ServiceSummaryDto
                    {
                        Id = booking.Service.Id,
                        Name = booking.Service.Name,
                        Price = booking.Service.Price,
                        DurationMinutes = booking.Service.DurationMinutes
                    } : null
                };

                return new OkObjectResult(new ApiResponseDto<BookingResponseDto>(
                    Data: response, Message: "Cita creada exitosamente."
                ));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error general al crear cita - UserId: {UserId}", userId);
                return new BadRequestObjectResult(new ApiResponseDto<BookingResponseDto>(
                    Data: null, Success: false, Message: $"Error al procesar la reserva: {ex.Message}"
                ));
            }
        }

        public async Task<ActionResult<ApiResponseDto<BookingResponseDto>>> GetBooking(int id, int userId, bool isAdmin)
        {
            _logger.LogDebug("Obteniendo cita - ID: {BookingId}, UserId: {UserId}, IsAdmin: {IsAdmin}", id, userId, isAdmin);

            var booking = await _context.Bookings
                .Include(b => b.Service)
                .Include(b => b.User)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking == null)
            {
                _logger.LogWarning("Cita no encontrada - ID: {BookingId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<BookingResponseDto>(
                    Data: null, Success: false, Message: "Cita no encontrada."
                ));
            }

            if (booking.UserId != userId && !isAdmin)
            {
                _logger.LogWarning("Acceso denegado a cita - BookingId: {BookingId}, UserId: {UserId}, OwnerId: {OwnerId}", id, userId, booking.UserId);
                return new UnauthorizedObjectResult(new ApiResponseDto<BookingResponseDto>(
                    Data: null, Success: false, Message: "No tienes permiso para ver esta cita."
                ));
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

            return new OkObjectResult(new ApiResponseDto<BookingResponseDto>(
                Data: response, Message: ""
            ));
        }

        public async Task<IActionResult> ConfirmBooking(int id, int userId)
        {
            _logger.LogInformation("Confirmando cita - ID: {BookingId}, UserId: {UserId}", id, userId);

            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
            {
                _logger.LogWarning("Intento de confirmar cita inexistente - ID: {BookingId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Cita no encontrada."
                ));
            }

            if (booking.UserId != userId)
            {
                _logger.LogWarning("Acceso denegado al confirmar cita - BookingId: {BookingId}, UserId: {UserId}, OwnerId: {OwnerId}", id, userId, booking.UserId);
                return new UnauthorizedObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "No tienes permiso para confirmar esta cita."
                ));
            }

            if (booking.Status != "Pending")
            {
                _logger.LogWarning("Estado inválido para confirmar - BookingId: {BookingId}, Status: {Status}", id, booking.Status);
                return new BadRequestObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Solo puedes confirmar citas con estado Pending."
                ));
            }

            booking.Status = "Confirmed";
            booking.lastUpdated = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Cita confirmada - ID: {BookingId}, Status: {Status}", id, booking.Status);
            return new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: "Cita confirmada exitosamente."
            ));
        }

        public async Task<ActionResult<object>> GetCustomerBookings(int customerId, int page, int pageSize)
        {
            _logger.LogDebug("Obteniendo historial de citas del cliente - CustomerId: {CustomerId}, Page: {Page}, PageSize: {PageSize}", customerId, page, pageSize);

            var query = _context.Bookings
                .Include(b => b.Service)
                .Include(b => b.User)
                .Where(b => b.UserId == customerId);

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

            _logger.LogInformation("Historial de citas obtenido - CustomerId: {CustomerId}, Count: {Count}, Total: {Total}", customerId, bookings.Count, totalCount);
            return new OkObjectResult(new
            {
                data = bookings,
                totalCount,
                page,
                pageSize
            });
        }

        public async Task<IActionResult> CancelBooking(int id, int userId, bool isTechOrAdmin, CancelBookingDto dto)
        {
            _logger.LogInformation("Cancelando cita - ID: {BookingId}, UserId: {UserId}, IsTechOrAdmin: {IsTechOrAdmin}", id, userId, isTechOrAdmin);

            if (string.IsNullOrWhiteSpace(dto?.Reason))
            {
                return new BadRequestObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "El motivo de cancelación es obligatorio."
                ));
            }

            var booking = await _context.Bookings.FindAsync(id);
            if (booking == null)
            {
                _logger.LogWarning("Intento de cancelar cita inexistente - ID: {BookingId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Cita no encontrada."
                ));
            }

            if (booking.UserId != userId && booking.EmployeeId != userId && !isTechOrAdmin)
            {
                _logger.LogWarning("Acceso denegado al cancelar cita - BookingId: {BookingId}, UserId: {UserId}, OwnerId: {OwnerId}", id, userId, booking.UserId);
                return new UnauthorizedObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "No tienes permiso para cancelar esta cita."
                ));
            }

            if (booking.Status != "Pending" && booking.Status != "Confirmed")
            {
                _logger.LogWarning("Estado inválido para cancelar - BookingId: {BookingId}, Status: {Status}", id, booking.Status);
                return new BadRequestObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Solo puedes cancelar citas con estado Pending o Confirmed."
                ));
            }

            booking.Status = "Cancelled";
            booking.CancellationReason = dto.Reason.Trim();
            booking.lastUpdated = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Cita cancelada - ID: {BookingId}, Status: {Status}, Reason: {Reason}", id, booking.Status, booking.CancellationReason);
            return new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: "Cita cancelada exitosamente."
            ));
        }

        public async Task<ActionResult<ApiResponseDto<object>>> GetTechnicians()
        {
            var technicians = await _context.Users
                .Where(u => u.RoleId == 2 || (u.Role != null && (u.Role.Name == "Technician")))
                .Select(u => new UserSummaryDto
                {
                    Id = u.Id,
                    Name = u.Name,
                    LastName = u.LastName,
                    Username = u.Username,
                    Email = u.Email
                })
                .ToListAsync();

            return new OkObjectResult(new ApiResponseDto<object>(
                Data: technicians, Message: "Técnicos obtenidos exitosamente."
            ));
        }
    }
}
