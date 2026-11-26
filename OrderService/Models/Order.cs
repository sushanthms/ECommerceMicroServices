namespace OrderService.Models;

public class Order
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string CustomerName { get; set; } = string.Empty;    // NEW: copied from JWT
    public string CustomerEmail { get; set; } = string.Empty;   // NEW: copied from JWT
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = "Pending";
    public string? RazorpayOrderId { get; set; }
    public string? RazorpayPaymentId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public decimal SubTotal { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? CouponCode { get; set; }
    public int? CouponId { get; set; }
    public List<OrderItem> Items { get; set; } = new();
    public string DeliveryStatus { get; set; } = "Processing";
}