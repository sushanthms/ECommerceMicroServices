namespace ReviewService.Models;

public class ProductInfo
{
    public int ProductId { get; set; }      // same id as in Catalog service
    public string Name { get; set; } = string.Empty;
}