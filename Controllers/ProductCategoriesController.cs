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
    public class ProductCategoriesController : ControllerBase
    {
        private readonly IProductCategoriesService _service;

        public ProductCategoriesController(IProductCategoriesService service)
        {
            _service = service;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProductCategoryListItemDto>>> GetProductsCategories()
        {
            var categories = await _service.GetProductsCategories();
            return Ok(categories);
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<ApiResponseDto<ProductCategoryResponseDto>>> GetProductCategory(int id)
        {
            return await _service.GetProductCategory(id);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> PutProductCategory(int id, UpdateProductCategoryDto productCategoryDto)
        {
            return await _service.PutProductCategory(id, productCategoryDto);
        }

        [HttpPost]
        public async Task<ActionResult<ApiResponseDto<ProductCategoryResponseDto>>> PostProductCategory(CreateProductCategoryDto productCategoryDto)
        {
            var result = await _service.PostProductCategory(productCategoryDto);
            if (result.Result is CreatedAtActionResult createdResult)
            {
                return CreatedAtAction(nameof(GetProductCategory), createdResult.RouteValues, createdResult.Value);
            }
            return result;
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProductCategory(int id)
        {
            return await _service.DeleteProductCategory(id);
        }
    }
}