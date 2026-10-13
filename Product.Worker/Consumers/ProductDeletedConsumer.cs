using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MassTransit;
using Product.Contracts.Events;
using Product.Worker.Data;

namespace Product.Worker.Consumers
{
    public class ProductDeletedConsumer : IConsumer<ProductDeleted>
    {
        readonly ILogger<ProductDeletedConsumer> _logger;
        readonly ConsumerDbContext _db;

        public ProductDeletedConsumer(ILogger<ProductDeletedConsumer> logger, ConsumerDbContext db)
        {
            _logger = logger;
            _db = db;
        }

        public async Task Consume(ConsumeContext<ProductDeleted> context)
        {
            var envelopeId = context.MessageId ?? Guid.NewGuid();

            var consumed = new ConsumedMessage
            {
                MessageId = envelopeId,
                CreatedAt = DateTime.UtcNow,
                MessageType = nameof(ProductDeleted)
            };

            try
            {
                _db.ConsumedMessages.Add(consumed);
                await _db.SaveChangesAsync(context.CancellationToken);
            }
            catch (DbUpdateException)
            {
                _logger.LogInformation("Duplicate message {MessageId} detected - skipping processing.", envelopeId);
                return;
            }

            var message = context.Message;
            _logger.LogInformation("Product deleted: {ProductId}", message.Id);
            // handle deletion...
        }
    }
}