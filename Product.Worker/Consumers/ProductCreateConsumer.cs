using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MassTransit;
using Product.Contracts.Events;
using Product.Worker.Data;

namespace Product.Worker.Consumers
{
    public class ProductCreatedConsumer : IConsumer<ProductCreated>
    {
        readonly ILogger<ProductCreatedConsumer> _logger;
        readonly ConsumerDbContext _db;

        public ProductCreatedConsumer(ILogger<ProductCreatedConsumer> logger, ConsumerDbContext db)
        {
            _logger = logger;
            _db = db;
        }

        public async Task Consume(ConsumeContext<ProductCreated> context)
        {
            var envelopeId = context.MessageId ?? Guid.Empty;
            _logger.LogDebug("Consume started. MessageId={MessageId}, MessageType={MessageType}", envelopeId, nameof(ProductCreated));

            if (envelopeId == Guid.Empty)
            {
                _logger.LogWarning("MessageId is empty for message; using new Guid (dedup may not work as intended).");
                envelopeId = Guid.NewGuid();
            }

            var consumed = new ConsumedMessage
            {
                MessageId = envelopeId,
                CreatedAt = DateTime.UtcNow,
                MessageType = nameof(ProductCreated)
            };

            try
            {
                _db.ConsumedMessages.Add(consumed);
                _logger.LogDebug("Attempting SaveChanges for MessageId={MessageId}", envelopeId);
                await _db.SaveChangesAsync(context.CancellationToken);
                _logger.LogInformation("Saved ConsumedMessage {MessageId}", envelopeId);
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogInformation(dbEx, "Duplicate or DB update error for MessageId={MessageId} - skipping", envelopeId);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error inserting ConsumedMessage for MessageId={MessageId}", envelopeId);
                throw; // rethrow so MassTransit will handle/retry if needed
            }

            var message = context.Message;
            _logger.LogInformation("Product created: {ProductId}, Name: {ProductName}", message.Id, message.Name);
            // real processing...
        }
    }
}