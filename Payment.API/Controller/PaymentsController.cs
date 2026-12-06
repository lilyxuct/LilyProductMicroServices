using Asp.Versioning;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Product.Payment.API.Data;
using Product.Payment.API.Models;
using Microsoft.AspNetCore.Authorization;

namespace Product.Payment.API.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
public class PaymentsController(PaymentDbContext db, ILogger<PaymentsController> logger) : ControllerBase
{
    public record AuthorizePaymentRequest(Guid OrderId, decimal Amount, string Currency = "USD");
    public record RefundPaymentRequest(Guid OrderId, string? Reason);
    public record PaymentResponse(Guid PaymentId, Guid OrderId, decimal Amount, string Currency, string Status, string? FailureReason);

    [HttpPost("authorize")]
    [Authorize(Policy = "AuthorizePayments")]
    public async Task<ActionResult<PaymentResponse>> Authorize([FromBody] AuthorizePaymentRequest request, CancellationToken ct)
    {
        logger.LogInformation("Authorize request received. OrderId={OrderId}, Amount={Amount}, Currency={Currency}",
            request.OrderId, request.Amount, request.Currency);

        if (request.Amount <= 0)
        {
            logger.LogWarning("Authorize rejected: invalid amount. OrderId={OrderId}, Amount={Amount}",
                request.OrderId, request.Amount);
            return BadRequest("Amount must be greater than zero.");
        }

        var existing = await db.Payments.FirstOrDefaultAsync(x => x.OrderId == request.OrderId, ct);
        if (existing is not null)
        {
            logger.LogInformation("Authorize idempotent hit. Existing payment found for OrderId={OrderId}, Status={Status}",
                request.OrderId, existing.Status);

            return Ok(new PaymentResponse(
                existing.PaymentId, existing.OrderId, existing.Amount, existing.Currency, existing.Status, existing.FailureReason));
        }

        var isRejected = request.Amount > 10000m;

        var payment = new PaymentRecord
        {
            OrderId = request.OrderId,
            Amount = request.Amount,
            Currency = request.Currency.ToUpperInvariant(),
            Status = isRejected ? "Failed" : "Authorized",
            FailureReason = isRejected ? "Amount exceeds pseudo gateway threshold." : null,
            UpdatedAtUtc = DateTime.UtcNow
        };

        db.Payments.Add(payment);
        await db.SaveChangesAsync(ct);

        logger.LogInformation("Authorize completed. OrderId={OrderId}, PaymentId={PaymentId}, Status={Status}",
            payment.OrderId, payment.PaymentId, payment.Status);

        return Ok(new PaymentResponse(
            payment.PaymentId, payment.OrderId, payment.Amount, payment.Currency, payment.Status, payment.FailureReason));
    }

    [HttpPost("refund")]
    [Authorize(Policy = "PaymentAccessNotConfigured")]
    public async Task<ActionResult<PaymentResponse>> Refund([FromBody] RefundPaymentRequest request, CancellationToken ct)
    {
        logger.LogInformation("Refund request received. OrderId={OrderId}", request.OrderId);

        var payment = await db.Payments.FirstOrDefaultAsync(x => x.OrderId == request.OrderId, ct);
        if (payment is null)
        {
            logger.LogWarning("Refund failed: payment not found. OrderId={OrderId}", request.OrderId);
            return NotFound("Payment not found.");
        }

        if (payment.Status != "Authorized")
        {
            logger.LogWarning("Refund rejected: invalid status. OrderId={OrderId}, CurrentStatus={Status}",
                request.OrderId, payment.Status);
            return BadRequest($"Cannot refund payment in '{payment.Status}' status.");
        }

        payment.Status = "Refunded";
        payment.FailureReason = request.Reason;
        payment.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);

        logger.LogInformation("Refund completed. OrderId={OrderId}, PaymentId={PaymentId}",
            payment.OrderId, payment.PaymentId);

        return Ok(new PaymentResponse(
            payment.PaymentId, payment.OrderId, payment.Amount, payment.Currency, payment.Status, payment.FailureReason));
    }

    [HttpGet("order/{orderId:guid}")]
    [Authorize(Policy = "PaymentAccessNotConfigured")]
    public async Task<ActionResult<PaymentResponse>> GetByOrderId(Guid orderId, CancellationToken ct)
    {
        logger.LogInformation("Get payment by order. OrderId={OrderId}", orderId);

        var payment = await db.Payments.AsNoTracking().FirstOrDefaultAsync(x => x.OrderId == orderId, ct);
        if (payment is null)
        {
            logger.LogWarning("Payment not found for OrderId={OrderId}", orderId);
            return NotFound();
        }

        return Ok(new PaymentResponse(
            payment.PaymentId, payment.OrderId, payment.Amount, payment.Currency, payment.Status, payment.FailureReason));
    }
}