namespace InventoryAPI.DTOs
{
    //Technician Dashboard DTOs
    public class TechnicianStatsDto
    {
        public int TodayAppointmentsCount { get; set; }
        public int PendingAppointmentsCount { get; set; }
        public int ConfirmedAppointmentsCount { get; set; }
        public int CompletedThisMonthCount { get; set; }
        public int AssignedServicesCount { get; set; }
        public int LowStockProductsCount { get; set; }
        public int OutOfStockProductsCount { get; set; }
    }

    public class TechnicianAppointmentDto
    {
        public int Id { get; set; }
        public DateTime AppointmentDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string CustomerName { get; set; } = string.Empty;
        public string CustomerPhone { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public int ServiceDurationMinutes { get; set; }
        public decimal PriceCharged { get; set; }
        public string? Notes { get; set; }
    }

    public class ProductStockAlertDto
    {
        public int ProductId { get; set; }
        public string ProductCode { get; set; } = string.Empty;
        public string ProductName { get; set; } = string.Empty;
        public int CurrentStock { get; set; }
        public int MinStock { get; set; }
        public bool IsLowStock { get; set; }
        public bool IsOutOfStock { get; set; }
    }

    public class TechnicianDashboardSummaryDto
    {
        public TechnicianStatsDto Stats { get; set; } = new();
        public List<TechnicianAppointmentDto> TodayAppointments { get; set; } = new();
        public List<TechnicianAppointmentDto> UpcomingWeekAppointments { get; set; } = new();
        public List<ProductStockAlertDto> StockAlerts { get; set; } = new();
    }

    //Customer Dashboard DTOs
    public class CustomerStatsDto
    {
        public int UpcomingAppointmentsCount { get; set; }
        public int TotalVisitsCount { get; set; }
        public decimal TotalSpent { get; set; }
        public string? FavoriteService { get; set; }
    }

    public class CustomerBookingDto
    {
        public int Id { get; set; }
        public DateTime AppointmentDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public int ServiceDurationMinutes { get; set; }
        public decimal PriceCharged { get; set; }
        public string? EmployeeName { get; set; }
        public string? Notes { get; set; }
    }

    public class CustomerSaleDto
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public decimal TotalPayable { get; set; }
        public string PaymentMethod { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string SaleChannel { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int ItemsCount { get; set; }
    }

    public class FeaturedServiceDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public decimal Price { get; set; }
        public int DurationMinutes { get; set; }
        public string? CategoryName { get; set; }
    }

    public class CustomerDashboardSummaryDto
    {
        public CustomerStatsDto Stats { get; set; } = new();
        public List<CustomerBookingDto> UpcomingBookings { get; set; } = new();
        public List<CustomerSaleDto> RecentPurchases { get; set; } = new();
        public List<FeaturedServiceDto> FeaturedServices { get; set; } = new();
        public CustomerBookingDto? NextAppointment { get; set; }
    }

    //Admin Dashboard DTOs
    public class AdminDashboardStatsDto
    {
        public int TotalUsers { get; set; }
        public int ActiveTechnicians { get; set; }
        public int TotalProducts { get; set; }
        public int LowStockProducts { get; set; }
        public int OutOfStockProducts { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public decimal RevenueChangePercent { get; set; }
        public int PendingBookings { get; set; }
        public int CompletedBookings { get; set; }
        public int TotalServices { get; set; }
        public int ActiveServices { get; set; }
    }

    public class AdminRecentBookingDto
    {
        public int Id { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public DateTime AppointmentDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }

    public class AdminLowStockProductDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Code { get; set; } = string.Empty;
        public int Stock { get; set; }
        public int MinStock { get; set; }
        public bool IsOutOfStock { get; set; }
        public bool IsLowStock { get; set; }
        public string? CategoryName { get; set; }
    }

    public class AdminDashboardSummaryDto
    {
        public AdminDashboardStatsDto Stats { get; set; } = new();
        public List<AdminRecentBookingDto> RecentBookings { get; set; } = new();
        public List<AdminLowStockProductDto> LowStockProducts { get; set; } = new();
    }

    //Shared Types
    public class DashboardDateRange
    {
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
    }

    public class ChartDataPoint
    {
        public string Label { get; set; } = string.Empty;
        public decimal Value { get; set; }
        public DateTime? Date { get; set; }
    }
}
