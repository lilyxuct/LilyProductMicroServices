using System.Net.Http.Json;

namespace Product.Order.API.Services;

public class PaymentApiClient(HttpClient httpClient) : IPaymentClient
{
    private sealed record AuthorizePaymentRequest(Guid OrderId, decimal Amount, string Currency);
    private sealed record PaymentResponse(Guid PaymentId, Guid OrderId, decimal Amount, string Currency, string Status, string? FailureReason);

    public async Task<AuthorizePaymentResult> AuthorizeAsync(Guid orderId, decimal amount, string currency, CancellationToken cancellationToken)
    {
        var request = new AuthorizePaymentRequest(orderId, amount, currency);

        var response = await httpClient.PostAsJsonAsync("api/v1/payments/authorize", request, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return new AuthorizePaymentResult(false, "Failed", $"Payment API HTTP {(int)response.StatusCode}");

        var body = await response.Content.ReadFromJsonAsync<PaymentResponse>(cancellationToken: cancellationToken);
        if (body is null)
            return new AuthorizePaymentResult(false, "Failed", "Empty response from Payment API.");

        var success = string.Equals(body.Status, "Authorized", StringComparison.OrdinalIgnoreCase);
        return new AuthorizePaymentResult(success, body.Status, body.FailureReason);
    }
}