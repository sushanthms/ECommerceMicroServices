namespace OrderService.Models;

public class CartItem
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;   // snapshot
    public string ImageUrl { get; set; } = string.Empty;      // snapshot
    public decimal UnitPrice { get; set; }                    // snapshot
    public int Quantity { get; set; }
    public DateTime AddedAt { get; set; } = DateTime.UtcNow;
}