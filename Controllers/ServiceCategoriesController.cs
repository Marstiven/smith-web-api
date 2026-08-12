using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using InventoryAPI.Common;
using InventoryAPI.Services;
using InventoryAPI.DTOs;

namespace InventoryAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ServiceCategoriesController : ControllerBase
    {
        private readonly IServiceCategoriesService _service;

        public ServiceCategoriesController(IServiceCategoriesService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ServiceCategoryResponseDto>>> GetServicesCategories()
        {
            var categories = await _service.GetServicesCategories();
            return Ok(categories);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ApiResponseDto<ServiceCategoryResponseDto>>> GetServiceCategory(int id)
        {
            return await _service.GetServiceCategory(id);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutServiceCategory(int id, UpdateServiceCategoryDto serviceCategoryDto)
        {
            return await _service.PutServiceCategory(id, serviceCategoryDto);
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponseDto<ServiceCategoryResponseDto>>> PostServiceCategory(CreateServiceCategoryDto serviceCategoryDto)
        {
            var result = await _service.PostServiceCategory(serviceCategoryDto);
            if (result.Result is CreatedAtActionResult createdResult)
            {
                return CreatedAtAction(nameof(GetServiceCategory), createdResult.RouteValues, createdResult.Value);
            }
            return result;
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteServiceCategory(int id)
        {
            return await _service.DeleteServiceCategory(id);
        }
    }
}