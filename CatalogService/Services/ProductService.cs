using System.Globalization;
using System.Text.Json;
using CatalogService.Data;
using CatalogService.DTOs;
using CatalogService.Models;
using Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;

namespace CatalogService.Services
{
    public class ProductService
    {
        private readonly CatalogDbContext _db;
        private readonly IDistributedCache _cache;
        private readonly IPublishEndpoint _publish;

        public ProductService(
            CatalogDbContext db,
            IDistributedCache cache,
            IPublishEndpoint publish)
        {
            _db = db;
            _cache = cache;
            _publish = publish;
        }

        public async Task<(List<ProductResponseDto> Products, int TotalCount, int TotalPages)>
            GetAllAsync(ProductFilterDto filter)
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

            var totalPages = (int)Math.Ceiling(
                totalCount / (double)filter.PageSize);

            return (products, totalCount, totalPages);
        }

        public async Task<List<string>> GetCategoriesAsync()
        {
            var cached = await _cache.GetStringAsync("categories");

            if (cached != null)
            {
                return JsonSerializer.Deserialize<List<string>>(cached)
                    ?? new List<string>();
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
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
                });

            return categories;
        }

        public async Task<ProductResponseDto?> GetByIdAsync(int id)
        {
            return await _db.Products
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
        }

        public async Task<(List<ProductResponseDto> Products, bool NotFound)>
            GetRelatedAsync(int id, int count)
        {
            count = Math.Clamp(count, 1, 10);

            var source = await _db.Products
                .Where(p => p.Id == id)
                .Select(p => new { p.Category, p.Price })
                .FirstOrDefaultAsync();

            if (source == null)
                return (new List<ProductResponseDto>(), true);

            if (string.IsNullOrWhiteSpace(source.Category))
                return (new List<ProductResponseDto>(), false);

            var related = await _db.Products
                .Where(p =>
                    p.Id != id &&
                    p.Quantity > 0 &&
                    p.Category == source.Category)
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

            return (related, false);
        }

        public async Task<int> AddProductAsync(ProductDto dto)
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

            await using var transaction =
                await _db.Database.BeginTransactionAsync();

            _db.Products.Add(product);

            await _db.SaveChangesAsync();

            await _publish.Publish(
                new ProductChanged(product.Id, product.Name));

            await _db.SaveChangesAsync();

            await transaction.CommitAsync();

            await _cache.RemoveAsync("categories");

            return product.Id;
        }

        public async Task<bool> DeleteProductAsync(int id)
        {
            var product = await _db.Products.FindAsync(id);

            if (product == null)
                return false;

            _db.Products.Remove(product);

            await _publish.Publish(new ProductDeleted(id));

            await _db.SaveChangesAsync();

            await _cache.RemoveAsync("categories");

            return true;
        }

        public async Task<bool> UpdateProductAsync(int id, ProductDto dto)
        {
            var product = await _db.Products.FindAsync(id);

            if (product == null)
                return false;

            product.Name = dto.Name;
            product.Description = dto.Description;
            product.ImageUrl = dto.ImageUrl;
            product.Category = dto.Category;
            product.Price = dto.Price;
            product.Quantity = dto.Quantity;

            await _publish.Publish(
                new ProductChanged(product.Id, product.Name));

            await _db.SaveChangesAsync();

            try
            {
                await _cache.RemoveAsync("categories");
            }
            catch
            {
            }

            return true;
        }

        public async Task<(int AddedCount, List<string> Errors)> UploadCsvAsync(
            IFormFile file)
        {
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

                    if (isFirstLine)
                    {
                        isFirstLine = false;
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(line))
                        continue;

                    var columns = line.Split(',');

                    if (columns.Length < 3)
                    {
                        errors.Add(
                            $"Line {lineNumber}: expected at least 3 columns (Name, Price, Quantity), got {columns.Length}");
                        continue;
                    }

                    var name = columns[0].Trim();
                    var priceText = columns[1].Trim();
                    var quantityText = columns[2].Trim();

                    var description = columns.Length > 3
                        ? columns[3].Trim()
                        : string.Empty;

                    var imageUrl = columns.Length > 4
                        ? columns[4].Trim()
                        : string.Empty;

                    var category = columns.Length > 5
                        ? columns[5].Trim()
                        : string.Empty;

                    if (string.IsNullOrWhiteSpace(name))
                    {
                        errors.Add(
                            $"Line {lineNumber}: product name is empty");
                        continue;
                    }

                    if (!decimal.TryParse(
                        priceText,
                        NumberStyles.Any,
                        CultureInfo.InvariantCulture,
                        out var price))
                    {
                        errors.Add(
                            $"Line {lineNumber}: '{priceText}' is not a valid price");
                        continue;
                    }

                    if (!int.TryParse(quantityText, out var quantity))
                    {
                        errors.Add(
                            $"Line {lineNumber}: '{quantityText}' is not a valid quantity");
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
                await using var transaction =
                    await _db.Database.BeginTransactionAsync();

                _db.Products.AddRange(addedProducts);

                await _db.SaveChangesAsync();

                foreach (var product in addedProducts)
                {
                    await _publish.Publish(
                        new ProductChanged(product.Id, product.Name));
                }

                await _db.SaveChangesAsync();

                await transaction.CommitAsync();

                await _cache.RemoveAsync("categories");
            }

            return (addedProducts.Count, errors);
        }
    }
}
