using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Polly;
using Product.Order.API.Data;

using Product.Order.API.Messaging;
using Product.Order.API.Sagas;
using Product.Order.API.Services;
using Serilog;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Asp.Versioning;
using Asp.Versioning.ApiExplorer;


var builder = WebApplication.CreateBuilder(args);

var dbPath = Path.Combine(builder.Environment.ContentRootPath, "order_db.sqlite");
builder.Configuration["ConnectionStrings:DefaultConnection"] = $"Data Source={dbPath}";

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

builder.Services.AddControllers();

// after AddControllers()
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = new UrlSegmentApiVersionReader();
})
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});
builder.Services.AddDbContext<OrderDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Product.Order.API", Version = "v1" });
});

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
            onBreak: (ex, breakDelay) => logger.LogWarning(ex, "Circuit opened for {Delay}", breakDelay),
            onReset: () => logger.LogInformation("Circuit reset"),
            onHalfOpen: () => logger.LogInformation("Circuit half-open"));

    return Policy.WrapAsync(retryPolicy, circuitPolicy);
});

builder.Services.AddScoped<IMessagePublisher, PollyMessagePublisher>();
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));

builder.Services.AddMassTransit(x =>
{
    x.AddSagaStateMachine<OrderStateMachine, OrderSagaState>()
      .EntityFrameworkRepository(r =>
      {
          r.ExistingDbContext<OrderDbContext>();
          r.UseSqlite();
          r.ConcurrencyMode = ConcurrencyMode.Optimistic;
      });

    x.AddEntityFrameworkOutbox<OrderDbContext>(o =>
    {
        o.UseSqlite();
        o.UseBusOutbox();
    });

    x.AddConfigureEndpointsCallback((context, name, endpoint) =>
    {
        endpoint.UseMessageRetry(r => r.Interval(3, TimeSpan.FromSeconds(5)));
        endpoint.UseEntityFrameworkOutbox<OrderDbContext>(context);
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

// after builder creation (before builder.Build())
builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService(
        serviceName: "Product.Order.API",
        serviceVersion: typeof(Program).Assembly.GetName().Version?.ToString() ?? "1.0.0"))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddSource("MassTransit")
            .AddOtlpExporter(options =>
            {
                options.Endpoint = new Uri(
                    builder.Configuration["OpenTelemetry:Otlp:Endpoint"] ?? "http://localhost:4317");
            });
    });

// after other service registrations
builder.Services.AddHttpClient<IPaymentClient, PaymentApiClient>((sp, client) =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var baseUrl = configuration["PaymentApi:BaseUrl"] ?? "http://localhost:5180";
    client.BaseAddress = new Uri(baseUrl);
});

var app = builder.Build();

app.UseHttpsRedirection();
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Product.Order.API v1");
    c.RoutePrefix = string.Empty;
});

app.UseAuthorization();
app.MapControllers();

await app.RunAsync();