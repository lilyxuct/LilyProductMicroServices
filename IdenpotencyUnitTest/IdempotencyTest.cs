using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MassTransit;
using MassTransit.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using Product.Search.API.Data;
using Product.Search.API.Consumers;
using Product.Search.API.Messaging;
using Product.Contracts.Events;


namespace IdenpotencyUnitTest
{
    public class IdempotencyTest
    {
        [Fact]
        public async Task DuplicateMessage_IsOnlyProcessedOnce()
        {
            // keep sqlite in-memory connection open for lifetime of test
            var connection = new SqliteConnection("DataSource=:memory:");
            connection.Open();

            var services = new ServiceCollection();
            services.AddDbContext<ConsumerDbContext>(b => b.UseSqlite(connection));
            services.AddScoped(typeof(IdempotencyFilter<>));

            services.AddMassTransitTestHarness(cfg =>
            {
                cfg.AddConsumer<ProductUpdatedConsumer>(); // your consumer
                cfg.AddPublishMessageScheduler();

                cfg.UsingInMemory((context, r) =>
                {
                    r.UseConsumeFilter(typeof(IdempotencyFilter<>), context);
                    r.ConfigureEndpoints(context);
                });
            });

            var provider = services.BuildServiceProvider(true);

            // Ensure DB created
            using (var scope = provider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<ConsumerDbContext>();
                db.Database.EnsureCreated();
            }

            var harness = provider.GetRequiredService<ITestHarness>();
            await harness.Start();
            try
            {
                var messageId = Guid.NewGuid();
                var msg = new ProductUpdated(Guid.NewGuid(), "TestProduct", "desc", 9.99m);

                // publish twice with same MessageId
                await harness.Bus.Publish(msg, ctx => ctx.MessageId = messageId);
                await harness.Bus.Publish(msg, ctx => ctx.MessageId = messageId);

                // allow time for processing
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
                Assert.True(await harness.Consumed.Any<ProductUpdated>(x => x.Context.MessageId == messageId, cts.Token));

                // Check consumer was invoked only once
                var consumerHarness = harness.GetConsumerHarness<ProductUpdatedConsumer>();
                Assert.Single(consumerHarness.Consumed.Select<ProductUpdated>());

                // Verify DB has single idempotency row
                using (var scope = provider.CreateScope())
                {
                    var db = scope.ServiceProvider.GetRequiredService<ConsumerDbContext>();
                    var consumedRows = db.ConsumedMessages.Where(cm => cm.MessageId == messageId).ToList();
                    Assert.Single(consumedRows);
                }
            }
            finally
            {
                await harness.Stop();
                connection.Close();
            }
        }
    }
}
