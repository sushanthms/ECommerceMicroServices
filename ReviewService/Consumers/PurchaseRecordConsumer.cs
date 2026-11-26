using Contracts;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using ReviewService.Data;
using ReviewService.Models;

namespace ReviewService.Consumers;

public class PurchaseRecordConsumer : IConsumer<OrderPaid>
{
    private readonly ReviewDbContext _db;
    public PurchaseRecordConsumer(ReviewDbContext db) => _db = db;

    public async Task Consume(ConsumeContext<OrderPaid> context)
    {
        var m = context.Message;
        foreach (var line in m.Items)
        {
            var exists = await _db.Purchases
                .AnyAsync(p => p.UserId == m.UserId && p.ProductId == line.ProductId);
            if (!exists)
                _db.Purchases.Add(new Purchase { UserId = m.UserId, ProductId = line.ProductId });
        }
        await _db.SaveChangesAsync();
    }
}