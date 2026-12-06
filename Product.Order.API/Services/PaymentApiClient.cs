using System.Net.Http.Headers;
using System.Net.Http.Json;
using Azure.Core;

namespace Product.Order.API.Services;

public class PaymentApiClient(
    HttpClient httpClient,
    TokenCredential credential,
    IConfiguration configuration) : IPaymentClient
{
    private sealed record AuthorizePaymentRequest(
        Guid OrderId, decimal Amount, string Currency);

    private sealed record PaymentResponse(
        Guid PaymentId, Guid OrderId, decimal Amount,
        string Currency, string Status, string? FailureReason);

    public async Task<AuthorizePaymentResult> AuthorizeAsync(
        Guid orderId,
        decimal amount,
        string currency,
        CancellationToken cancellationToken)
    {
        var scope = configuration["PaymentApi:Scope"]
            ?? throw new InvalidOperationException("PaymentApi:Scope is required.");

        var token = await credential.GetTokenAsync(
            new TokenRequestContext(new[] { scope }),
            cancellationToken);

        using var request = new HttpRequestMessage(
            HttpMethod.Post, "api/v1/payments/authorize");

        request.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", token.Token);

        request.Content = JsonContent.Create(
            new AuthorizePaymentRequest(orderId, amount, currency));

        using var response = await httpClient.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            return new AuthorizePaymentResult(
                false, "Failed", $"Payment API HTTP {(int)response.StatusCode}");
        }

        var body = await response.Content.ReadFromJsonAsync<PaymentResponse>(
            cancellationToken: cancellationToken);

        if (body is null)
            return new AuthorizePaymentResult(false, "Failed", "Empty response from Payment API.");

        var success = string.Equals(
            body.Status, "Authorized", StringComparison.OrdinalIgnoreCase);

        return new AuthorizePaymentResult(success, body.Status, body.FailureReason);
    }
}