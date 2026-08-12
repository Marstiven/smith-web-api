using InventoryAPI.Common;
using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface IServicesService
    {
        Task<ActionResult<object>> GetServices(
             int page,
             int limit,
             string search,
             string category,
             decimal? minPrice,
             decimal? maxPrice,
             string sortBy,
             string sortOrder);
        Task<ActionResult<ApiResponseDto<ServiceResponseDto>>> GetService(int id);
        Task<IActionResult> PutService(int id, UpdateServiceDto serviceDto);
        Task<ActionResult<ApiResponseDto<ServiceResponseDto>>> PostService(CreateServiceDto serviceDto);
        Task<ActionResult<BatchImportResult>> ImportServices(IFormFile file, int userId);
        Task<IActionResult> ToggleService(int id);
        Task<IActionResult> DeleteService(int id);
        bool ServiceExists(int id);
    }
}