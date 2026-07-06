using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.RateLimiting;
using InventoryAPI.Services;
using InventoryAPI.DTOs;

namespace InventoryAPI.Controllers
{
    [EnableRateLimiting("api_policy")]
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ServicesController : ControllerBase
    {
        private readonly IServicesService _service;
        public ServicesController(IServicesService service)
        {
            _service = service;
        }
        [HttpGet]
        public async Task<ActionResult<object>> GetServices(
             [FromQuery] int page = 1,
             [FromQuery] int limit = 10,
             [FromQuery] string search = "",
             [FromQuery] string category = "",
             [FromQuery] decimal? minPrice = null,
             [FromQuery] decimal? maxPrice = null,
             [FromQuery] string sortBy = "name",
             [FromQuery] string sortOrder = "asc")
        {
            var result = await _service.GetServices(page, limit, search, category, minPrice, maxPrice, sortBy, sortOrder);
            return result;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ServiceResponseDto>> GetService(int id)
        {
            var service = await _service.GetService(id);
            if (service == null)
                return NotFound();
            return service;
        }
        [HttpPut("{id}")]
        public async Task<IActionResult> PutService(int id, UpdateServiceDto serviceDto)
        {
            var result = await _service.PutService(id, serviceDto);
            if (result is NotFoundResult)
            {
                return NotFound();
            }
            return NoContent();
        }
        [HttpPost]
        public async Task<ActionResult<ServiceResponseDto>> PostService(CreateServiceDto serviceDto)
        {
            var result = await _service.PostService(serviceDto);
            if (result.Result is CreatedAtActionResult createdResult)
            {
                return CreatedAtAction(nameof(GetService), createdResult.RouteValues, createdResult.Value);
            }
            return BadRequest();
        }
        [HttpPatch("{id}/toggle")]
        public async Task<IActionResult> ToggleService(int id)
        {
            var result = await _service.ToggleService(id);
            if (result is NotFoundResult)
            {
                return NotFound();
            }
            return Ok(result);
        }
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteService(int id)
        {
            var result = await _service.DeleteService(id);
            if (result is NotFoundResult)
            {
                return NotFound();
            }
            return NoContent();
        }

        [HttpPost("import")]
        [RequestSizeLimit(20 * 1024 * 1024)]
        public async Task<ActionResult<BatchImportResult>> ImportServices(IFormFile file)
        {
            var userIdClaim = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (string.IsNullOrEmpty(userIdClaim))
                return Unauthorized(new { message = "Sesión inválida." });

            int userId = int.Parse(userIdClaim);
            var result = await _service.ImportServices(file, userId);
            return result;
        }
    }
}