using MassTransit;
using Polly;

namespace Product.Order.API.Services
{
    public class PollyMessagePublisher : IMessagePublisher
    {
        private readonly IAsyncPolicy _policy;
        private readonly IPublishEndpoint _publishEndpoint;
        private readonly ILogger<PollyMessagePublisher> _logger;

        public PollyMessagePublisher(
            IAsyncPolicy policy,
            IPublishEndpoint publishEndpoint,
            ILogger<PollyMessagePublisher> logger)
        {
            _policy = policy;
            _publishEndpoint = publishEndpoint;
            _logger = logger;
        }

        public async Task PublishAsync<T>(T message, Guid? messageId = null) where T : class
        {
            await _policy.ExecuteAsync(async ct =>
            {
                await _publishEndpoint.Publish(message, publishContext =>
                {
                    if (messageId.HasValue)
                        publishContext.MessageId = messageId.Value;
                }, ct);
            }, CancellationToken.None);

            _logger.LogInformation("Published {MessageType}", typeof(T).Name);
        }
    }
}