using InventoryAPI.Data;
using InventoryAPI.DTOs;
using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<DashboardService> _logger;

        public DashboardService(ApplicationDBContext context, ILogger<DashboardService> logger)
        {
            _context = context;
            _logger = logger;
        }

        // ───────────────────── TECHNICIAN ─────────────────────

        public async Task<ActionResult<TechnicianDashboardSummaryDto>> GetTechnicianDashboard(int userId)
        {
            var stats = (OkObjectResult)(await GetTechnicianStats(userId)).Result!;
            var today = (OkObjectResult)(await GetTodayAppointments(userId)).Result!;
            var upcoming = (OkObjectResult)(await GetUpcomingWeekAppointments(userId)).Result!;
            var alerts = (OkObjectResult)(await GetStockAlerts()).Result!;

            return new OkObjectResult(new TechnicianDashboardSummaryDto
            {
                Stats = (TechnicianStatsDto)stats.Value!,
                TodayAppointments = (List<TechnicianAppointmentDto>)today.Value!,
                UpcomingWeekAppointments = (List<TechnicianAppointmentDto>)upcoming.Value!,
                StockAlerts = (List<ProductStockAlertDto>)alerts.Value!
            });
        }

        public async Task<ActionResult<TechnicianStatsDto>> GetTechnicianStats(int userId)
        {
            _logger.LogDebug("Getting technician stats for user {UserId}", userId);

            var now = DateTime.UtcNow;
            var todayStart = now.Date;
            var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var bookingsQuery = _context.Bookings.Where(b => b.EmployeeId == userId);

            var todayCount = await bookingsQuery.CountAsync(b => b.AppointmentDate >= todayStart && b.AppointmentDate < todayStart.AddDays(1));
            var pendingCount = await bookingsQuery.CountAsync(b => b.Status == "Pending");
            var confirmedCount = await bookingsQuery.CountAsync(b => b.Status == "Confirmed");
            var completedThisMonth = await bookingsQuery.CountAsync(b => b.Status == "Completed" && b.AppointmentDate >= monthStart);
            var assignedServices = await bookingsQuery.Select(b => b.ServiceId).Distinct().CountAsync();
            var lowStockCount = await _context.Products.CountAsync(p => p.Stock > 0 && p.Stock <= p.MinStock);
            var outOfStockCount = await _context.Products.CountAsync(p => p.Stock == 0);

            _logger.LogInformation("Technician stats retrieved for user {UserId}", userId);

            return new OkObjectResult(new TechnicianStatsDto
            {
                TodayAppointmentsCount = todayCount,
                PendingAppointmentsCount = pendingCount,
                ConfirmedAppointmentsCount = confirmedCount,
                CompletedThisMonthCount = completedThisMonth,
                AssignedServicesCount = assignedServices,
                LowStockProductsCount = lowStockCount,
                OutOfStockProductsCount = outOfStockCount
            });
        }

        public async Task<ActionResult<List<TechnicianAppointmentDto>>> GetTodayAppointments(int userId)
        {
            _logger.LogDebug("Getting today's appointments for technician {UserId}", userId);

            var todayStart = DateTime.UtcNow.Date;
            var todayEnd = todayStart.AddDays(1);

            var appointments = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.User)
                .Include(b => b.Service)
                .Where(b => b.EmployeeId == userId && b.AppointmentDate >= todayStart && b.AppointmentDate < todayEnd)
                .OrderBy(b => b.AppointmentDate)
                .Select(b => new TechnicianAppointmentDto
                {
                    Id = b.Id,
                    AppointmentDate = b.AppointmentDate,
                    Status = b.Status,
                    CustomerName = b.User != null ? $"{b.User.Name} {b.User.LastName}" : string.Empty,
                    CustomerPhone = b.User != null ? b.User.Telefono : string.Empty,
                    ServiceName = b.Service != null ? b.Service.Name : b.ServiceNameSnapshot,
                    ServiceDurationMinutes = b.DurationMinutesSnapshot,
                    PriceCharged = b.PriceCharged,
                    Notes = b.Notes
                })
                .ToListAsync();

            _logger.LogInformation("Today's appointments for technician {UserId}: {Count}", userId, appointments.Count);
            return new OkObjectResult(appointments);
        }

        public async Task<ActionResult<List<TechnicianAppointmentDto>>> GetUpcomingWeekAppointments(int userId)
        {
            _logger.LogDebug("Getting upcoming week appointments for technician {UserId}", userId);

            var now = DateTime.UtcNow;
            var weekEnd = now.AddDays(7);

            var appointments = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.User)
                .Include(b => b.Service)
                .Where(b => b.EmployeeId == userId && b.AppointmentDate >= now && b.AppointmentDate <= weekEnd)
                .OrderBy(b => b.AppointmentDate)
                .Select(b => new TechnicianAppointmentDto
                {
                    Id = b.Id,
                    AppointmentDate = b.AppointmentDate,
                    Status = b.Status,
                    CustomerName = b.User != null ? $"{b.User.Name} {b.User.LastName}" : string.Empty,
                    CustomerPhone = b.User != null ? b.User.Telefono : string.Empty,
                    ServiceName = b.Service != null ? b.Service.Name : b.ServiceNameSnapshot,
                    ServiceDurationMinutes = b.DurationMinutesSnapshot,
                    PriceCharged = b.PriceCharged,
                    Notes = b.Notes
                })
                .ToListAsync();

            _logger.LogInformation("Upcoming week appointments for technician {UserId}: {Count}", userId, appointments.Count);
            return new OkObjectResult(appointments);
        }

        public async Task<ActionResult<List<ProductStockAlertDto>>> GetStockAlerts()
        {
            _logger.LogDebug("Getting stock alerts");

            var alerts = await _context.Products
                .AsNoTracking()
                .Where(p => p.Stock <= p.MinStock)
                .OrderBy(p => p.Stock)
                .Select(p => new ProductStockAlertDto
                {
                    ProductId = p.Id,
                    ProductCode = p.Code,
                    ProductName = p.Name,
                    CurrentStock = p.Stock,
                    MinStock = p.MinStock,
                    IsLowStock = p.Stock > 0 && p.Stock <= p.MinStock,
                    IsOutOfStock = p.Stock == 0
                })
                .ToListAsync();

            _logger.LogInformation("Stock alerts retrieved: {Count}", alerts.Count);
            return new OkObjectResult(alerts);
        }

        // ───────────────────── CUSTOMER ─────────────────────

        public async Task<ActionResult<CustomerDashboardSummaryDto>> GetCustomerDashboard(int userId)
        {
            var stats = (OkObjectResult)(await GetCustomerStats(userId)).Result!;
            var upcoming = (OkObjectResult)(await GetUpcomingBookings(userId)).Result!;
            var purchases = (OkObjectResult)(await GetRecentPurchases(userId)).Result!;
            var featured = (OkObjectResult)(await GetFeaturedServices()).Result!;
            var next = (OkObjectResult)(await GetNextAppointment(userId)).Result!;

            return new OkObjectResult(new CustomerDashboardSummaryDto
            {
                Stats = (CustomerStatsDto)stats.Value!,
                UpcomingBookings = (List<CustomerBookingDto>)upcoming.Value!,
                RecentPurchases = (List<CustomerSaleDto>)purchases.Value!,
                FeaturedServices = (List<FeaturedServiceDto>)featured.Value!,
                NextAppointment = (CustomerBookingDto?)next.Value
            });
        }

        public async Task<ActionResult<CustomerStatsDto>> GetCustomerStats(int userId)
        {
            _logger.LogDebug("Getting customer stats for user {UserId}", userId);

            var now = DateTime.UtcNow;

            var upcomingCount = await _context.Bookings
                .CountAsync(b => b.UserId == userId && b.AppointmentDate >= now);

            var totalVisits = await _context.Bookings
                .CountAsync(b => b.UserId == userId && b.Status == "Completed");

            var totalSpent = await _context.Sales
                .Where(s => s.CustomerId == userId && s.Status == "Completed")
                .SumAsync(s => (decimal?)s.TotalPayable) ?? 0;

            var favoriteService = await _context.Bookings
                .AsNoTracking()
                .Where(b => b.UserId == userId && b.Status == "Completed")
                .GroupBy(b => b.ServiceNameSnapshot)
                .OrderByDescending(g => g.Count())
                .Select(g => g.Key)
                .FirstOrDefaultAsync();

            _logger.LogInformation("Customer stats retrieved for user {UserId}", userId);

            return new OkObjectResult(new CustomerStatsDto
            {
                UpcomingAppointmentsCount = upcomingCount,
                TotalVisitsCount = totalVisits,
                TotalSpent = totalSpent,
                FavoriteService = favoriteService
            });
        }

        public async Task<ActionResult<List<CustomerBookingDto>>> GetUpcomingBookings(int userId)
        {
            _logger.LogDebug("Getting upcoming bookings for customer {UserId}", userId);

            var now = DateTime.UtcNow;

            var bookings = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Service)
                .Include(b => b.Employee)
                .Where(b => b.UserId == userId && b.AppointmentDate >= now)
                .OrderBy(b => b.AppointmentDate)
                .Select(b => new CustomerBookingDto
                {
                    Id = b.Id,
                    AppointmentDate = b.AppointmentDate,
                    Status = b.Status,
                    ServiceName = b.Service != null ? b.Service.Name : b.ServiceNameSnapshot,
                    ServiceDurationMinutes = b.DurationMinutesSnapshot,
                    PriceCharged = b.PriceCharged,
                    EmployeeName = b.Employee != null ? $"{b.Employee.Name} {b.Employee.LastName}" : null,
                    Notes = b.Notes
                })
                .ToListAsync();

            _logger.LogInformation("Upcoming bookings for customer {UserId}: {Count}", userId, bookings.Count);
            return new OkObjectResult(bookings);
        }

        public async Task<ActionResult<List<CustomerSaleDto>>> GetRecentPurchases(int userId)
        {
            _logger.LogDebug("Getting recent purchases for customer {UserId}", userId);

            var purchases = await _context.Sales
                .AsNoTracking()
                .Include(s => s.SaleDetails)
                .Where(s => s.CustomerId == userId)
                .OrderByDescending(s => s.CreatedAt)
                .Take(20)
                .Select(s => new CustomerSaleDto
                {
                    Id = s.Id,
                    InvoiceNumber = s.InvoiceNumber,
                    TotalPayable = s.TotalPayable,
                    PaymentMethod = s.PaymentMethod,
                    Status = s.Status,
                    SaleChannel = s.SaleChannel,
                    CreatedAt = s.CreatedAt,
                    ItemsCount = s.SaleDetails.Count
                })
                .ToListAsync();

            _logger.LogInformation("Recent purchases for customer {UserId}: {Count}", userId, purchases.Count);
            return new OkObjectResult(purchases);
        }

        public async Task<ActionResult<List<FeaturedServiceDto>>> GetFeaturedServices()
        {
            _logger.LogDebug("Getting featured services");

            var services = await _context.Services
                .AsNoTracking()
                .Include(s => s.Category)
                .Where(s => s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new FeaturedServiceDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    Description = s.Description,
                    ImageUrl = s.ImageUrl,
                    Price = s.Price,
                    DurationMinutes = s.DurationMinutes,
                    CategoryName = s.Category != null ? s.Category.Name : null
                })
                .ToListAsync();

            _logger.LogInformation("Featured services retrieved: {Count}", services.Count);
            return new OkObjectResult(services);
        }

        public async Task<ActionResult<CustomerBookingDto?>> GetNextAppointment(int userId)
        {
            _logger.LogDebug("Getting next appointment for customer {UserId}", userId);

            var now = DateTime.UtcNow;

            var booking = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.Service)
                .Include(b => b.Employee)
                .Where(b => b.UserId == userId && b.AppointmentDate >= now)
                .OrderBy(b => b.AppointmentDate)
                .Select(b => new CustomerBookingDto
                {
                    Id = b.Id,
                    AppointmentDate = b.AppointmentDate,
                    Status = b.Status,
                    ServiceName = b.Service != null ? b.Service.Name : b.ServiceNameSnapshot,
                    ServiceDurationMinutes = b.DurationMinutesSnapshot,
                    PriceCharged = b.PriceCharged,
                    EmployeeName = b.Employee != null ? $"{b.Employee.Name} {b.Employee.LastName}" : null,
                    Notes = b.Notes
                })
                .FirstOrDefaultAsync();

            _logger.LogInformation("Next appointment for customer {UserId}: {Found}", userId, booking != null);
            return new OkObjectResult(booking);
        }

        // ───────────────────── ADMIN ─────────────────────

        public async Task<ActionResult<AdminDashboardSummaryDto>> GetAdminDashboard()
        {
            var stats = (OkObjectResult)(await GetAdminStats()).Result!;
            var bookings = (OkObjectResult)(await GetRecentBookings()).Result!;
            var lowStock = (OkObjectResult)(await GetLowStockProducts()).Result!;

            return new OkObjectResult(new AdminDashboardSummaryDto
            {
                Stats = (AdminDashboardStatsDto)stats.Value!,
                RecentBookings = (List<AdminRecentBookingDto>)bookings.Value!,
                LowStockProducts = (List<AdminLowStockProductDto>)lowStock.Value!
            });
        }

        public async Task<ActionResult<AdminDashboardStatsDto>> GetAdminStats()
        {
            _logger.LogDebug("Getting admin stats");

            var now = DateTime.UtcNow;
            var monthStart = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var prevMonthStart = monthStart.AddMonths(-1);
            var prevMonthEnd = monthStart.AddDays(-1);

            var totalUsers = await _context.Users.CountAsync();
            var activeTechnicians = await _context.Users.CountAsync(u => u.RoleId == 2 && u.Status == "Active");
            var totalProducts = await _context.Products.CountAsync();
            var lowStock = await _context.Products.CountAsync(p => p.Stock > 0 && p.Stock <= p.MinStock);
            var outOfStock = await _context.Products.CountAsync(p => p.Stock == 0);

            var monthlyRevenue = await _context.Sales
                .Where(s => s.CreatedAt >= monthStart && s.CreatedAt < monthStart.AddMonths(1) && s.Status == "Completed")
                .SumAsync(s => (decimal?)s.TotalPayable) ?? 0;

            var prevMonthRevenue = await _context.Sales
                .Where(s => s.CreatedAt >= prevMonthStart && s.CreatedAt < monthStart && s.Status == "Completed")
                .SumAsync(s => (decimal?)s.TotalPayable) ?? 0;

            var revenueChangePercent = prevMonthRevenue > 0
                ? Math.Round((monthlyRevenue - prevMonthRevenue) / prevMonthRevenue * 100, 1)
                : (monthlyRevenue > 0 ? 100 : 0);

            var pendingBookings = await _context.Bookings.CountAsync(b => b.Status == "Pending");
            var completedBookings = await _context.Bookings.CountAsync(b => b.Status == "Completed");
            var totalServices = await _context.Services.CountAsync();
            var activeServices = await _context.Services.CountAsync(s => s.IsActive);

            _logger.LogInformation("Admin stats retrieved");

            return new OkObjectResult(new AdminDashboardStatsDto
            {
                TotalUsers = totalUsers,
                ActiveTechnicians = activeTechnicians,
                TotalProducts = totalProducts,
                LowStockProducts = lowStock,
                OutOfStockProducts = outOfStock,
                MonthlyRevenue = monthlyRevenue,
                RevenueChangePercent = revenueChangePercent,
                PendingBookings = pendingBookings,
                CompletedBookings = completedBookings,
                TotalServices = totalServices,
                ActiveServices = activeServices
            });
        }

        public async Task<ActionResult<List<AdminRecentBookingDto>>> GetRecentBookings(int count = 10)
        {
            _logger.LogDebug("Getting recent bookings (count: {Count})", count);

            var bookings = await _context.Bookings
                .AsNoTracking()
                .Include(b => b.User)
                .Include(b => b.Service)
                .OrderByDescending(b => b.CreatedAt)
                .Take(count)
                .Select(b => new AdminRecentBookingDto
                {
                    Id = b.Id,
                    CustomerName = b.User != null ? $"{b.User.Name} {b.User.LastName}" : string.Empty,
                    ServiceName = b.Service != null ? b.Service.Name : b.ServiceNameSnapshot,
                    AppointmentDate = b.AppointmentDate,
                    Status = b.Status,
                    Price = b.PriceCharged
                })
                .ToListAsync();

            _logger.LogInformation("Recent bookings retrieved: {Count}", bookings.Count);
            return new OkObjectResult(bookings);
        }

        public async Task<ActionResult<List<AdminLowStockProductDto>>> GetLowStockProducts()
        {
            _logger.LogDebug("Getting low stock products for admin");

            var products = await _context.Products
                .AsNoTracking()
                .Include(p => p.Category)
                .Where(p => p.Stock <= p.MinStock)
                .OrderBy(p => p.Stock)
                .Select(p => new AdminLowStockProductDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Code = p.Code,
                    Stock = p.Stock,
                    MinStock = p.MinStock,
                    IsOutOfStock = p.Stock == 0,
                    IsLowStock = p.Stock > 0 && p.Stock <= p.MinStock,
                    CategoryName = p.Category != null ? p.Category.Name : null
                })
                .ToListAsync();

            _logger.LogInformation("Low stock products retrieved: {Count}", products.Count);
            return new OkObjectResult(products);
        }

        public async Task<ActionResult<List<ChartDataPoint>>> GetRevenueChartData(DateTime? startDate = null, DateTime? endDate = null)
        {
            _logger.LogDebug("Getting revenue chart data");

            var start = startDate ?? new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = endDate ?? start.AddMonths(1);

            var data = await _context.Sales
                .AsNoTracking()
                .Where(s => s.CreatedAt >= start && s.CreatedAt < end && s.Status == "Completed")
                .GroupBy(s => s.CreatedAt.Date)
                .Select(g => new ChartDataPoint
                {
                    Label = g.Key.ToString("yyyy-MM-dd"),
                    Value = g.Sum(s => s.TotalPayable),
                    Date = g.Key
                })
                .OrderBy(c => c.Date)
                .ToListAsync();

            _logger.LogInformation("Revenue chart data retrieved: {Count} points", data.Count);
            return new OkObjectResult(data);
        }

        public async Task<ActionResult<List<ChartDataPoint>>> GetBookingsChartData(DateTime? startDate = null, DateTime? endDate = null)
        {
            _logger.LogDebug("Getting bookings chart data");

            var start = startDate ?? new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1, 0, 0, 0, DateTimeKind.Utc);
            var end = endDate ?? start.AddMonths(1);

            var data = await _context.Bookings
                .AsNoTracking()
                .Where(b => b.CreatedAt >= start && b.CreatedAt < end)
                .GroupBy(b => b.CreatedAt.Date)
                .Select(g => new ChartDataPoint
                {
                    Label = g.Key.ToString("yyyy-MM-dd"),
                    Value = g.Count(),
                    Date = g.Key
                })
                .OrderBy(c => c.Date)
                .ToListAsync();

            _logger.LogInformation("Bookings chart data retrieved: {Count} points", data.Count);
            return new OkObjectResult(data);
        }
    }
}
