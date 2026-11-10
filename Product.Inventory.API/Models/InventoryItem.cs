using System.ComponentModel.DataAnnotations;

namespace Product.Inventory.API.Models
{
    public class InventoryItem
    {
        [Key]
        public Guid ProductId { get; set; }

        [Range(0, int.MaxValue)]
        public int OnHand { get; set; }

        [Range(0, int.MaxValue)]
        public int Reserved { get; set; }

        public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    }
}