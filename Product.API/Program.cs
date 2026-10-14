using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Polly;
using Product.API.Data;
using Product.API.Messaging;
using Product.API.Services;
using Serilog;
using Serilog.Core;
using Swashbuckle.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// resolve DB file relative to the app content root (project folder in dev)
var dbPath = Path.Combine(builder.Environment.ContentRootPath, "db.sqlite");
builder.Configuration["ConnectionStrings:DefaultConnection"] = $"Data Source={dbPath}";

// Configure Serilog from configuration
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

// Add services to the container.
builder.Services.AddControllers();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Product.API", Version = "v1" });
});


// after you create retryPolicy
// after you create retryPolicy
var retryPolicy = Policy.Handle<Exception>()
    .WaitAndRetryAsync(new[] { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2) });

builder.Services.AddSingleton<Polly.IAsyncPolicy>(sp =>
{
    var logger = sp.GetRequiredService<ILogger<Program>>();

    var retryPolicy = Policy
        .Handle<Exception>()
        .WaitAndRetryAsync(new[] { TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(2) });

    var circuitPolicy = Policy
        .Handle<Exception>()
        .CircuitBreakerAsync(
            exceptionsAllowedBeforeBreaking: 2,
            durationOfBreak: TimeSpan.FromSeconds(30),
            // Use void-returning callbacks (no Task return) to match the selected overload
            onBreak: (ex, breakDelay) =>
            {
                logger.LogWarning(ex, "Circuit opened for {Delay}", breakDelay);
            },
            onReset: () =>
            {
                logger.LogInformation("Circuit reset");
            },
            onHalfOpen: () =>
            {
                logger.LogInformation("Circuit half-open");
            });

    return Policy.WrapAsync(retryPolicy, circuitPolicy);
});
builder.Services.AddScoped<IMessagePublisher, PollyMessagePublisher>();

builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));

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

builder.Services.AddOpenApi();

var app = builder.Build();


// resolve bus and policy
var logger = app.Services.GetRequiredService<ILogger<Program>>();
var busControl = app.Services.GetRequiredService<IBusControl>();
var policy = app.Services.GetRequiredService<IAsyncPolicy>();

// Start MassTransit under the policy so connection/start exceptions are observed
try
{
    // pass a cancellation token if you have one
    await policy.ExecuteAsync(async ct =>
    {
        logger.LogInformation("Starting bus under circuit policy...");
        await busControl.StartAsync(ct);
        logger.LogInformation("Bus started.");
    }, CancellationToken.None);
}
catch (Exception ex)
{
    // Final failure after policy (circuit may open) — log and decide whether to exit or continue
    logger.LogError(ex, "Bus failed to start under circuit policy.");
    // Optionally: Environment.Exit(1) or let host continue (depends on your flow)
}

// continue with app lifetime
await app.RunAsync();

try
{
    Log.Information("Starting web host");

    app.UseHttpsRedirection();

    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Product.API v1");
        c.RoutePrefix = string.Empty;
    });

    app.UseAuthorization();

    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Host terminated unexpectedly");
}
finally
{
    Log.CloseAndFlush();
}