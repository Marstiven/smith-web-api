using System.ComponentModel.DataAnnotations;

namespace InventoryAPI.DTOs
{
    public class CreateBookingDto
    {
        [Required(ErrorMessage = "El servicio es obligatorio.")]
        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un servicio válido.")]
        public int ServiceId { get; set; }

        [Required(ErrorMessage = "La fecha de la cita es obligatoria.")]
        public DateTime AppointmentDate { get; set; }

        [StringLength(500, ErrorMessage = "Las notas no pueden exceder 500 caracteres.")]
        public string? Notes { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un técnico válido.")]
        public int? EmployeeId { get; set; }
    }

    public class CancelBookingDto
    {
        [Required(ErrorMessage = "El motivo de cancelación es obligatorio.")]
        [StringLength(500, ErrorMessage = "El motivo no puede exceder 500 caracteres.")]
        public string Reason { get; set; } = string.Empty;
    }

    public class UpdateBookingDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un servicio válido.")]
        public int? ServiceId { get; set; }

        public DateTime? AppointmentDate { get; set; }

        [StringLength(20, ErrorMessage = "El estado no puede exceder 20 caracteres.")]
        public string? Status { get; set; }

        [StringLength(500, ErrorMessage = "Las notas no pueden exceder 500 caracteres.")]
        public string? Notes { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar un empleado válido.")]
        public int? EmployeeId { get; set; }

        [StringLength(500, ErrorMessage = "El motivo de cancelación no puede exceder 500 caracteres.")]
        public string? CancellationReason { get; set; }
    }

    public class BookingResponseDto
    {
        public int Id { get; set; }
        public int UserId { get; set; }
        public UserSummaryDto? User { get; set; }
        public int? EmployeeId { get; set; }
        public UserSummaryDto? Employee { get; set; }
        public int ServiceId { get; set; }
        public ServiceSummaryDto? Service { get; set; }
        public DateTime AppointmentDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ServiceNameSnapshot { get; set; } = string.Empty;
        public decimal PriceCharged { get; set; }
        public int DurationMinutesSnapshot { get; set; }
        public string? Notes { get; set; }
        public string? CancellationReason { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? LastUpdated { get; set; }
    }

    public class BookingListItemDto
    {
        public int Id { get; set; }
        public DateTime AppointmentDate { get; set; }
        public string Status { get; set; } = string.Empty;
        public string ServiceName { get; set; } = string.Empty;
        public decimal PriceCharged { get; set; }
        public int DurationMinutes { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public int? EmployeeId { get; set; }
        public string? EmployeeName { get; set; }
        public string? CancellationReason { get; set; }
    }

    public class UserSummaryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    public class ServiceSummaryDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public int DurationMinutes { get; set; }
    }
}