using MassTransit;
using Polly;

namespace Product.Inventory.API.Services
{
    public class PollyMessagePublisher : IMessagePublisher
    {
        private readonly IAsyncPolicy _policy;
        private readonly IPublishEndpoint _publishEndpoint;

        public PollyMessagePublisher(IAsyncPolicy policy, IPublishEndpoint publishEndpoint)
        {
            _policy = policy;
            _publishEndpoint = publishEndpoint;
        }

        public Task PublishAsync<T>(T message, Guid? messageId = null) where T : class =>
            _policy.ExecuteAsync(ct =>
                _publishEndpoint.Publish(message, ctx =>
                {
                    if (messageId.HasValue) ctx.MessageId = messageId.Value;
                }, ct), CancellationToken.None);
    }
}