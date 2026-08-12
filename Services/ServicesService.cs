using InventoryAPI.Common;
using InventoryAPI.Data;
using InventoryAPI.DTOs;
using InventoryAPI.Models;
using Microsoft.AspNetCore.Http;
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
            var items = await query
                .Skip((page - 1) * limit)
                .Take(limit)
                .Select(s => new ServiceListItemDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    ImageUrl = s.ImageUrl,
                    Price = s.Price,
                    DurationMinutes = s.DurationMinutes,
                    MaxConcurrentClients = s.MaxConcurrentClients,
                    IsActive = s.IsActive,
                    Category = s.Category != null ? new ServiceCategoryDto
                    {
                        Id_category = s.Category.Id_category,
                        Name = s.Category.Name,
                        Description = s.Category.Description
                    } : null
                })
                .ToListAsync();

            _logger.LogInformation("Servicios obtenidos - Count: {Count}, Total: {Total}", items.Count, total);
            return new OkObjectResult(new { items, total });
        }

        public async Task<ActionResult<ApiResponseDto<ServiceResponseDto>>> GetService(int id)
        {
            _logger.LogDebug("Obteniendo servicio por ID: {ServiceId}", id);
            var service = await _context.Services
                .Where(s => s.Id == id)
                .AsNoTracking()
                .Select(s => new ServiceResponseDto
                {
                    Id = s.Id,
                    Name = s.Name,
                    Description = s.Description,
                    ImageUrl = s.ImageUrl,
                    ServiceCategoryId = s.ServiceCategoryId,
                    Category = s.Category != null ? new ServiceCategoryDto
                    {
                        Id_category = s.Category.Id_category,
                        Name = s.Category.Name,
                        Description = s.Category.Description
                    } : null,
                    Price = s.Price,
                    CostOfMaterials = s.CostOfMaterials,
                    DurationMinutes = s.DurationMinutes,
                    MaxConcurrentClients = s.MaxConcurrentClients,
                    IsActive = s.IsActive,
                    CreatedAt = s.CreatedAt,
                    LastUpdated = s.lastUpdated
                })
                .FirstOrDefaultAsync();

            if (service == null)
            {
                _logger.LogWarning("Servicio no encontrado - ID: {ServiceId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<ServiceResponseDto>(
                    Data: null, Success: false, Message: "Servicio no encontrado."
                ));
            }

            _logger.LogInformation("Servicio obtenido - ID: {ServiceId}, Name: {Name}", id, service.Name);
            return new OkObjectResult(new ApiResponseDto<ServiceResponseDto>(
                Data: service, Message: ""
            ));
        }

        public async Task<IActionResult> PutService(int id, UpdateServiceDto serviceDto)
        {
            _logger.LogInformation("Actualizando servicio - ID: {ServiceId}", id);

            var service = await _context.Services.FindAsync(id);
            if (service == null)
            {
                _logger.LogWarning("Servicio no encontrado - ID: {ServiceId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Servicio no encontrado."
                ));
            }

            if (!string.IsNullOrWhiteSpace(serviceDto.Name)) service.Name = serviceDto.Name;
            if (!string.IsNullOrWhiteSpace(serviceDto.Description)) service.Description = serviceDto.Description;
            if (!string.IsNullOrWhiteSpace(serviceDto.ImageUrl)) service.ImageUrl = serviceDto.ImageUrl;
            if (serviceDto.ServiceCategoryId.HasValue) service.ServiceCategoryId = serviceDto.ServiceCategoryId.Value;
            if (serviceDto.Price.HasValue) service.Price = serviceDto.Price.Value;
            if (serviceDto.CostOfMaterials.HasValue) service.CostOfMaterials = serviceDto.CostOfMaterials.Value;
            if (serviceDto.DurationMinutes.HasValue) service.DurationMinutes = serviceDto.DurationMinutes.Value;
            if (serviceDto.MaxConcurrentClients.HasValue) service.MaxConcurrentClients = serviceDto.MaxConcurrentClients.Value;
            if (serviceDto.IsActive.HasValue) service.IsActive = serviceDto.IsActive.Value;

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
                    return new NotFoundObjectResult(new ApiResponseDto<object>(
                        Data: null, Success: false, Message: "Servicio no encontrado."
                    ));
                }
                _logger.LogError("Error de concurrencia actualizando servicio - ID: {ServiceId}", id);
                throw;
            }

            var response = new ServiceResponseDto
            {
                Id = service.Id,
                Name = service.Name,
                Description = service.Description,
                ImageUrl = service.ImageUrl,
                ServiceCategoryId = service.ServiceCategoryId,
                Price = service.Price,
                CostOfMaterials = service.CostOfMaterials,
                DurationMinutes = service.DurationMinutes,
                MaxConcurrentClients = service.MaxConcurrentClients,
                IsActive = service.IsActive,
                CreatedAt = service.CreatedAt,
                LastUpdated = service.lastUpdated
            };

            return new OkObjectResult(new ApiResponseDto<ServiceResponseDto>(
                Data: response, Message: "Servicio actualizado exitosamente."
            ));
        }

        public async Task<ActionResult<ApiResponseDto<ServiceResponseDto>>> PostService(CreateServiceDto serviceDto)
        {
            _logger.LogInformation("Creando servicio - Name: {Name}, CategoryId: {CategoryId}", serviceDto.Name, serviceDto.ServiceCategoryId);

            var service = new Service
            {
                Name = serviceDto.Name,
                Description = serviceDto.Description,
                ImageUrl = serviceDto.ImageUrl,
                ServiceCategoryId = serviceDto.ServiceCategoryId,
                Price = serviceDto.Price,
                CostOfMaterials = serviceDto.CostOfMaterials,
                DurationMinutes = serviceDto.DurationMinutes,
                MaxConcurrentClients = serviceDto.MaxConcurrentClients,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                lastUpdated = DateTime.UtcNow
            };

            _context.Services.Add(service);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Servicio creado - ID: {ServiceId}, Name: {Name}", service.Id, service.Name);

            var response = new ServiceResponseDto
            {
                Id = service.Id,
                Name = service.Name,
                Description = service.Description,
                ImageUrl = service.ImageUrl,
                ServiceCategoryId = service.ServiceCategoryId,
                Price = service.Price,
                CostOfMaterials = service.CostOfMaterials,
                DurationMinutes = service.DurationMinutes,
                MaxConcurrentClients = service.MaxConcurrentClients,
                IsActive = service.IsActive,
                CreatedAt = service.CreatedAt,
                LastUpdated = service.lastUpdated
            };

            return new CreatedAtActionResult(
                "GetService", "Services",
                new { id = service.Id },
                new ApiResponseDto<ServiceResponseDto>(Data: response, Message: "Servicio creado exitosamente.")
            );
        }

        public async Task<IActionResult> ToggleService(int id)
        {
            _logger.LogInformation("Toggling servicio - ID: {ServiceId}", id);

            var service = await _context.Services.FindAsync(id);
            if (service == null)
            {
                _logger.LogWarning("Intento de toggle servicio inexistente - ID: {ServiceId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Servicio no encontrado."
                ));
            }

            var previousState = service.IsActive;
            service.IsActive = !service.IsActive;
            service.lastUpdated = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            _logger.LogInformation("Servicio toggled - ID: {ServiceId}, Previous: {Previous}, New: {New}", id, previousState, service.IsActive);
            return new OkObjectResult(new ApiResponseDto<object>(
                Data: new { isActive = service.IsActive }, Message: "Estado cambiado exitosamente."
            ));
        }

        public async Task<IActionResult> DeleteService(int id)
        {
            _logger.LogInformation("Eliminando servicio - ID: {ServiceId}", id);

            var service = await _context.Services.FindAsync(id);
            if (service == null)
            {
                _logger.LogWarning("Intento de eliminar servicio inexistente - ID: {ServiceId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Servicio no encontrado."
                ));
            }

            _context.Services.Remove(service);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Servicio eliminado - ID: {ServiceId}, Name: {Name}", id, service.Name);
            return new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: "Servicio eliminado exitosamente."
            ));
        }

        public async Task<ActionResult<BatchImportResult>> ImportServices(IFormFile file, int userId)
        {
            _logger.LogInformation("Importando servicios desde archivo - FileName: {FileName}, Size: {Size}", file.FileName, file.Length);

            if (file == null || file.Length == 0)
                return new BadRequestObjectResult(new { message = "El archivo está vacío." });

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (ext != ".csv" && ext != ".xlsx")
                return new BadRequestObjectResult(new { message = "Formato no soportado. Use .csv o .xlsx." });

            var parser = new FileParserService();
            List<Dictionary<string, string>> rows;

            try
            {
                rows = parser.Parse(file);
            }
            catch (Exception ex)
            {
                return new BadRequestObjectResult(new { message = $"Error al leer el archivo: {ex.Message}" });
            }

            if (rows.Count == 0)
                return new BadRequestObjectResult(new { message = "El archivo no contiene datos." });

            var errors = new List<ImportError>();
            var categories = await _context.ServicesCategories.ToListAsync();
            const int batchSize = 50;

            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                var rowNum = i + 2;

                try
                {
                    var name = row.GetValueOrDefault("Name", string.Empty);
                    if (string.IsNullOrWhiteSpace(name))
                    {
                        errors.Add(new ImportError { Row = rowNum, Message = "Name es obligatorio." });
                        continue;
                    }

                    var categoryName = row.GetValueOrDefault("CategoryName", string.Empty);
                    if (string.IsNullOrWhiteSpace(categoryName))
                    {
                        errors.Add(new ImportError { Row = rowNum, Message = "CategoryName es obligatorio." });
                        continue;
                    }
                    var category = categories.FirstOrDefault(c => c.Name.Equals(categoryName, StringComparison.OrdinalIgnoreCase));
                    if (category == null)
                    {
                        errors.Add(new ImportError { Row = rowNum, Message = $"Categoría '{categoryName}' no encontrada." });
                        continue;
                    }

                    if (!decimal.TryParse(row.GetValueOrDefault("Price"), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var price) || price <= 0)
                    {
                        errors.Add(new ImportError { Row = rowNum, Message = "Price debe ser un número mayor a 0." });
                        continue;
                    }

                    if (!int.TryParse(row.GetValueOrDefault("DurationMinutes"), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var duration) || duration < 5 || duration > 480)
                    {
                        errors.Add(new ImportError { Row = rowNum, Message = "DurationMinutes debe ser un número entre 5 y 480." });
                        continue;
                    }

                    decimal costOfMaterials = 0;
                    if (!string.IsNullOrWhiteSpace(row.GetValueOrDefault("CostOfMaterials")))
                    {
                        decimal.TryParse(row.GetValueOrDefault("CostOfMaterials"), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out costOfMaterials);
                    }

                    int maxClients = 1;
                    if (!string.IsNullOrWhiteSpace(row.GetValueOrDefault("MaxConcurrentClients")))
                    {
                        int.TryParse(row.GetValueOrDefault("MaxConcurrentClients"), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out maxClients);
                    }

                    var service = new Service
                    {
                        Name = name,
                        Description = row.GetValueOrDefault("Description"),
                        ImageUrl = null,
                        ServiceCategoryId = category.Id_category,
                        Price = price,
                        CostOfMaterials = costOfMaterials,
                        DurationMinutes = duration,
                        MaxConcurrentClients = maxClients,
                        IsActive = true,
                        CreatedAt = DateTime.UtcNow,
                        lastUpdated = DateTime.UtcNow
                    };

                    _context.Services.Add(service);
                }
                catch (Exception ex)
                {
                    errors.Add(new ImportError { Row = rowNum, Message = $"Error inesperado: {ex.Message}" });
                }

                if ((i + 1) % batchSize == 0 || i == rows.Count - 1)
                {
                    await _context.SaveChangesAsync();
                }
            }

            _logger.LogInformation("Importación de servicios completada - Total: {Total}, Created: {Created}, Failed: {Failed}", rows.Count, rows.Count - errors.Count, errors.Count);

            return new OkObjectResult(new BatchImportResult
            {
                Total = rows.Count,
                Created = rows.Count - errors.Count,
                Failed = errors.Count,
                Errors = errors,
                EntityType = "Service"
            });
        }

        public bool ServiceExists(int id)
        {
            return _context.Services.Any(e => e.Id == id);
        }
    }
}