namespace CatalogService.DTOs;

public class StockItemDto
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}

public class StockRequestDto
{
    public List<StockItemDto> Items { get; set; } = new();
}