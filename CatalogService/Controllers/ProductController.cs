using CatalogService.DTOs;
using CatalogService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CatalogService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ProductController : ControllerBase
    {
        private readonly ProductService _productService;

        public ProductController(ProductService productService)
        {
            _productService = productService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll([FromQuery] ProductFilterDto filter)
        {
            var result = await _productService.GetAllAsync(filter);

            return Ok(new
            {
                Items = result.Products,
                TotalCount = result.TotalCount,
                filter.PageNumber,
                filter.PageSize,
                TotalPages = result.TotalPages
            });
        }

        [HttpGet("categories")]
        [AllowAnonymous]
        public async Task<IActionResult> GetCategories()
        {
            var categories = await _productService.GetCategoriesAsync();

            return Ok(categories);
        }

        [HttpGet("{id:int}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _productService.GetByIdAsync(id);

            if (product == null)
                return NotFound(new { message = "Product not found." });

            return Ok(product);
        }

        [HttpGet("{id:int}/related")]
        [AllowAnonymous]
        public async Task<IActionResult> GetRelated(int id, [FromQuery] int count = 10)
        {
            var result = await _productService.GetRelatedAsync(id, count);

            if (result.NotFound)
                return NotFound(new { message = "Product not found." });

            return Ok(result.Products);
        }

        [HttpPost("add")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Add(ProductDto dto)
        {
            var productId = await _productService.AddProductAsync(dto);

            return Ok(new
            {
                message = "Product added successfully.",
                Id = productId
            });
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _productService.DeleteProductAsync(id);

            if (!result)
                return NotFound(new { message = "Product not found." });

            return Ok(new { message = "Product deleted." });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, ProductDto dto)
        {
            var result = await _productService.UpdateProductAsync(id, dto);

            if (!result)
                return NotFound(new { message = "Product not found." });

            return Ok(new { message = "Product updated successfully." });
        }

        [HttpPost("upload-csv")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> UploadCsv(IFormFile file)
        {
            if (file == null || file.Length == 0)
                return BadRequest(new { message = "No file uploaded." });

            if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
                return BadRequest(new { message = "Please upload a .csv file." });

            var result = await _productService.UploadCsvAsync(file);

            return Ok(new
            {
                message = $"{result.AddedCount} product(s) added.",
                addedCount = result.AddedCount,
                errorCount = result.Errors.Count,
                errors = result.Errors
            });
        }
    }
}
