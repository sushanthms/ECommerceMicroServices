using System.Globalization;
using CatalogService.Data;
using CatalogService.DTOs;
using CatalogService.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using System.Text.Json;
using MassTransit;
using Contracts;

namespace CatalogService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class ProductController : ControllerBase
    {
        private readonly CatalogDbContext _db;
        private readonly ILogger<ProductController> _logger;
        private readonly IDistributedCache _cache;
        private readonly IPublishEndpoint _publish;

        public ProductController(CatalogDbContext db, ILogger<ProductController> logger, IDistributedCache cache, IPublishEndpoint publish)
        {
            _db = db;
            _logger = logger;
            _cache = cache;
            _publish = publish;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> GetAll([FromQuery] ProductFilterDto filter)
        {
            var query = _db.Products.AsQueryable();

            if (!string.IsNullOrWhiteSpace(filter.Search))
                query = query.Where(p => p.Name.Contains(filter.Search));

            if (filter.MinPrice.HasValue)
                query = query.Where(p => p.Price >= filter.MinPrice.Value);

            if (filter.MaxPrice.HasValue)
                query = query.Where(p => p.Price <= filter.MaxPrice.Value);

            if (!string.IsNullOrWhiteSpace(filter.Category))
                query = query.Where(p => p.Category == filter.Category);

            if (filter.InStockOnly == true)
                query = query.Where(p => p.Quantity > 0);

            var totalCount = await query.CountAsync();

            if (filter.SortBy == "low")
                query = query.OrderBy(p => p.Price).ThenBy(p => p.Id);

            else if (filter.SortBy == "high")
                query = query.OrderByDescending(p => p.Price).ThenBy(p => p.Id);

            else if (filter.SortBy == "name")
                query = query.OrderBy(p => p.Name).ThenBy(p => p.Id);

            else
                query = query.OrderByDescending(p => p.CreatedAt).ThenBy(p => p.Id);

            var products = await query
                .Skip((filter.PageNumber - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .Select(p => new ProductResponseDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    ImageUrl = p.ImageUrl,
                    Category = p.Category,
                    Price = p.Price,
                    Quantity = p.Quantity,
                    AverageRating = p.AverageRating,
                    ReviewCount = p.ReviewCount
                })
                .ToListAsync();

            return Ok(new
            {
                Items = products,
                TotalCount = totalCount,
                filter.PageNumber,
                filter.PageSize,
                TotalPages = (int)Math.Ceiling(totalCount / (double)filter.PageSize)
            });
        }

        [HttpGet("categories")]
        [AllowAnonymous]
        public async Task<IActionResult> GetCategories()
        {
            var cached = await _cache.GetStringAsync("categories");
            if (cached != null)
            {
                return Ok(JsonSerializer.Deserialize<List<string>>(cached));
            }

            var categories = await _db.Products
                .Where(p => p.Category != null && p.Category != "")
                .Select(p => p.Category)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            await _cache.SetStringAsync(
                "categories",
                JsonSerializer.Serialize(categories),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10) }
            );

            return Ok(categories);
        }

        [HttpGet("{id:int}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetById(int id)
        {
            var product = await _db.Products
                .Where(p => p.Id == id)
                .Select(p => new ProductResponseDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    ImageUrl = p.ImageUrl,
                    Category = p.Category,
                    Price = p.Price,
                    Quantity = p.Quantity,
                    AverageRating = p.AverageRating,
                    ReviewCount = p.ReviewCount
                })
                .FirstOrDefaultAsync();

            if (product == null)
                return NotFound(new { message = "Product not found." });

            return Ok(product);
        }

        [HttpGet("{id:int}/related")]
        [AllowAnonymous]
        public async Task<IActionResult> GetRelated(int id, [FromQuery] int count = 10)
        {
            count = Math.Clamp(count, 1, 10);

            var source = await _db.Products
                .Where(p => p.Id == id)
                .Select(p => new { p.Category, p.Price })
                .FirstOrDefaultAsync();

            if (source == null)
                return NotFound(new { message = "Product not found." });

            if (string.IsNullOrWhiteSpace(source.Category))
                return Ok(new List<ProductResponseDto>());

            var related = await _db.Products
                .Where(p => p.Id != id && p.Quantity > 0 && p.Category == source.Category)
                .OrderBy(p => Math.Abs(p.Price - source.Price))
                .Take(count)
                .Select(p => new ProductResponseDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    ImageUrl = p.ImageUrl,
                    Category = p.Category,
                    Price = p.Price,
                    Quantity = p.Quantity,
                    AverageRating = p.AverageRating,
                    ReviewCount = p.ReviewCount
                })
                .ToListAsync();

            return Ok(related);
        }

        [HttpPost("add")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Add(ProductDto dto)
        {
            var product = new Product
            {
                Name = dto.Name,
                Description = dto.Description,
                ImageUrl = dto.ImageUrl,
                Category = dto.Category,
                Price = dto.Price,
                Quantity = dto.Quantity
            };

            await using var transaction = await _db.Database.BeginTransactionAsync();
            _db.Products.Add(product);// EF Core starts tracking this object.
            await _db.SaveChangesAsync();// product.Id exists now
            await _publish.Publish(new ProductChanged(product.Id, product.Name));// it gets the id because product object is currently tracked by the ef core
            await _db.SaveChangesAsync();// saves the outbox row, MassTransit gets the published event and stores it in the Outbox.
            await transaction.CommitAsync();

            _logger.LogInformation("Product added: {Name}, Price: {Price}", product.Name, product.Price);
            await _cache.RemoveAsync("categories");

            return Ok(new { message = "Product added successfully.", product.Id });
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _db.Products.FindAsync(id);
            if (product == null)
                return NotFound(new { message = "Product not found." });

            _db.Products.Remove(product);
            await _publish.Publish(new ProductDeleted(id));
            await _db.SaveChangesAsync();
            await _cache.RemoveAsync("categories");

            return Ok(new { message = "Product deleted." });
        }

        [HttpPut("{id}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Update(int id, ProductDto dto)
        {
            var product = await _db.Products.FindAsync(id);
            if (product == null)
                return NotFound(new { message = "Product not found." });

            product.Name = dto.Name;
            product.Description = dto.Description;
            product.ImageUrl = dto.ImageUrl;
            product.Category = dto.Category;
            product.Price = dto.Price;
            product.Quantity = dto.Quantity;

            await _publish.Publish(new ProductChanged(product.Id, product.Name));
            await _db.SaveChangesAsync();// product change and outbox row, one save. in add method we save the product in database first because to publish the product we dont have productid, so we save the product in the database first

            _logger.LogInformation("Product {Id} updated: {Name}", id, product.Name);
            try { await _cache.RemoveAsync("categories"); }
            catch (Exception ex) { _logger.LogWarning(ex, "Failed to clear product categories cache."); }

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

            var addedProducts = new List<Product>();
            var errors = new List<string>();

            using (var reader = new StreamReader(file.OpenReadStream()))
            {
                string? line;
                int lineNumber = 0;
                bool isFirstLine = true;

                while ((line = await reader.ReadLineAsync()) != null)
                {
                    lineNumber++;

                    // Skip the header row
                    if (isFirstLine)
                    {
                        isFirstLine = false;
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(line))
                        continue; // skip blank lines

                    var columns = line.Split(',');

                    if (columns.Length < 3)
                    {
                        errors.Add($"Line {lineNumber}: expected at least 3 columns (Name, Price, Quantity), got {columns.Length}");
                        continue;
                    }

                    var name = columns[0].Trim();
                    var priceText = columns[1].Trim();
                    var quantityText = columns[2].Trim();
                    var description = columns.Length > 3 ? columns[3].Trim() : string.Empty;
                    var imageUrl = columns.Length > 4 ? columns[4].Trim() : string.Empty;
                    var category = columns.Length > 5 ? columns[5].Trim() : string.Empty;

                    if (string.IsNullOrWhiteSpace(name))
                    {
                        errors.Add($"Line {lineNumber}: product name is empty");
                        continue;
                    }

                    if (!decimal.TryParse(priceText, NumberStyles.Any, CultureInfo.InvariantCulture, out var price))
                    {
                        errors.Add($"Line {lineNumber}: '{priceText}' is not a valid price");
                        continue;
                    }

                    if (!int.TryParse(quantityText, out var quantity))
                    {
                        errors.Add($"Line {lineNumber}: '{quantityText}' is not a valid quantity");
                        continue;
                    }

                    addedProducts.Add(new Product
                    {
                        Name = name,
                        Price = price,
                        Quantity = quantity,
                        Description = description,
                        ImageUrl = imageUrl,
                        Category = category
                    });
                }
            }

            if (addedProducts.Count > 0)
            {
                await using var transaction = await _db.Database.BeginTransactionAsync();
                _db.Products.AddRange(addedProducts);
                await _db.SaveChangesAsync();
                foreach (var p in addedProducts)
                    await _publish.Publish(new ProductChanged(p.Id, p.Name));
                await _db.SaveChangesAsync();
                await transaction.CommitAsync();
                await _cache.RemoveAsync("categories");
            }
            _logger.LogInformation("CSV upload: {AddedCount} added, {ErrorCount} errors", addedProducts.Count, errors.Count);
            return Ok(new
            {
                message = $"{addedProducts.Count} product(s) added.",
                addedCount = addedProducts.Count,
                errorCount = errors.Count,
                errors
            });
        }
    }
}