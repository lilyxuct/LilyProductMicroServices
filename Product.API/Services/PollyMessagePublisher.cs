using MassTransit;
using Microsoft.Extensions.Logging;
using Polly;
using Product.API.Services;
using System;
using System.Threading;
using System.Threading.Tasks;

public class PollyMessagePublisher : IMessagePublisher
{
    private readonly IAsyncPolicy _policy;
    private readonly IPublishEndpoint _publishEndpoint;
    private readonly ILogger<PollyMessagePublisher> _logger;

    public PollyMessagePublisher(IAsyncPolicy policy, IPublishEndpoint publishEndpoint, ILogger<PollyMessagePublisher> logger)
    {
        _policy = policy ?? throw new ArgumentNullException(nameof(policy));
        _publishEndpoint = publishEndpoint;
        _logger = logger;
    }

    public async Task PublishAsync<T>(T message, Guid? messageId = null) where T : class
    {
        if (message == null) throw new ArgumentNullException(nameof(message));

        await _policy.ExecuteAsync(async ct =>
        {
            await _publishEndpoint.Publish(message, publishContext =>
            {
                if (messageId.HasValue)
                    publishContext.MessageId = messageId.Value;
            }, ct);
        }, CancellationToken.None);

        _logger.LogInformation("Published {MessageType}", typeof(T).FullName);
    }
}