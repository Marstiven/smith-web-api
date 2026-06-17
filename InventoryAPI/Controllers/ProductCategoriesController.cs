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
    public class ProductCategoriesController : ControllerBase
    {
        private readonly IProductCategoriesService _service;

        public ProductCategoriesController(IProductCategoriesService service)
        {
            _service = service;
        }

        // GET: api/ProductCategories
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProductCategory>>> GetProductsCategories()
        {
            var categories = await _service.GetProductsCategories();
            return Ok(categories);
        }

        // GET: api/ProductCategories/5
        [HttpGet("{id}")]
        public async Task<ActionResult<ProductCategory>> GetProductCategory(int id)
        {
            var productCategory = await _service.GetProductCategory(id);

            return productCategory;
        }

        // PUT: api/ProductCategories/5
        [HttpPut("{id}")]
        public async Task<IActionResult> PutProductCategory(int id, ProductCategory productCategory)
        {
            if (id != productCategory.Id_category)
            {
                return BadRequest();
            }

            var result = await _service.PutProductCategory(id, productCategory);
            if (result is NotFoundResult)
            {
                return NotFound();
            }
            return NoContent();
        }

        // POST: api/ProductCategories
        [HttpPost]
        public async Task<ActionResult<ProductCategory>> PostProductCategory(ProductCategory productCategory)
        {
            var result = await _service.PostProductCategory(productCategory);
            if (result.Result is CreatedAtActionResult createdResult)
            {
                return CreatedAtAction(nameof(GetProductCategory), createdResult.RouteValues, createdResult.Value);
            }
            return BadRequest();
        }

        // DELETE: api/ProductCategories/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProductCategory(int id)
        {
            var result = await _service.DeleteProductCategory(id);
            if (result is NotFoundResult)
            {
                return NotFound();
            }
            return NoContent();
        }
    }
}