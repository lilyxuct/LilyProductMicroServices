using MassTransit;
using Microsoft.EntityFrameworkCore;
using Product.Contracts.Events;
using Product.Inventory.API.Data;
using Product.Inventory.API.Services;

namespace Product.Inventory.API.Consumers
{
    public class OrderPlacedConsumer(InventoryDbContext db, IMessagePublisher publisher) : IConsumer<OrderPlaced>
    {
        public async Task Consume(ConsumeContext<OrderPlaced> context)
        {
            var m = context.Message;
            var item = await db.InventoryItems.FirstOrDefaultAsync(x => x.ProductId == m.ProductId, context.CancellationToken);

            if (item is null || item.OnHand - item.Reserved < m.Quantity)
            {
                await publisher.PublishAsync(new InventoryRejected(m.Id, m.ProductId, m.Quantity, "Insufficient stock"), context.MessageId);
                return;
            }

            item.Reserved += m.Quantity;
            item.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync(context.CancellationToken);

            await publisher.PublishAsync(new InventoryReserved(m.Id, m.ProductId, m.Quantity), context.MessageId);
        }
    }
}