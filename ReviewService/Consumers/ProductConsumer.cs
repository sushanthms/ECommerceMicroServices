using Contracts;
using MassTransit;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;
using ReviewService.Data;
using ReviewService.Models;
using ReviewService.Services;

namespace ReviewService.Consumers;

public class ProductChangedConsumer : IConsumer<ProductChanged>
{
    private readonly ReviewDbContext _db;
    public ProductChangedConsumer(ReviewDbContext db) => _db = db;

    public async Task Consume(ConsumeContext<ProductChanged> context)// context.messageid, context.cancellationtoken
    {
        var m = context.Message;
        var existing = await _db.Products.FirstOrDefaultAsync(p => p.ProductId == m.ProductId);
        if (existing == null)
            _db.Products.Add(new ProductInfo { ProductId = m.ProductId, Name = m.Name });
        else
            existing.Name = m.Name;

        await _db.SaveChangesAsync();
    }
}

public class ProductDeletedConsumer : IConsumer<ProductDeleted>
{
    private readonly ReviewDbContext _db;
    private readonly IOutputCacheStore _outputCache;
    private readonly ReviewSummaryService _summary;

    public ProductDeletedConsumer(ReviewDbContext db, IOutputCacheStore outputCache, ReviewSummaryService summary)
    {
        _db = db;
        _outputCache = outputCache;
        _summary = summary;
    }

    public async Task Consume(ConsumeContext<ProductDeleted> context)
    {
        var productId = context.Message.ProductId;

        await _db.Reviews.Where(r => r.ProductId == productId).ExecuteDeleteAsync();
        await _db.Purchases.Where(p => p.ProductId == productId).ExecuteDeleteAsync();
        await _db.Products.Where(p => p.ProductId == productId).ExecuteDeleteAsync();

        try { await _summary.RefreshSummaryAsync(); } catch { }
        try { await _outputCache.EvictByTagAsync("AdminReviewList", CancellationToken.None); } catch { }
    }
}