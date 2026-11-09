using MassTransit;
using Microsoft.Extensions.Options;
using Product.Worker;
using Product.Worker.Messaging;
using Serilog;
using Product.Worker.Services;

var builder = Host.CreateApplicationBuilder(args);

// Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Services.AddSerilog((services, loggerConfiguration) =>
{
    loggerConfiguration
        .ReadFrom.Configuration(builder.Configuration)
        .ReadFrom.Services(services)
        .Enrich.FromLogContext();
});

// Worker
builder.Services.AddHostedService<Worker>();

builder.Services.AddSingleton<IProcessedMessageTracker, InMemoryProcessedMessageTracker>();

// RabbitMQ options
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));

// MassTransit (no API DbContext / outbox dependencies here)
builder.Services.AddMassTransit(x =>
{
    x.AddConsumers(typeof(Program).Assembly);

    x.UsingRabbitMq((context, cfg) =>
    {
        var rabbitMqOptions = context.GetRequiredService<IOptions<RabbitMqOptions>>().Value;

        cfg.Host(rabbitMqOptions.Host, "/", h =>
        {
            h.Username(rabbitMqOptions.UserName);
            h.Password(rabbitMqOptions.Password);
        });

        cfg.ConfigureEndpoints(context);
    });
});

var host = builder.Build();

try
{
    Log.Information("Starting Product.Worker");
    await host.RunAsync();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Product.Worker terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}