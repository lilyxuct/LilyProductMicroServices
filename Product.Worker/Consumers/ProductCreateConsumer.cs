using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using MassTransit;
using Product.Contracts.Events;

namespace Product.Worker.Consumers
{
    public class ProductCreatedConsumer : IConsumer<ProductCreated>
    {
        readonly ILogger<ProductCreatedConsumer> _logger;

        public ProductCreatedConsumer(ILogger<ProductCreatedConsumer> logger)
        {
            _logger = logger;
        }

        public Task Consume(ConsumeContext<ProductCreated> context)
        {
            var envelopeId = context.MessageId;
            _logger.LogDebug("Consume started. MessageId={MessageId}, MessageType={MessageType}", envelopeId, nameof(ProductCreated));

            if (!envelopeId.HasValue)
            {
                _logger.LogWarning("MessageId is empty for message; dedupe cannot be guaranteed.");
            }

            var message = context.Message;
            _logger.LogInformation("Product created: {ProductId}, Name: {ProductName}", message.Id, message.Name);
            // real processing...

            return Task.CompletedTask;
        }
    }
}