using System.ComponentModel.DataAnnotations;

namespace Product.Order.API.Models
{
    public class OrderModel
    {
        [Key]
        public Guid Id { get; set; }

        [Required]
        public Guid ProductId { get; set; }

        [Range(1, 100000)]
        public int Quantity { get; set; }

        [Range(0, 1000000)]
        public decimal UnitPrice { get; set; }

        [Required]
        [MaxLength(30)]
        public string Status { get; set; } = "Placed";

        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}
