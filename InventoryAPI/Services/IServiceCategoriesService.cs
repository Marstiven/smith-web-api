using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;

namespace InventoryAPI.Services
{
    public interface IServiceCategoriesService
    {
        Task<IEnumerable<ServiceCategory>> GetServicesCategories();
        Task<ServiceCategory> GetServiceCategory(int id);
        Task<IActionResult> PutServiceCategory(int id, ServiceCategory serviceCategory);
        Task<ActionResult<ServiceCategory>> PostServiceCategory(ServiceCategory serviceCategory);
        Task<IActionResult> DeleteServiceCategory(int id);
        bool ServiceCategoryExists(int id);
    }
}