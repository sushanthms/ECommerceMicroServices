using System.Security.Claims;
using ReviewService.Data;
using ReviewService.DTOs;
using ReviewService.Models;
using ReviewService.Hubs;
using ReviewService.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using MassTransit;
using Contracts;

namespace ReviewService.Controllers
{
    [ApiController]
    [Route("api/reviews")]
    [Authorize]
    public class ReviewsController : ControllerBase
    {
        private readonly ReviewDbContext _db;
        private readonly IOutputCacheStore _outputCacheStore;
        private readonly IHubContext<ReviewHub> _hub;
        private readonly ReviewSummaryService _summaryService;
        private readonly IPublishEndpoint _publish;

        // Saves the pending review change AND the stats event together.
        // Stats are read inside the same transaction, so they include the change just made.
        private async Task SaveAndPublishStats(int productId)
        {
            await using var transaction = await _db.Database.BeginTransactionAsync();

            await _db.SaveChangesAsync();// the review change

            var approved = _db.Reviews.Where(r => r.ProductId == productId && r.Status == "Approved" && !r.IsHidden);
            var count = await approved.CountAsync();
            var avg = count == 0 ? 0 : Math.Round(await approved.AverageAsync(r => r.Rating), 1);

            await _publish.Publish(new ReviewStatsChanged(productId, avg, count));
            await _db.SaveChangesAsync();// the outbox row

            await transaction.CommitAsync();
        }

        public ReviewsController(ReviewDbContext db, IHubContext<ReviewHub> hub, IOutputCacheStore outputCacheStore, ReviewSummaryService summaryService, IPublishEndpoint publish)
        {
            _db = db;
            _hub = hub;
            _outputCacheStore = outputCacheStore;
            _summaryService = summaryService;
            _publish = publish;
        }

        private int GetCurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // CHANGED: reads local Purchases table instead of Orders
        private Task<bool> HasBought(int userId, int productId) =>
            _db.Purchases.AnyAsync(p => p.UserId == userId && p.ProductId == productId);

        private async Task ClearAdminCache()
        {
            try { await _summaryService.RefreshSummaryAsync(); } catch { }
            try { await _outputCacheStore.EvictByTagAsync("AdminReviewList", CancellationToken.None); } catch { }
        }

        [HttpPost]
        public async Task<IActionResult> Add(CreateReviewDto dto)
        {
            var userId = GetCurrentUserId();
            var userName = User.FindFirstValue(ClaimTypes.Name) ?? "User";   // CHANGED (check claim name)

            // CHANGED: local products table
            var productName = await _db.Products
                .Where(p => p.ProductId == dto.ProductId)
                .Select(p => p.Name)
                .FirstOrDefaultAsync();

            if (productName == null)
                return NotFound("Product not found.");

            if (!await HasBought(userId, dto.ProductId))
                return StatusCode(403, "You can review only products you have bought.");

            var already = await _db.Reviews.AnyAsync(r => r.ProductId == dto.ProductId && r.UserId == userId);
            if (already)
                return Conflict("You already reviewed this product.");

            var review = new Review
            {
                ProductId = dto.ProductId,
                UserId = userId,
                UserName = userName,
                Rating = dto.Rating,
                Comment = dto.Comment,
                Status = "Pending"
            };

            _db.Reviews.Add(review);
            _db.Notifications.Add(new Notification
            {
                Review = review,// EF links it and fills ReviewId after the insert
                Type = "New",
                ProductName = productName,
                UserName = userName,
                Rating = dto.Rating
            });

            try { await _db.SaveChangesAsync(); }
            catch (DbUpdateException) { return Conflict("You already reviewed this product."); }

            await ClearAdminCache();

            try
            {
                await _hub.Clients.Group("admins").SendAsync("NewReview", new
                {
                    review.Id,
                    review.ProductId,
                    ProductName = productName,
                    review.Rating
                });
            }
            catch { }

            return Ok(new { review.Id, review.Rating, review.Comment, review.CreatedAt });
        }

