using InventoryAPI.Common;
using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface IServiceCategoriesService
    {
        Task<IEnumerable<ServiceCategoryResponseDto>> GetServicesCategories();
        Task<ActionResult<ApiResponseDto<ServiceCategoryResponseDto>>> GetServiceCategory(int id);
        Task<IActionResult> PutServiceCategory(int id, UpdateServiceCategoryDto serviceCategoryDto);
        Task<ActionResult<ApiResponseDto<ServiceCategoryResponseDto>>> PostServiceCategory(CreateServiceCategoryDto serviceCategoryDto);
        Task<IActionResult> DeleteServiceCategory(int id);
        bool ServiceCategoryExists(int id);
    }
}