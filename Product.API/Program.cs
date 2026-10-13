using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Product.API.Data;
using Product.API.Messaging;
using Swashbuckle.AspNetCore;
using Microsoft.Extensions.Logging;



var builder = WebApplication.CreateBuilder(args);


// Logging: console + filter for MassTransit
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.SetMinimumLevel(LogLevel.Information);
// enable more detailed MassTransit logs
builder.Logging.AddFilter("MassTransit", LogLevel.Debug);
// optional: EF Core command logging
builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Information);


// Add services to the container.

builder.Services.AddControllers();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Product.API", Version = "v1" });
});

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));

//RabbitMQ Configuration
builder.Services.AddMassTransit(x =>
{
  x.AddEntityFrameworkOutbox<AppDbContext>(o =>
  {
      o.UseSqlite();
      o.UseBusOutbox();
  });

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

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
//{
//    app.MapOpenApi();
//}

app.UseHttpsRedirection();

app.UseSwagger();
app.UseSwaggerUI(c =>
{
    // explicit endpoint that matches the registered doc name above
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Product.API v1");
    c.RoutePrefix = string.Empty; // serve at "/"
});
app.UseAuthorization();

app.MapControllers();

app.Run();
