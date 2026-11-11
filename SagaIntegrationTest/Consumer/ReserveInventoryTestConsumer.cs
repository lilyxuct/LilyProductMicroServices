using MassTransit;
using Product.Contracts.Commands;
using Product.Contracts.Events;

namespace SagaIntegrationTest.Consumers;

public class ReserveInventoryTestConsumer : IConsumer<ReserveInventory>
{
    public Task Consume(ConsumeContext<ReserveInventory> context)
    {
        if (context.Message.Quantity <= 10)
        {
            return context.Publish(new InventoryReserved(
                context.Message.OrderId,
                context.Message.ProductId,
                context.Message.Quantity));
        }

        return context.Publish(new InventoryRejected(
            context.Message.OrderId,
            context.Message.ProductId,
            context.Message.Quantity,
            "Insufficient stock"));
    }
}