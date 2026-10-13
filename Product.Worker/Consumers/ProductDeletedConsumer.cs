using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using MassTransit;
using Product.Contracts.Events;

namespace Product.Worker.Consumers
{
    public class ProductDeletedConsumer : IConsumer<ProductDeleted>
    {
        readonly ILogger<ProductDeletedConsumer> _logger;

        public ProductDeletedConsumer(ILogger<ProductDeletedConsumer> logger)
        {
            _logger = logger;
        }

        public Task Consume(ConsumeContext<ProductDeleted> context)
        {
            var envelopeId = context.MessageId;
            if (!envelopeId.HasValue)
            {
                _logger.LogWarning("MessageId missing for ProductDeleted; dedupe cannot be guaranteed.");
            }

            var message = context.Message;
            _logger.LogInformation("Product deleted: {ProductId}", message.Id);
            // handle deletion...

            return Task.CompletedTask;
        }
    }
}
