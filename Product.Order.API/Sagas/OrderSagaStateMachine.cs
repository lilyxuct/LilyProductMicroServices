using MassTransit;
using Product.Contracts.Commands;
using Product.Contracts.Events;

namespace Product.Order.API.Sagas
{
    public class OrderStateMachine : MassTransitStateMachine<OrderSagaState>
    {
        public State AwaitingInventory { get; private set; } = null!;
        public State Completed { get; private set; } = null!;
        public State Rejected { get; private set; } = null!;

        public Event<OrderPlaced> OrderPlaced { get; private set; } = null!;
        public Event<InventoryReserved> InventoryReserved { get; private set; } = null!;
        public Event<InventoryRejected> InventoryRejected { get; private set; } = null!;

        public OrderStateMachine()
        {
            InstanceState(x => x.CurrentState);

            Event(() => OrderPlaced, x =>
            {
                x.CorrelateById(c => c.Message.Id);
                x.SelectId(c => c.Message.Id);
            });

            Event(() => InventoryReserved, x => x.CorrelateById(c => c.Message.OrderId));
            Event(() => InventoryRejected, x => x.CorrelateById(c => c.Message.OrderId));

            Initially(
                When(OrderPlaced)
                    .Then(c =>
                    {
                        c.Saga.OrderId = c.Message.Id;
                        c.Saga.ProductId = c.Message.ProductId;
                        c.Saga.Quantity = c.Message.Quantity;
                    })
                    .Publish(c => new ReserveInventory(c.Saga.OrderId, c.Saga.ProductId, c.Saga.Quantity))
                    .TransitionTo(AwaitingInventory));

            During(AwaitingInventory,
                When(InventoryReserved)
                    .Then(c => c.Saga.CompletedAtUtc = DateTime.UtcNow)
                    .TransitionTo(Completed)
                    .Finalize(),

                When(InventoryRejected)
                    .Then(c =>
                    {
                        c.Saga.FailureReason = c.Message.Reason;
                        c.Saga.CompletedAtUtc = DateTime.UtcNow;
                    })
                    .TransitionTo(Rejected)
                    .Finalize());

            SetCompletedWhenFinalized();
        }
    }
}