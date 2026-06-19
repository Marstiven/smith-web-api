using InventoryAPI.Data;
using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryAPI.Services
{
    public class ServiceCategoriesService : IServiceCategoriesService
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<ServiceCategoriesService> _logger;

        public ServiceCategoriesService(ApplicationDBContext context, ILogger<ServiceCategoriesService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IEnumerable<ServiceCategory>> GetServicesCategories()
        {
            _logger.LogDebug("Obteniendo todas las categorías de servicios");
            var categories = await _context.ServicesCategories.ToListAsync();
            _logger.LogInformation("Categorías de servicios obtenidas - Count: {Count}", categories.Count);
            return categories;
        }

        public async Task<ServiceCategory> GetServiceCategory(int id)
        {
            _logger.LogDebug("Obteniendo categoría de servicio por ID: {CategoryId}", id);
            var category = await _context.ServicesCategories.FindAsync(id);

            if (category == null)
                _logger.LogWarning("Categoría de servicio no encontrada - ID: {CategoryId}", id);
            else
                _logger.LogInformation("Categoría de servicio obtenida - ID: {CategoryId}, Name: {Name}", id, category.Name);

            return category;
        }

        public async Task<IActionResult> PutServiceCategory(int id, ServiceCategory serviceCategory)
        {
            _logger.LogInformation("Actualizando categoría de servicio - ID: {CategoryId}, Name: {Name}", id, serviceCategory.Name);

            _context.Entry(serviceCategory).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Categoría de servicio actualizada - ID: {CategoryId}", id);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ServiceCategoryExists(id))
                {
                    _logger.LogWarning("Conflicto de concurrencia - Categoría ya no existe - ID: {CategoryId}", id);
                    return new NotFoundResult();
                }
                _logger.LogError("Error de concurrencia actualizando categoría - ID: {CategoryId}", id);
                throw;
            }

            return new NoContentResult();
        }

        public async Task<ActionResult<ServiceCategory>> PostServiceCategory(ServiceCategory serviceCategory)
        {
            _logger.LogInformation("Creando categoría de servicio - Name: {Name}", serviceCategory.Name);

            _context.ServicesCategories.Add(serviceCategory);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Categoría de servicio creada - ID: {CategoryId}, Name: {Name}", serviceCategory.Id_category, serviceCategory.Name);
            return new CreatedAtActionResult("GetServiceCategory", "ServiceCategories", new { id = serviceCategory.Id_category }, serviceCategory);
        }

        public async Task<IActionResult> DeleteServiceCategory(int id)
        {
            _logger.LogInformation("Eliminando categoría de servicio - ID: {CategoryId}", id);

            var serviceCategory = await _context.ServicesCategories.FindAsync(id);
            if (serviceCategory == null)
            {
                _logger.LogWarning("Intento de eliminar categoría inexistente - ID: {CategoryId}", id);
                return new NotFoundResult();
            }

            _logger.LogInformation("Categoría de servicio eliminada - ID: {CategoryId}, Name: {Name}", id, serviceCategory.Name);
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