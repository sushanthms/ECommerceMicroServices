using Microsoft.EntityFrameworkCore;
using ReviewService.Models;
using MassTransit;

namespace ReviewService.Data;

public class ReviewDbContext : DbContext
{
    public ReviewDbContext(DbContextOptions<ReviewDbContext> options) : base(options) { }

    public DbSet<Review> Reviews => Set<Review>();
    public DbSet<ProductInfo> Products => Set<ProductInfo>();
    public DbSet<Purchase> Purchases => Set<Purchase>();
    public DbSet<Notification> Notifications => Set<Notification>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        // one review per user per product (your old unique index)
        b.Entity<Review>().HasIndex(r => new { r.ProductId, r.UserId }).IsUnique();

        // ids come from Catalog service, so the DB must not generate them
        b.Entity<ProductInfo>().HasKey(p => p.ProductId);
        b.Entity<ProductInfo>().Property(p => p.ProductId).ValueGeneratedNever();

        b.Entity<Purchase>().HasIndex(p => new { p.UserId, p.ProductId }).IsUnique();

        b.AddInboxStateEntity();
        b.AddOutboxMessageEntity();
        b.AddOutboxStateEntity();
    }
}