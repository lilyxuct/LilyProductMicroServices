// PollyMessagePublisher.cs
using System;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using Polly;
using Product.API.Services;
using Microsoft.Extensions.Logging;

public class PollyMessagePublisher : IMessagePublisher
{
    private readonly IAsyncPolicy _policy;
    private readonly IBus _bus;
    private readonly ILogger<PollyMessagePublisher> _logger;

    public PollyMessagePublisher(IAsyncPolicy policy, IBus bus, ILogger<PollyMessagePublisher> logger)
    {
        _policy = policy ?? throw new ArgumentNullException(nameof(policy));
        _bus = bus;
        _logger = logger;
    }

    public async Task PublishAsync<T>(T message, Guid? messageId = null) where T : class
    {
        if (message == null) throw new ArgumentNullException(nameof(message));

        if (messageId.HasValue)
        {
            _logger?.LogInformation("Publishing message {MessageType} with MessageId {MessageId}", typeof(T).FullName, messageId);
        }

        await _policy.ExecuteAsync(async ct =>
        {
            await _bus.Publish(message, publishContext =>
            {
                if (messageId.HasValue)
                    publishContext.MessageId = messageId.Value;
            }, ct);
        }, CancellationToken.None);
    }
}