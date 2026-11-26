namespace ReviewService.Models;

public class Notification
{
    public int Id { get; set; }
    public int ReviewId { get; set; }
    public Review? Review { get; set; }              // lets EF fill ReviewId when both are saved together
    public string Type { get; set; } = "New";        // "New" or "Edited"
    public string ProductName { get; set; } = "";
    public string UserName { get; set; } = "";
    public int Rating { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}