namespace Product.Order.API.Services;

public interface IPaymentClient
{
    Task<AuthorizePaymentResult> AuthorizeAsync(Guid orderId, decimal amount, string currency, CancellationToken cancellationToken);
}

public sealed record AuthorizePaymentResult(bool Success, string Status, string? Reason);