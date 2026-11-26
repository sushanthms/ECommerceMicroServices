using System.Security.Claims;
using Contracts;
using MassTransit;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OrderService.Clients;
using OrderService.Data;
using OrderService.DTOs;
using OrderService.Models;
using OrderService.Services;
using Razorpay.Api;

namespace OrderService.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OrderController : ControllerBase
{
    private readonly OrderDbContext _db;
    private readonly IConfiguration _config;
    private readonly ICouponService _coupons;
    private readonly CatalogClient _catalog;
    private readonly IPublishEndpoint _publish;

    public OrderController(OrderDbContext db, IConfiguration config, ICouponService coupons, CatalogClient catalog, IPublishEndpoint publish)
    {
        _db = db;
        _config = config;
        _coupons = coupons;
        _catalog = catalog;
        _publish = publish;
    }

    private int GetCurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    [HttpPost("create")]
    public async Task<IActionResult> CreateOrder([FromBody] CreateOrderRequestDto? dto)
    {
        var userId = GetCurrentUserId();
        var selectedIds = dto?.SelectedProductIds?.Distinct().ToList();

        if (selectedIds == null || selectedIds.Count == 0)
            return BadRequest(new { message = "Please select products to purchase." });

        if (selectedIds.Any(id => id <= 0))
            return BadRequest(new { message = "Invalid product selection." });

        var cartItems = await _db.CartItems
            .Where(c => c.UserId == userId && selectedIds.Contains(c.ProductId))
            .ToListAsync();

        if (selectedIds.Any(id => !cartItems.Any(c => c.ProductId == id)))
            return BadRequest(new { message = "Some selected products are not in your cart." });

        // The key is a product id. The value is the whole CatalogProduct object for that product.
        var current = new Dictionary<int, CatalogProduct>();
        try
        {
            foreach (var item in cartItems)
            {
                var p = await _catalog.GetProductAsync(item.ProductId);
                if (p == null)
                    return BadRequest(new { message = $"{item.ProductName} is no longer available." });
                current[item.ProductId] = p;// item.productid is the key and p is put as the value
            }
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, new { message = "Product service is unavailable. Try again shortly." });
        }

        foreach (var item in cartItems)
        {
            var p = current[item.ProductId];
            if (p.Quantity < item.Quantity)
                return BadRequest(new { message = $"Only {p.Quantity} of {p.Name} left in stock." });
        }

        var subTotal = cartItems.Sum(c => current[c.ProductId].Price * c.Quantity);

        var result = await _coupons.EvaluateAsync(dto?.CouponCode, userId, subTotal);
        if (!result.Success)
            return BadRequest(new { message = result.Message });

        var total = result.Total;
        var amountInPaise = (int)Math.Round(total * 100m);

        // RESERVE the stock before payment (the user's own token is passed to Catalog)
        var token = Request.Headers.Authorization.ToString();
        var lines = cartItems.Select(c => new StockLine(c.ProductId, c.Quantity)).ToList();

        StockResult reserve;
        try
        {
            reserve = await _catalog.ReserveAsync(lines);
        }
        catch (HttpRequestException)
        {
            return StatusCode(503, new { message = "Product service is unavailable. Try again shortly." });
        }

        if (!reserve.Success)
            return BadRequest(new { message = reserve.Message });

        var keyId = _config["Razorpay:KeyId"]!;
        var keySecret = _config["Razorpay:KeySecret"]!;
        var client = new RazorpayClient(keyId, keySecret);
        var options = new Dictionary<string, object>
        {
            { "amount", amountInPaise },
            { "currency", "INR" },
            { "receipt", $"receipt_{userId}_{DateTime.UtcNow.Ticks}" }
        };

        string razorpayOrderId;
        try
        {
            Razorpay.Api.Order razorpayOrder = client.Order.Create(options);
            razorpayOrderId = razorpayOrder["id"].ToString()!;
        }
        catch (Exception ex)
        {
            try { await _catalog.ReleaseAsync(lines); } catch { }     // give the stock back
            return StatusCode(500, new { message = "Razorpay error: " + ex.Message });
        }

