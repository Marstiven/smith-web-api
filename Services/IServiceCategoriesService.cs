using InventoryAPI.DTOs;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface IServiceCategoriesService
    {
        Task<IEnumerable<ServiceCategoryResponseDto>> GetServicesCategories();
        Task<ServiceCategoryResponseDto> GetServiceCategory(int id);
        Task<IActionResult> PutServiceCategory(int id, UpdateServiceCategoryDto serviceCategoryDto);
        Task<ActionResult<ServiceCategoryResponseDto>> PostServiceCategory(CreateServiceCategoryDto serviceCategoryDto);
        Task<IActionResult> DeleteServiceCategory(int id);
        bool ServiceCategoryExists(int id);
    }
}