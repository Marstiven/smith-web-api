using InventoryAPI.Common;
using InventoryAPI.Data;
using InventoryAPI.Models;
using InventoryAPI.DTOs;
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

        public async Task<IEnumerable<ServiceCategoryResponseDto>> GetServicesCategories()
        {
            _logger.LogDebug("Obteniendo todas las categorías de servicios");
            var categories = await _context.ServicesCategories
                .Select(c => new ServiceCategoryResponseDto
                {
                    Id_category = c.Id_category,
                    Name = c.Name,
                    Description = c.Description,
                    ServicesCount = _context.Services.Count(s => s.ServiceCategoryId == c.Id_category)
                })
                .ToListAsync();
            _logger.LogInformation("Categorías de servicios obtenidas - Count: {Count}", categories.Count);
            return categories;
        }

        public async Task<ActionResult<ApiResponseDto<ServiceCategoryResponseDto>>> GetServiceCategory(int id)
        {
            _logger.LogDebug("Obteniendo categoría de servicio por ID: {CategoryId}", id);
            var category = await _context.ServicesCategories
                .Where(c => c.Id_category == id)
                .Select(c => new ServiceCategoryResponseDto
                {
                    Id_category = c.Id_category,
                    Name = c.Name,
                    Description = c.Description,
                    ServicesCount = _context.Services.Count(s => s.ServiceCategoryId == c.Id_category)
                })
                .FirstOrDefaultAsync();

            if (category == null)
            {
                _logger.LogWarning("Categoría de servicio no encontrada - ID: {CategoryId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<ServiceCategoryResponseDto>(
                    Data: null, Success: false, Message: "Categoría no encontrada."
                ));
            }

            _logger.LogInformation("Categoría de servicio obtenida - ID: {CategoryId}, Name: {Name}", id, category.Name);
            return new OkObjectResult(new ApiResponseDto<ServiceCategoryResponseDto>(
                Data: category, Message: ""
            ));
        }

        public async Task<IActionResult> PutServiceCategory(int id, UpdateServiceCategoryDto serviceCategoryDto)
        {
            _logger.LogInformation("Actualizando categoría de servicio - ID: {CategoryId}, Name: {Name}", id, serviceCategoryDto.Name);

            var category = await _context.ServicesCategories.FindAsync(id);
            if (category == null)
            {
                _logger.LogWarning("Categoría de servicio no encontrada - ID: {CategoryId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Categoría no encontrada."
                ));
            }

            if (!string.IsNullOrWhiteSpace(serviceCategoryDto.Name)) category.Name = serviceCategoryDto.Name;
            if (!string.IsNullOrWhiteSpace(serviceCategoryDto.Description)) category.Description = serviceCategoryDto.Description;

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
                    return new NotFoundObjectResult(new ApiResponseDto<object>(
                        Data: null, Success: false, Message: "Categoría no encontrada."
                    ));
                }
                _logger.LogError("Error de concurrencia actualizando categoría - ID: {CategoryId}", id);
                throw;
            }

            var response = new ServiceCategoryResponseDto
            {
                Id_category = category.Id_category,
                Name = category.Name,
                Description = category.Description,
                ServicesCount = _context.Services.Count(s => s.ServiceCategoryId == category.Id_category)
            };

            return new OkObjectResult(new ApiResponseDto<ServiceCategoryResponseDto>(
                Data: response, Message: "Categoría actualizada exitosamente."
            ));
        }

        public async Task<ActionResult<ApiResponseDto<ServiceCategoryResponseDto>>> PostServiceCategory(CreateServiceCategoryDto serviceCategoryDto)
        {
            _logger.LogInformation("Creando categoría de servicio - Name: {Name}", serviceCategoryDto.Name);

            var category = new ServiceCategory
            {
                Name = serviceCategoryDto.Name,
                Description = serviceCategoryDto.Description
            };

            _context.ServicesCategories.Add(category);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Categoría de servicio creada - ID: {CategoryId}, Name: {Name}", category.Id_category, category.Name);

            var response = new ServiceCategoryResponseDto
            {
                Id_category = category.Id_category,
                Name = category.Name,
                Description = category.Description,
                ServicesCount = 0
            };

            return new CreatedAtActionResult(
                "GetServiceCategory", "ServiceCategories",
                new { id = category.Id_category },
                new ApiResponseDto<ServiceCategoryResponseDto>(Data: response, Message: "Categoría creada exitosamente.")
            );
        }

        public async Task<IActionResult> DeleteServiceCategory(int id)
        {
            _logger.LogInformation("Eliminando categoría de servicio - ID: {CategoryId}", id);

            var serviceCategory = await _context.ServicesCategories.FindAsync(id);
            if (serviceCategory == null)
            {
                _logger.LogWarning("Intento de eliminar categoría inexistente - ID: {CategoryId}", id);
                return new NotFoundObjectResult(new ApiResponseDto<object>(
                    Data: null, Success: false, Message: "Categoría no encontrada."
                ));
            }

            _context.ServicesCategories.Remove(serviceCategory);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Categoría de servicio eliminada - ID: {CategoryId}, Name: {Name}", id, serviceCategory.Name);
            return new OkObjectResult(new ApiResponseDto<object>(
                Data: null, Message: "Categoría eliminada exitosamente."
            ));
        }

        public bool ServiceCategoryExists(int id)
        {
            return _context.ServicesCategories.Any(e => e.Id_category == id);
        }
    }
}