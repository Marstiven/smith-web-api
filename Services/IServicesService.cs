using InventoryAPI.Models;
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
        Task<Service> GetService(int id);
        Task<IActionResult> PutService(int id, Service service);
        Task<ActionResult<Service>> PostService(Service service);
        Task<IActionResult> ToggleService(int id);
        Task<IActionResult> DeleteService(int id);
        bool ServiceExists(int id);
    }
}