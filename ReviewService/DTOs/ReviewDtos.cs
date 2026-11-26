using System.ComponentModel.DataAnnotations;
// the validation of data during creation, update, and retrieval is different, so we dont write validation in model.cs
// we create separate dto for each operations
// we reuse the dto rules for different endpoints

namespace ReviewService.DTOs
{
    // What React sends when adding a review
    public class CreateReviewDto
    {
        public int ProductId { get; set; }
        [Range(1, 5) ]public int Rating { get; set; }
        [MaxLength(1000)] public string Comment { get; set; } = string.Empty;
    }

    // What React sends when editing a review
    public class UpdateReviewDto
    {
        [Range(1, 5)] public int Rating { get; set; }
        [MaxLength(1000)] public string Comment { get; set; } = string.Empty;
    }

    // One review shown on the product page
    public class ReviewResponseDto
    {
        public int Id { get; set; }
        public int Rating { get; set; }
        public string Comment { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public bool IsMine { get; set; }
    }

    // Everything the product page needs, in one response
    public class ProductReviewsDto
    {
        public double Average { get; set; }
        public int Count { get; set; }
        public List<ReviewResponseDto> Reviews { get; set; } = new();
        public bool CanReview { get; set; }
    }
}