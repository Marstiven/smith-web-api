using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using InventoryAPI.Data;
using InventoryAPI.Models;
using InventoryAPI.Services;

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

        // GET: api/ServiceCategories
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ServiceCategory>>> GetServicesCategories()
        {
            var categories = await _service.GetServicesCategories();
            return Ok(categories);
        }

        // GET: api/ServiceCategories/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ServiceCategory>> GetServiceCategory(int id)
        {
            var serviceCategory = await _service.GetServiceCategory(id);

            return serviceCategory;
        }

        // PUT: api/ServiceCategories/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutServiceCategory(int id, ServiceCategory serviceCategory)
        {
            if (id != serviceCategory.Id_category)
            {
                return BadRequest();
            }

            var result = await _service.PutServiceCategory(id, serviceCategory);
            if (result is NotFoundResult)
            {
                return NotFound();
            }
            return NoContent();
        }

        // POST: api/ServiceCategories
        [HttpPost]
        public async Task<ActionResult<ServiceCategory>> PostServiceCategory(ServiceCategory serviceCategory)
        {
            var result = await _service.PostServiceCategory(serviceCategory);
            if (result.Result is CreatedAtActionResult createdResult)
            {
                return CreatedAtAction(nameof(GetServiceCategory), createdResult.RouteValues, createdResult.Value);
            }
            return BadRequest();
        }

        // DELETE: api/ServiceCategories/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteServiceCategory(int id)
        {
            var result = await _service.DeleteServiceCategory(id);
            if (result is NotFoundResult)
            {
                return NotFound();
            }
            return NoContent();
        }
    }
}
