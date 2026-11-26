using CatalogService.Data;
using Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace CatalogService.Consumers;

public class ReviewStatsConsumer : IConsumer<ReviewStatsChanged>
{
    private readonly CatalogDbContext _db;
    public ReviewStatsConsumer(CatalogDbContext db) => _db = db;

    public async Task Consume(ConsumeContext<ReviewStatsChanged> context)
    {
        var m = context.Message;
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == m.ProductId);
        if (product == null) return;

        product.AverageRating = m.AverageRating;
        product.ReviewCount = m.ReviewCount;
        await _db.SaveChangesAsync();
    }
}