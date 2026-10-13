using Product.Worker;
using Product.Worker.Messaging;
using Product.Worker.Data;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddMassTransitConfigurations(builder.Configuration);
builder.Services.AddHostedService<Worker>();

var host = builder.Build();

// Ensure the consumer DB exists and the ConsumedMessages table is created
using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ConsumerDbContext>();
    db.Database.EnsureCreated();
}

host.Run();