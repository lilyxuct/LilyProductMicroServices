using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Product.Search.API.Consumers;
using Product.Search.API.Data;
using RabbitMQ.Client;
using System;
using Microsoft.EntityFrameworkCore;




namespace Product.Search.API.Messaging
{
    public static class MassTransitConfigurations
    {
        public static void AddMassTransitConfigurations(this IServiceCollection services, IConfiguration configuration)
        {
            services.Configure<RabbitMqOptions>(configuration.GetSection("RabbitMq"));

            // Register the idempotency filter for consumers
            services.AddScoped(typeof(IdempotencyFilter<>));

            // Register consumer DB (separate sqlite for consumer inbox state)
            services.AddDbContext<ConsumerDbContext>(options =>
                options.UseSqlite(configuration.GetConnectionString("ConsumerConnection") ?? "Data Source=consumer_db.sqlite"));

            services.AddMassTransit(x =>
            {
                x.AddConsumer<ProductCreatedConsumer>();
                x.AddConsumer<ProductDeletedConsumer>();
                x.AddConsumer<ProductUpdatedConsumer>();

                x.UsingRabbitMq((context, cfg) =>
                {
                    var rabbitMqOptions = context.GetRequiredService<IOptions<RabbitMqOptions>>().Value;
                    cfg.Host(rabbitMqOptions.Host, "/", h =>
                    {
                        h.Username(rabbitMqOptions.UserName);
                        h.Password(rabbitMqOptions.Password);
                    });

                    cfg.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(5))); // Retry 3 times with 5 seconds interval

                    // Use the centralized idempotency consume filter to atomically record MessageId
                    // and skip duplicate deliveries. The filter type is resolved from DI.
                    cfg.UseConsumeFilter(typeof(IdempotencyFilter<>), context);

                    cfg.ConfigureEndpoints(context);

                    // Explicit receive endpoints so we can enable the EF Inbox per endpoint
                    //cfg.ReceiveEndpoint("ProductCreated", e =>
                    //{
                    //    // configure the EF Inbox for this endpoint using the ConsumerDbContext
                    //    e.UseEntityFrameworkInbox<ConsumerDbContext>(inbox =>
                    //    {
                    //        // the DbContext is registered in DI, so this configures the EF provider.
                    //        // UseSqlite() selects the Sqlite provider for the inbox store (no connection string required here).
                    //        inbox.UseSqlite();
                    //    });

                    //    e.ConfigureConsumer<ProductCreatedConsumer>(context);
                    //});

                    //cfg.ReceiveEndpoint("ProductDeleted", e =>
                    //{
                    //    e.UseEntityFrameworkInbox<ConsumerDbContext>(inbox =>
                    //    {
                    //        inbox.UseSqlite();
                    //    });

                    //    e.ConfigureConsumer<ProductDeletedConsumer>(context);
                    //});

                    //cfg.ReceiveEndpoint("ProductUpdated", e =>
                    //{
                    //    e.UseEntityFrameworkInbox<ConsumerDbContext>(inbox =>
                    //    {
                    //        inbox.UseSqlite();
                    //    });

                    //    e.ConfigureConsumer<ProductUpdatedConsumer>(context);
                    //});
                });
            });
        }
    }
}