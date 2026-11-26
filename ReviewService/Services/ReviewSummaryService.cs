using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Distributed;
using ReviewService.Data;
using System.Text.Json;

namespace ReviewService.Services
{
    public class ReviewSummaryService
    {
        private const string CacheKey = "admin:review-summary";
        private static readonly SemaphoreSlim _lock = new(1, 1);
        private readonly ReviewDbContext _db;
        private readonly IDistributedCache _cache;

        public ReviewSummaryService(ReviewDbContext db, IDistributedCache cache)
        {
            _db = db;
            _cache = cache;
        }

        public async Task<string> GetSummaryAsync()
        {
            var cached = await _cache.GetStringAsync(CacheKey);
            if (cached != null) return cached;

            await _lock.WaitAsync();
            try
            {
                cached = await _cache.GetStringAsync(CacheKey);
                if (cached != null) return cached;
                return await RefreshSummaryAsync();
            }
            finally
            {
                _lock.Release();
            }
        }

        public async Task<string> RefreshSummaryAsync()
        {
            var groups = await _db.Reviews.AsNoTracking()
                .GroupBy(r => new { r.Status, r.IsHidden, r.Rating })
                .Select(g => new { g.Key.Status, g.Key.IsHidden, g.Key.Rating, Count = g.Count() })
                .ToListAsync();

            var total = groups.Sum(g => g.Count);
            var pending = groups.Where(g => g.Status == "Pending").Sum(g => g.Count);
            var hidden = groups.Where(g => g.IsHidden).Sum(g => g.Count);

            var approvedGroups = groups.Where(g => g.Status == "Approved" && !g.IsHidden).ToList();
            var approvedCount = approvedGroups.Sum(g => g.Count);

            var average = approvedCount == 0
                ? 0
                : Math.Round(approvedGroups.Sum(g => g.Rating * g.Count) / (double)approvedCount, 1);

            var stars = approvedGroups
                .GroupBy(g => g.Rating)
                .Select(g => new { rating = g.Key, count = g.Sum(x => x.Count) })
                .ToList();

            // now reads the LOCAL products table
            var products = await _db.Products.AsNoTracking()
                .Select(p => new { productId = p.ProductId, name = p.Name })
                .ToListAsync();

            var json = JsonSerializer.Serialize(
                new { stats = new { total, pending, approved = approvedCount, hidden, average, stars }, products },
                new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

            await _cache.SetStringAsync(CacheKey, json,
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5) });

            return json;
        }
    }
}