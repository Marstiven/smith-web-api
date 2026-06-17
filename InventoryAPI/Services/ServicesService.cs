using InventoryAPI.Data;
using InventoryAPI.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InventoryAPI.Services
{
    public class ServicesService : IServicesService
    {
        private readonly ApplicationDBContext _context;

        public ServicesService(ApplicationDBContext context)
        {
            _context = context;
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

            return new OkObjectResult(new { items, total });
        }

        public async Task<Service> GetService(int id)
        {
            return await _context.Services.FindAsync(id);
        }

        public async Task<IActionResult> PutService(int id, Service service)
        {
            service.lastUpdated = DateTime.UtcNow;
            _context.Entry(service).State = EntityState.Modified;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                if (!ServiceExists(id))
                    return new NotFoundResult();
                throw;
            }
            return new NoContentResult();
        }

        public async Task<ActionResult<Service>> PostService(Service service)
        {
            service.CreatedAt = DateTime.UtcNow;
            service.lastUpdated = DateTime.UtcNow;
            _context.Services.Add(service);
            await _context.SaveChangesAsync();
            return new CreatedAtActionResult("GetService", "Services", new { id = service.Id }, service);
        }

        public async Task<IActionResult> ToggleService(int id)
        {
            var service = await _context.Services.FindAsync(id);
            if (service == null)
                return new NotFoundResult();
            service.IsActive = !service.IsActive;
            service.lastUpdated = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            return new OkObjectResult(service);
        }

        public async Task<IActionResult> DeleteService(int id)
        {
            var service = await _context.Services.FindAsync(id);
            if (service == null)
                return new NotFoundResult();
            _context.Services.Remove(service);
            await _context.SaveChangesAsync();
            return new NoContentResult();
        }

        public bool ServiceExists(int id)
        {
            return _context.Services.Any(e => e.Id == id);
        }
    }
}