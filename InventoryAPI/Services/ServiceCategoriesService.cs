using InventoryAPI.Data;
using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Services
{
    public class ServiceCategoriesService : IServiceCategoriesService
    {
        private readonly ApplicationDBContext _context;

        public ServiceCategoriesService(ApplicationDBContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<ServiceCategory>> GetServicesCategories()
        {
            return await _context.ServicesCategories.ToListAsync();
        }

        public async Task<ServiceCategory> GetServiceCategory(int id)
        {
            return await _context.ServicesCategories.FindAsync(id);
        }

        public async Task<IActionResult> PutServiceCategory(int id, ServiceCategory serviceCategory)
        {
            _context.Entry(serviceCategory).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ServiceCategoryExists(id))
                {
                    return new NotFoundResult();
                }
                else
                {
                    throw;
                }
            }

            return new NoContentResult();
        }

        public async Task<ActionResult<ServiceCategory>> PostServiceCategory(ServiceCategory serviceCategory)
        {
            _context.ServicesCategories.Add(serviceCategory);
            await _context.SaveChangesAsync();

            return new CreatedAtActionResult("GetServiceCategory", "ServiceCategories", new { id = serviceCategory.Id_category }, serviceCategory);
        }

        public async Task<IActionResult> DeleteServiceCategory(int id)
        {
            var serviceCategory = await _context.ServicesCategories.FindAsync(id);
            if (serviceCategory == null)
            {
                return new NotFoundResult();
            }

            _context.ServicesCategories.Remove(serviceCategory);
            await _context.SaveChangesAsync();

            return new NoContentResult();
        }

        public bool ServiceCategoryExists(int id)
        {
            return _context.ServicesCategories.Any(e => e.Id_category == id);
        }
    }
}