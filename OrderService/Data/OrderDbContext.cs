using Microsoft.EntityFrameworkCore;
using OrderService.Models;
using MassTransit;

namespace OrderService.Data;

public class OrderDbContext : DbContext
{
    public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options) { }

    public DbSet<CartItem> CartItems => Set<CartItem>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();
    public DbSet<Coupon> Coupons => Set<Coupon>();
    public DbSet<CouponRedemption> CouponRedemptions => Set<CouponRedemption>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<CartItem>().Property(c => c.UnitPrice).HasPrecision(18, 2);

        b.Entity<Coupon>().HasIndex(c => c.Code).IsUnique();
        b.Entity<Coupon>().Property(c => c.Value).HasPrecision(18, 2);
        b.Entity<Coupon>().Property(c => c.MaxDiscount).HasPrecision(18, 2);
        b.Entity<Coupon>().Property(c => c.MinOrderAmount).HasPrecision(18, 2);

        b.Entity<CouponRedemption>().HasIndex(r => new { r.CouponId, r.UserId }).IsUnique();
        b.Entity<CouponRedemption>().HasOne(r => r.Coupon).WithMany().HasForeignKey(r => r.CouponId);
        b.Entity<CouponRedemption>().Property(r => r.DiscountAmount).HasPrecision(18, 2);

        b.Entity<Order>().HasIndex(o => o.RazorpayOrderId);
        b.Entity<Order>().Property(o => o.TotalAmount).HasPrecision(18, 2);
        b.Entity<Order>().Property(o => o.SubTotal).HasPrecision(18, 2);
        b.Entity<Order>().Property(o => o.DiscountAmount).HasPrecision(18, 2);

        b.Entity<OrderItem>().Property(i => i.Price).HasPrecision(18, 2);

        b.AddInboxStateEntity();
        b.AddOutboxMessageEntity();
        b.AddOutboxStateEntity();
    }
}