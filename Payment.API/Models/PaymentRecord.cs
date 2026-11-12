using System.ComponentModel.DataAnnotations;

namespace Product.Payment.API.Models;

public class PaymentRecord
{
    [Key]
    public Guid PaymentId { get; set; } = Guid.NewGuid();

    public Guid OrderId { get; set; }

    [MaxLength(8)]
    public string Currency { get; set; } = "USD";

    public decimal Amount { get; set; }

    [MaxLength(32)]
    public string Status { get; set; } = "Authorized"; // Authorized, Failed, Refunded

    [MaxLength(256)]
    public string? FailureReason { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}