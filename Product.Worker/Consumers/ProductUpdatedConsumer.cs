using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using MassTransit;
using Product.Contracts.Events;
using Product.Worker.Services;

namespace Product.Worker.Consumers
{
    public class ProductUpdatedConsumer : IConsumer<ProductUpdated>
    {
        readonly ILogger<ProductUpdatedConsumer> _logger;
        readonly IProcessedMessageTracker _tracker;

        public ProductUpdatedConsumer(ILogger<ProductUpdatedConsumer> logger, IProcessedMessageTracker tracker)
        {
            _logger = logger;
            _tracker = tracker;
        }

        public Task Consume(ConsumeContext<ProductUpdated> context)
        {
            // at top of Consume method
            context.Headers.TryGetHeader("X-Message-Id", out var headerValue);
            _logger.LogInformation("Received ProductUpdated. EnvelopeMessageId={EnvelopeId}, HeaderXMessageId={HeaderValue}, ProductId={ProductId}",
                context.MessageId, headerValue, context.Message.Id);

            var envelopeId = context.MessageId;
            if (!envelopeId.HasValue)
            {
                _logger.LogWarning("MessageId missing for ProductUpdated; dedupe cannot be guaranteed. ProductId: {ProductId}", context.Message.Id);
            }
            else
            {
                var id = envelopeId.Value;
                if (!_tracker.TryMarkProcessed(id))
                {
                    _logger.LogInformation("Duplicate message detected. MessageId {MessageId} for Product {ProductId} - skipping processing.", id, context.Message.Id);
                    return Task.CompletedTask;
                }
            }

            var message = context.Message;
            _logger.LogInformation("Product updated: {ProductId} (MessageId: {MessageId})", message.Id, envelopeId);
            // handle update...

            return Task.CompletedTask;
        }
    }
}