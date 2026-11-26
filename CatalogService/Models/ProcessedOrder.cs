namespace CatalogService.Models;
// this is like a notebook to store which order's stock reduce has been done
public class ProcessedOrder
{
    public int Id { get; set; }
    public int OrderId { get; set; }// the order we have already handled
}