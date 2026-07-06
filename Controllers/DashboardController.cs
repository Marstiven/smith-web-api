using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using InventoryAPI.DTOs;
using InventoryAPI.Services;

namespace InventoryAPI.Controllers
{
    [Authorize]
    [EnableRateLimiting("api_policy")]
    [Route("api/dashboard")]
    [ApiController]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        // ───────────────────── TECHNICIAN ─────────────────────

        [HttpGet("technician/summary")]
        [Authorize(Roles = "Technician,Admin")]
        public async Task<ActionResult<TechnicianDashboardSummaryDto>> GetTechnicianDashboard()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });
            return await _dashboardService.GetTechnicianDashboard(userId.Value);
        }

        [HttpGet("technician/stats")]
        [Authorize(Roles = "Technician,Admin")]
        public async Task<ActionResult<TechnicianStatsDto>> GetTechnicianStats()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });
            return await _dashboardService.GetTechnicianStats(userId.Value);
        }

        [HttpGet("technician/today")]
        [Authorize(Roles = "Technician,Admin")]
        public async Task<ActionResult<List<TechnicianAppointmentDto>>> GetTodayAppointments()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });
            return await _dashboardService.GetTodayAppointments(userId.Value);
        }

        [HttpGet("technician/upcoming-week")]
        [Authorize(Roles = "Technician,Admin")]
        public async Task<ActionResult<List<TechnicianAppointmentDto>>> GetUpcomingWeekAppointments()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });
            return await _dashboardService.GetUpcomingWeekAppointments(userId.Value);
        }

        [HttpGet("technician/stock-alerts")]
        [Authorize(Roles = "Technician,Admin")]
        public async Task<ActionResult<List<ProductStockAlertDto>>> GetStockAlerts()
        {
            return await _dashboardService.GetStockAlerts();
        }

        // ───────────────────── CUSTOMER ─────────────────────

        [HttpGet("customer/summary")]
        public async Task<ActionResult<CustomerDashboardSummaryDto>> GetCustomerDashboard()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });
            return await _dashboardService.GetCustomerDashboard(userId.Value);
        }

        [HttpGet("customer/stats")]
        public async Task<ActionResult<CustomerStatsDto>> GetCustomerStats()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });
            return await _dashboardService.GetCustomerStats(userId.Value);
        }

        [HttpGet("customer/upcoming-bookings")]
        public async Task<ActionResult<List<CustomerBookingDto>>> GetUpcomingBookings()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });
            return await _dashboardService.GetUpcomingBookings(userId.Value);
        }

        [HttpGet("customer/recent-purchases")]
        public async Task<ActionResult<List<CustomerSaleDto>>> GetRecentPurchases()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });
            return await _dashboardService.GetRecentPurchases(userId.Value);
        }

        [HttpGet("customer/featured-services")]
        public async Task<ActionResult<List<FeaturedServiceDto>>> GetFeaturedServices()
        {
            return await _dashboardService.GetFeaturedServices();
        }

        [HttpGet("customer/next-appointment")]
        public async Task<ActionResult<CustomerBookingDto?>> GetNextAppointment()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized(new { message = "Sesión inválida." });
            return await _dashboardService.GetNextAppointment(userId.Value);
        }

        // ───────────────────── ADMIN ─────────────────────

        [HttpGet("admin/summary")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<AdminDashboardSummaryDto>> GetAdminDashboard()
        {
            return await _dashboardService.GetAdminDashboard();
        }

        [HttpGet("admin/stats")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<AdminDashboardStatsDto>> GetAdminStats()
        {
            return await _dashboardService.GetAdminStats();
        }

        [HttpGet("admin/recent-bookings")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<AdminRecentBookingDto>>> GetRecentBookings([FromQuery] int count = 10)
        {
            return await _dashboardService.GetRecentBookings(count);
        }

        [HttpGet("admin/low-stock")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<AdminLowStockProductDto>>> GetLowStockProducts()
        {
            return await _dashboardService.GetLowStockProducts();
        }

        [HttpGet("admin/revenue-chart")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<ChartDataPoint>>> GetRevenueChartData([FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
        {
            return await _dashboardService.GetRevenueChartData(startDate, endDate);
        }

        [HttpGet("admin/bookings-chart")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<ChartDataPoint>>> GetBookingsChartData([FromQuery] DateTime? startDate = null, [FromQuery] DateTime? endDate = null)
        {
            return await _dashboardService.GetBookingsChartData(startDate, endDate);
        }

        // ───────────────────── HELPERS ─────────────────────

        private int? GetUserId()
        {
            var claim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(claim)) return null;
            return int.Parse(claim);
        }
    }
}
