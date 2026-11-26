using Microsoft.EntityFrameworkCore;
using OrderService.Clients;
using OrderService.Data;

namespace OrderService.Services;

public class ExpiredOrderService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ExpiredOrderService> _logger;

    public ExpiredOrderService(IServiceScopeFactory scopeFactory, ILogger<ExpiredOrderService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CancelExpiredOrders();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while cancelling expired orders.");
            }

            try
            {
                await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task CancelExpiredOrders()
    {
        // the database and the client are "scoped", so the job makes its own scope each round
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
        var catalog = scope.ServiceProvider.GetRequiredService<CatalogClient>();

        var limit = DateTime.UtcNow.AddMinutes(-10);     // unpaid for more than 10 minutes

        var expired = await db.Orders.Include(o => o.Items)
            .Where(o => o.Status == "Pending" && o.CreatedAt < limit)
            .ToListAsync();

        foreach (var order in expired)
        {
            // Pending → Cancelled. Only the caller that really changes the row continues.
            var changed = await db.Orders
                .Where(o => o.Id == order.Id && o.Status == "Pending")
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "Cancelled"));

            if (changed == 0)
                continue;       // the user just paid or cancelled it, so leave it alone

            var lines = order.Items.Select(i => new StockLine(i.ProductId, i.Quantity)).ToList();

            try
            {
                await catalog.ReleaseAsync(lines);
                _logger.LogInformation("Order {OrderId} expired, stock released.", order.Id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Order {OrderId} expired but stock could not be released.", order.Id);
            }
        }
    }
}