using InventoryAPI.Data;
using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace InventoryAPI.Services
{
    public class ServicesService : IServicesService
    {
        private readonly ApplicationDBContext _context;
        private readonly ILogger<ServicesService> _logger;

        public ServicesService(ApplicationDBContext context, ILogger<ServicesService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<ActionResult<object>> GetServices(
            int page,
            int limit,
            string search,
            string category,
            decimal? minPrice,
            decimal? maxPrice,
            string sortBy,
            string sortOrder)
        {
            _logger.LogDebug("Obteniendo servicios - Page: {Page}, Limit: {Limit}, Search: {Search}, Category: {Category}", page, limit, search, category);

            var query = _context.Services.Include(s => s.Category).AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(s =>
                    s.Name.Contains(search) ||
                    (s.Description != null && s.Description.Contains(search)));

            if (minPrice.HasValue)
                query = query.Where(s => s.Price >= minPrice.Value);

            if (maxPrice.HasValue)
                query = query.Where(s => s.Price <= maxPrice.Value);

            if (!string.IsNullOrWhiteSpace(category))
            {
                query = query.Where(s => s.Category != null && s.Category.Name == category);
            }

            bool isDesc = !string.IsNullOrWhiteSpace(sortOrder) && sortOrder.ToLower() == "desc";

            string sortField = string.IsNullOrWhiteSpace(sortBy) ? "name" : sortBy.ToLower();

            query = sortField switch
            {
                "price" => isDesc ? query.OrderByDescending(s => s.Price) : query.OrderBy(s => s.Price),
                "category" => isDesc ? query.OrderByDescending(s => s.Category!.Name) : query.OrderBy(s => s.Category!.Name),
                _ => isDesc ? query.OrderByDescending(s => s.Name) : query.OrderBy(s => s.Name)
            };

            var total = await query.CountAsync();
            var items = await query.Skip((page - 1) * limit).Take(limit).ToListAsync();

            _logger.LogInformation("Servicios obtenidos - Count: {Count}, Total: {Total}", items.Count, total);
            return new OkObjectResult(new { items, total });
        }

        public async Task<Service> GetService(int id)
        {
            _logger.LogDebug("Obteniendo servicio por ID: {ServiceId}", id);
            var service = await _context.Services.FindAsync(id);

            if (service == null)
                _logger.LogWarning("Servicio no encontrado - ID: {ServiceId}", id);
            else
                _logger.LogInformation("Servicio obtenido - ID: {ServiceId}, Name: {Name}", id, service.Name);

            return service;
        }

        public async Task<IActionResult> PutService(int id, Service service)
        {
            _logger.LogInformation("Actualizando servicio - ID: {ServiceId}, Name: {Name}", id, service.Name);

            service.lastUpdated = DateTime.UtcNow;
            _context.Entry(service).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Servicio actualizado - ID: {ServiceId}", id);
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ServiceExists(id))
                {
                    _logger.LogWarning("Conflicto de concurrencia - Servicio ya no existe - ID: {ServiceId}", id);
                    return new NotFoundResult();
                }
                _logger.LogError("Error de concurrencia actualizando servicio - ID: {ServiceId}", id);
                throw;
            }
            return new NoContentResult();
        }

        public async Task<ActionResult<Service>> PostService(Service service)
        {
            _logger.LogInformation("Creando servicio - Name: {Name}, CategoryId: {CategoryId}", service.Name, service.ServiceCategoryId);

            service.CreatedAt = DateTime.UtcNow;
            service.lastUpdated = DateTime.UtcNow;
            _context.Services.Add(service);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Servicio creado - ID: {ServiceId}, Name: {Name}", service.Id, service.Name);
            return new CreatedAtActionResult("GetService", "Services", new { id = service.Id }, service);
        }

        public async Task<IActionResult> ToggleService(int id)
        {
            _logger.LogInformation("Toggling servicio - ID: {ServiceId}", id);

            var service = await _context.Services.FindAsync(id);
            if (service == null)
            {
                _logger.LogWarning("Intento de toggle servicio inexistente - ID: {ServiceId}", id);
                return new NotFoundResult();
            }

            var previousState = service.IsActive;
            service.IsActive = !service.IsActive;
            service.lastUpdated = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Servicio toggled - ID: {ServiceId}, Previous: {Previous}, New: {New}", id, previousState, service.IsActive);
            return new OkObjectResult(service);
        }

        public async Task<IActionResult> DeleteService(int id)
        {
            _logger.LogInformation("Eliminando servicio - ID: {ServiceId}", id);

            var service = await _context.Services.FindAsync(id);
            if (service == null)
            {
                _logger.LogWarning("Intento de eliminar servicio inexistente - ID: {ServiceId}", id);
                return new NotFoundResult();
            }

            _context.Services.Remove(service);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Servicio eliminado - ID: {ServiceId}, Name: {Name}", id, service.Name);
            return new NoContentResult();
        }

        public bool ServiceExists(int id)
        {
            return _context.Services.Any(e => e.Id == id);
        }
    }
}