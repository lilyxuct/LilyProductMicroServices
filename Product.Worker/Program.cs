using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Product.Worker;
using Product.Worker.Data;
using Product.Worker.Messaging;
using Product.Worker.Services;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

// Configure Serilog from configuration
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

// Add Serilog to the logging providers for the HostApplicationBuilder
builder.Logging.ClearProviders();
builder.Logging.AddSerilog(Log.Logger, dispose: true);


builder.Services.AddMassTransitConfigurations(builder.Configuration);

builder.Services.AddSingleton<IProcessedMessageTracker, InMemoryProcessedMessageTracker>();
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

try
{
    // Ensure the consumer DB exists and the ConsumedMessages table is created
    using (var scope = host.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<ConsumerDbContext>();
        db.Database.EnsureCreated();
    }

    Log.Information("Worker starting");
    host.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Worker terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}