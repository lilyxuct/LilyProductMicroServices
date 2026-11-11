using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Product.Contracts.Events;
using Product.Contracts.Commands;
using Product.Order.API.Sagas;

namespace SagaUnitTest
{
    public class OrderSagaTests
    {
        [Fact]
        public async Task OrderPlaced_Should_CreateSaga_And_Publish_ReserveInventory()
        {
            await using var provider = new ServiceCollection()
                .AddMassTransitTestHarness(x =>
                {
                    x.AddSagaStateMachine<OrderStateMachine, OrderSagaState>()
                        .InMemoryRepository();
                })
                .BuildServiceProvider(true);

            var harness = provider.GetRequiredService<ITestHarness>();
            await harness.Start();
            try
            {
                var orderId = Guid.NewGuid();
                var productId = Guid.NewGuid();

                await harness.Bus.Publish(new OrderPlaced(orderId, productId, 2, 10m, "Placed"));

                Assert.True(await harness.Published.Any<ReserveInventory>());

                var sagaHarness = harness.GetSagaStateMachineHarness<OrderStateMachine, OrderSagaState>();
                var instance = sagaHarness.Created.ContainsInState(
                    orderId,
                    sagaHarness.StateMachine,
                    sagaHarness.StateMachine.AwaitingInventory);

                Assert.NotNull(instance);
            }
            finally
            {
                await harness.Stop();
            }
        }
    }

}