        [HttpGet("product/{productId}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetByProduct(int productId, int? rating, string sort = "latest")
        {
            var userIdText = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var userId = userIdText == null ? 0 : int.Parse(userIdText);

            var all = _db.Reviews.Where(r => r.ProductId == productId && r.Status == "Approved" && !r.IsHidden);
            var count = await all.CountAsync();
            var average = count == 0 ? 0 : Math.Round(await all.AverageAsync(r => r.Rating), 1);

            var query = all.AsNoTracking();
            if (rating != null) query = query.Where(r => r.Rating == rating);

            query = sort == "oldest" ? query.OrderBy(r => r.CreatedAt) : query.OrderByDescending(r => r.CreatedAt);

            var reviews = await query
                .Select(r => new ReviewResponseDto
                {
                    Id = r.Id,
                    Rating = r.Rating,
                    Comment = r.Comment,
                    UserName = r.UserName,                             // CHANGED
                    CreatedAt = r.CreatedAt,
                    IsMine = r.UserId == userId
                })
                .ToListAsync();

            var canReview = false;
            if (userId != 0)
            {
                var bought = await HasBought(userId, productId);
                var alreadyReviewed = await _db.Reviews.AnyAsync(r => r.ProductId == productId && r.UserId == userId);
                canReview = bought && !alreadyReviewed;
            }

            return Ok(new ProductReviewsDto { Average = average, Count = count, Reviews = reviews, CanReview = canReview });
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, UpdateReviewDto dto)
        {
            var userId = GetCurrentUserId();
            var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
            if (review == null) return NotFound("Review not found.");

            review.Rating = dto.Rating;
            review.Comment = dto.Comment;
            review.UpdatedAt = DateTime.UtcNow;
            review.Status = "Pending";

            var productName = await _db.Products
                .Where(p => p.ProductId == review.ProductId)
                .Select(p => p.Name)
                .FirstOrDefaultAsync();

            _db.Notifications.Add(new Notification
            {
                ReviewId = review.Id,
                Type = "Edited",
                ProductName = productName ?? "",
                UserName = review.UserName,
                Rating = review.Rating
            });

            await SaveAndPublishStats(review.ProductId);     // its first save also writes the notification
            await ClearAdminCache();

            try
            {
                await _hub.Clients.Group("admins").SendAsync("NewReview", new
                {
                    review.Id,
                    review.ProductId,
                    ProductName = productName,
                    review.Rating
                });
            }
            catch { }
            return Ok(new { review.Id, review.Rating, review.Comment, review.UpdatedAt });
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = GetCurrentUserId();
            var review = await _db.Reviews.FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
            if (review == null) return NotFound("Review not found.");

            _db.Reviews.Remove(review);
            await SaveAndPublishStats(review.ProductId);
            await ClearAdminCache();
            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [OutputCache(PolicyName = "AdminReviewList")]
        [HttpGet("admin")]
        public async Task<IActionResult> AdminList(int? rating, int? productId, int? userId,
            string sortBy = "latest", int page = 1, bool hiddenOnly = false, string? status = null, int? reviewId = null)
        {
            const int pageSize = 5;
            page = Math.Max(page, 1);

            var query = _db.Reviews.AsNoTracking().AsQueryable();

            if (!string.IsNullOrEmpty(status) && status.ToLower() != "all")
                query = query.Where(r => r.Status == status);
            if (hiddenOnly) query = query.Where(r => r.IsHidden);
            if (rating != null) query = query.Where(r => r.Rating == rating);
            if (productId != null) query = query.Where(r => r.ProductId == productId);
            if (userId.HasValue) query = query.Where(r => r.UserId == userId.Value);
            if (reviewId != null) query = query.Where(r => r.Id == reviewId);

            var total = await query.CountAsync();

            query = sortBy.ToLower() == "highest"
                ? query.OrderByDescending(r => r.Rating).ThenByDescending(r => r.CreatedAt)
                : query.OrderByDescending(r => r.CreatedAt);

            var rows = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            // get product names for just these rows from the local table
            var ids = rows.Select(r => r.ProductId).Distinct().ToList();
            var names = await _db.Products
                .Where(p => ids.Contains(p.ProductId))
                .ToDictionaryAsync(p => p.ProductId, p => p.Name);

            var items = rows.Select(r => new
            {
                r.Id,
                r.ProductId,
                ProductName = names.GetValueOrDefault(r.ProductId, "Unknown"),
                r.UserName,
                r.Rating,
                r.Comment,
                r.IsHidden,
                r.Status,
                r.CreatedAt
            }).ToList();

            var productAverage = productId.HasValue
                ? await _db.Reviews
                    .Where(r => r.ProductId == productId.Value && r.Status == "Approved" && !r.IsHidden)
                    .AverageAsync(r => (double?)r.Rating)
                : null;

            var users = (hiddenOnly || status == "Pending")
                ? null
                : await _db.Reviews
                    .Select(r => new { r.UserId, r.UserName })
                    .Distinct()
                    .OrderBy(u => u.UserName)
                    .ToListAsync();

            return Ok(new { items, total, page, pageSize, productAverage, users });
        }

        [Authorize(Roles = "Admin")]
        [HttpGet("admin/summary")]
        public async Task<IActionResult> AdminSummary()
        {
            var json = await _summaryService.GetSummaryAsync();
            return Content(json, "application/json");
        }

        [Authorize(Roles = "Admin")]
        [HttpPost("{id}/toggle-hide")]
        public async Task<IActionResult> ToggleHide(int id)
        {
            var review = await _db.Reviews.FindAsync(id);
            if (review == null) return NotFound("Review not found.");

            review.IsHidden = !review.IsHidden;
            await SaveAndPublishStats(review.ProductId);
            await ClearAdminCache();
            return Ok(new { review.Id, review.IsHidden });
        }

        [Authorize(Roles = "Admin")]
        [HttpDelete("admin/{id}")]
        public async Task<IActionResult> AdminDelete(int id)
        {
            var review = await _db.Reviews.FindAsync(id);
            if (review == null) return NotFound("Review not found.");

            _db.Reviews.Remove(review);
            await SaveAndPublishStats(review.ProductId);
            await ClearAdminCache();
            return NoContent();
        }

        [Authorize(Roles = "Admin")]
        [HttpPut("admin/{id}/status")]
        public async Task<IActionResult> UpdateReviewStatus(int id, string status)
        {
            if (status != "Approved" && status != "Rejected")
                return BadRequest("Invalid review status.");

            var review = await _db.Reviews.FindAsync(id);
            if (review == null) return NotFound("Review not found.");

            review.Status = status;
            if (status == "Approved") review.IsHidden = false;

            await SaveAndPublishStats(review.ProductId);
            await ClearAdminCache();

            return Ok(new { message = $"Review {status.ToLower()} successfully.", review.Id, review.Status });
        }
    }
}