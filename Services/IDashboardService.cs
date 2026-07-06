using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface IDashboardService
    {
        Task<ActionResult<TechnicianDashboardSummaryDto>> GetTechnicianDashboard(int userId);
        Task<ActionResult<TechnicianStatsDto>> GetTechnicianStats(int userId);
        Task<ActionResult<List<TechnicianAppointmentDto>>> GetTodayAppointments(int userId);
        Task<ActionResult<List<TechnicianAppointmentDto>>> GetUpcomingWeekAppointments(int userId);
        Task<ActionResult<List<ProductStockAlertDto>>> GetStockAlerts();

        Task<ActionResult<CustomerDashboardSummaryDto>> GetCustomerDashboard(int userId);
        Task<ActionResult<CustomerStatsDto>> GetCustomerStats(int userId);
        Task<ActionResult<List<CustomerBookingDto>>> GetUpcomingBookings(int userId);
        Task<ActionResult<List<CustomerSaleDto>>> GetRecentPurchases(int userId);
        Task<ActionResult<List<FeaturedServiceDto>>> GetFeaturedServices();
        Task<ActionResult<CustomerBookingDto?>> GetNextAppointment(int userId);

        Task<ActionResult<AdminDashboardSummaryDto>> GetAdminDashboard();
        Task<ActionResult<AdminDashboardStatsDto>> GetAdminStats();
        Task<ActionResult<List<AdminRecentBookingDto>>> GetRecentBookings(int count = 10);
        Task<ActionResult<List<AdminLowStockProductDto>>> GetLowStockProducts();
        Task<ActionResult<List<ChartDataPoint>>> GetRevenueChartData(DateTime? startDate = null, DateTime? endDate = null);
        Task<ActionResult<List<ChartDataPoint>>> GetBookingsChartData(DateTime? startDate = null, DateTime? endDate = null);
    }
}