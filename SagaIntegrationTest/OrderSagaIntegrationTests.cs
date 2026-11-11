using MassTransit;
using MassTransit.Testing;
using Microsoft.Extensions.DependencyInjection;
using Product.Contracts.Commands;
using Product.Contracts.Events;
using Product.Order.API.Sagas;
using SagaIntegrationTest.Consumers;
using SagaIntegrationTest.Infrastructure;

namespace SagaIntegrationTest;

public class OrderSagaIntegrationTests : IClassFixture<RabbitMqFixture>
{
    private readonly RabbitMqFixture _rabbit;

    public OrderSagaIntegrationTests(RabbitMqFixture rabbit)
    {
        _rabbit = rabbit;
    }

    [Fact]
    public async Task PlaceOrder_WhenStockAvailable_CompletesFlow()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(x =>
            {
                x.AddConsumer<ReserveInventoryTestConsumer>();

                x.AddSagaStateMachine<OrderStateMachine, OrderSagaState>()
                    .InMemoryRepository();

                x.UsingRabbitMq((context, cfg) =>
                {
                    cfg.Host(_rabbit.BrokerUri, h =>
                    {
                        h.Username(RabbitMqFixture.UserName);
                        h.Password(RabbitMqFixture.Password);
                    });

                    cfg.ConfigureEndpoints(context);
                });
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        try
        {
            var orderId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            await harness.Bus.Publish(new OrderPlaced(orderId, productId, 2, 12m, "Placed"));

            Assert.True(await harness.Consumed.Any<OrderPlaced>());
            Assert.True(await harness.Consumed.Any<ReserveInventory>());
            Assert.True(await harness.Consumed.Any<InventoryReserved>());
        }
        finally
        {
            await harness.Stop();
        }
    }

    [Fact]
    public async Task PlaceOrder_WhenStockInsufficient_GoesRejectedFlow()
    {
        await using var provider = new ServiceCollection()
            .AddMassTransitTestHarness(x =>
            {
                x.AddConsumer<ReserveInventoryTestConsumer>();

                x.AddSagaStateMachine<OrderStateMachine, OrderSagaState>()
                    .InMemoryRepository();

                x.UsingRabbitMq((context, cfg) =>
                {
                    cfg.Host(_rabbit.BrokerUri, h =>
                    {
                        h.Username(RabbitMqFixture.UserName);
                        h.Password(RabbitMqFixture.Password);
                    });

                    cfg.ConfigureEndpoints(context);
                });
            })
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        try
        {
            var orderId = Guid.NewGuid();
            var productId = Guid.NewGuid();

            await harness.Bus.Publish(new OrderPlaced(orderId, productId, 999, 12m, "Placed"));

            Assert.True(await harness.Consumed.Any<OrderPlaced>());
            Assert.True(await harness.Consumed.Any<ReserveInventory>());
            Assert.True(await harness.Consumed.Any<InventoryRejected>());
        }
        finally
        {
            await harness.Stop();
        }
    }
}