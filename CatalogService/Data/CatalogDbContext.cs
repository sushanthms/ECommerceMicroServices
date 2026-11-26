using CatalogService.Models;
using Microsoft.EntityFrameworkCore;
using MassTransit;

namespace CatalogService.Data;

public class CatalogDbContext : DbContext
{
    public CatalogDbContext(DbContextOptions<CatalogDbContext> options) : base(options) { }
    public DbSet<User> Users => Set<User>();
    public DbSet<Product> Products => Set<Product>();
    public DbSet<ProcessedOrder> ProcessedOrders => Set<ProcessedOrder>();
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<ProcessedOrder>().HasIndex(p => p.OrderId).IsUnique();
        b.AddInboxStateEntity();
        b.AddOutboxMessageEntity();
        b.AddOutboxStateEntity();
    }
}