        var order = new Models.Order
        {
            UserId = userId,
            CustomerName = User.FindFirstValue(ClaimTypes.Name) ?? "",
            CustomerEmail = User.FindFirstValue(ClaimTypes.Email) ?? "",
            Status = "Pending",
            SubTotal = subTotal,
            DiscountAmount = result.Discount,
            TotalAmount = total,
            CouponCode = result.Coupon?.Code,
            CouponId = result.Coupon?.Id,
            RazorpayOrderId = razorpayOrderId
        };

        foreach (var item in cartItems)
        {
            var p = current[item.ProductId];
            order.Items.Add(new OrderItem
            {
                ProductId = item.ProductId,
                ProductName = p.Name,
                Price = p.Price,
                Quantity = item.Quantity
            });
        }

        try
        {
            _db.Orders.Add(order);
            await _db.SaveChangesAsync();
        }
        catch
        {
            try { await _catalog.ReleaseAsync(lines); } catch { }
            return StatusCode(500, new { message = "Could not create the order. Please try again." });
        }

        return Ok(new CreateOrderResponseDto
        {
            RazorpayOrderId = razorpayOrderId,
            KeyId = keyId,
            AmountInPaise = amountInPaise,
            SubTotal = subTotal,
            Discount = result.Discount,
            Total = total
        });
    }

    [HttpPost("verify")]
    public async Task<IActionResult> VerifyPayment(VerifyPaymentDto dto)
    {
        var userId = GetCurrentUserId();

        var order = await _db.Orders.Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.RazorpayOrderId == dto.RazorpayOrderId && o.UserId == userId);

        if (order == null)
            return NotFound(new { message = "Order not found." });

        if (order.Status == "Paid")
            return Ok(new { message = "Order already confirmed.", orderId = order.Id });

        if (order.Status == "Cancelled")
            return BadRequest(new { message = "This order was cancelled. Please place the order again." });

        _ = new RazorpayClient(_config["Razorpay:KeyId"]!, _config["Razorpay:KeySecret"]!);
        var attributes = new Dictionary<string, string>
        {
            { "razorpay_order_id", dto.RazorpayOrderId },
            { "razorpay_payment_id", dto.RazorpayPaymentId },
            { "razorpay_signature", dto.RazorpaySignature }
        };
        try { Utils.verifyPaymentSignature(attributes); }
        catch (Exception) { return BadRequest(new { message = "Payment verification failed." }); }

        using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            if (order.CouponId.HasValue)
            {
                var couponId = order.CouponId.Value;
                var rows = await _db.Coupons
                    .Where(c => c.Id == couponId && (c.UsageLimit == null || c.UsedCount < c.UsageLimit))
                    .ExecuteUpdateAsync(s => s.SetProperty(c => c.UsedCount, c => c.UsedCount + 1));
                if (rows == 0)
                    throw new InvalidOperationException("This coupon has been fully used.");

                _db.CouponRedemptions.Add(new CouponRedemption
                {
                    CouponId = couponId,
                    UserId = userId,
                    OrderId = order.Id,
                    DiscountAmount = order.DiscountAmount
                });
            }

            order.Status = "Paid";
            order.RazorpayPaymentId = dto.RazorpayPaymentId;

            var paidIds = order.Items.Select(i => i.ProductId).ToList();
            var cartRows = await _db.CartItems
                .Where(c => c.UserId == userId && paidIds.Contains(c.ProductId))
                .ToListAsync();
            _db.CartItems.RemoveRange(cartRows);

            // goes into the OutboxMessage table, not to RabbitMQ yet
            await _publish.Publish(new OrderPaid(order.Id, userId, order.Items.Select(i => new OrderLine(i.ProductId, i.Quantity)).ToList()));

            await _db.SaveChangesAsync();        // order + cart + coupon + outbox row, saved together
            await transaction.CommitAsync();
        }
        catch (Exception ex)
        {
            await transaction.RollbackAsync();
            return BadRequest(new { message = ex.Message });
        }

        return Ok(new { message = "Payment verified, order placed.", orderId = order.Id });
    }

    [HttpPost("cancel")]
    public async Task<IActionResult> Cancel(CancelOrderDto dto)
    {
        var userId = GetCurrentUserId();

        var order = await _db.Orders.Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.RazorpayOrderId == dto.RazorpayOrderId && o.UserId == userId);
        if (order == null)
            return NotFound(new { message = "Order not found." });

        // only a Pending order can be cancelled. The first caller wins(we cant call cancel twice), so stock is released once.
        var changed = await _db.Orders
            .Where(o => o.Id == order.Id && o.Status == "Pending")
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, "Cancelled"));
        if (changed == 0)
            return Ok(new { message = "Nothing to cancel." });

        var token = Request.Headers.Authorization.ToString();
        var lines = order.Items.Select(i => new StockLine(i.ProductId, i.Quantity)).ToList();
        try { await _catalog.ReleaseAsync(lines); } catch { }

        return Ok(new { message = "Order cancelled." });
    }

    [HttpGet("my-orders")]
    public async Task<IActionResult> GetMyOrders()
    {
        var userId = GetCurrentUserId();

        var orders = await _db.Orders
            .Where(o => o.UserId == userId && o.Status == "Paid")
            .OrderByDescending(o => o.CreatedAt)
            .Select(o => new OrderResponseDto
            {
                Id = o.Id,
                SubTotal = o.SubTotal > 0 ? o.SubTotal : o.TotalAmount,
                DiscountAmount = o.DiscountAmount,
                CouponCode = o.CouponCode,
                TotalAmount = o.TotalAmount,
                Status = o.Status,
                CreatedAt = o.CreatedAt,
                Items = o.Items.Select(i => new OrderItemResponseDto
                {
                    ProductId = i.ProductId,
                    ProductName = i.ProductName,
                    Price = i.Price,
                    Quantity = i.Quantity
                }).ToList()
            })
            .ToListAsync();

        return Ok(orders);
    }

    [HttpGet("admin/all")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAllOrders(int pageNumber = 1, int pageSize = 10, string? status = null, DateTime? date = null)
    {
        pageNumber = Math.Max(1, pageNumber);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _db.Orders.AsQueryable();

        if (!string.IsNullOrEmpty(status) && status != "All")
            query = query.Where(o => o.Status == status);

        if (date.HasValue)
        {
            var d = date.Value.Date;
            query = query.Where(o => o.CreatedAt >= d && o.CreatedAt < d.AddDays(1));
        }

        var totalOrders = await query.CountAsync();

        var orders = await query
            .OrderByDescending(o => o.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .Select(o => new
            {
                o.Id,
                o.UserId,
                CustomerName = o.CustomerName,
                CustomerEmail = o.CustomerEmail,
                o.SubTotal,
                o.DiscountAmount,
                o.CouponCode,
                o.TotalAmount,
                o.Status,
                o.CreatedAt,
                Items = o.Items.Select(i => new { i.ProductId, i.ProductName, i.Price, i.Quantity }).ToList()
            })
            .ToListAsync();

        return Ok(new
        {
            orders,
            totalOrders,
            pageNumber,
            pageSize,
            totalPages = (int)Math.Ceiling(totalOrders / (double)pageSize)
        });
    }

    [HttpGet("admin/stats")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Stats([FromQuery] DateOnly? startDate)
    {
        var totalSales = await _db.Orders.Where(o => o.Status == "Paid")
            .SumAsync(o => (decimal?)o.TotalAmount) ?? 0;
        var totalOrders = await _db.Orders.CountAsync(o => o.Status == "Paid");

        var today = DateTime.UtcNow.AddMinutes(330).Date;
        var start = startDate?.ToDateTime(TimeOnly.MinValue) ?? today.AddDays(-6);
        var startUtc = start.AddMinutes(-330);
        var endUtc = start.AddDays(7).AddMinutes(-330);

        var rows = await _db.Orders
            .Where(o => o.Status == "Paid" && o.CreatedAt >= startUtc && o.CreatedAt < endUtc)
            .GroupBy(o => o.CreatedAt.AddMinutes(330).Date)
            .Select(g => new { Date = g.Key, Sales = g.Sum(o => o.TotalAmount) })
            .ToListAsync();

        var dailySales = Enumerable.Range(0, 7).Select(i =>
        {
            var d = start.AddDays(i);
            return new
            {
                date = d.ToString("yyyy-MM-dd"),
                day = d.ToString("ddd dd"),
                sales = rows.FirstOrDefault(x => x.Date == d)?.Sales ?? 0
            };
        }).ToList();

        return Ok(new { totalSales, totalOrders, dailySales });
    }
}