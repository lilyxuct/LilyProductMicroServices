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
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Identity.Web;
using Azure.Core;
using Azure.Identity;
using OpenTelemetry.Metrics;
using Serilog.Sinks.OpenTelemetry;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApi(
        builder.Configuration.GetSection("AzureAd"));

builder.Services.AddAuthorization();

var dbPath = Path.Combine(builder.Environment.ContentRootPath, "order_db.sqlite");
builder.Configuration["ConnectionStrings:DefaultConnection"] = $"Data Source={dbPath}";

var otlpEndpoint = builder.Configuration["OpenTelemetry:Otlp:Endpoint"]
    ?? "http://localhost:4317";

var serviceVersion = typeof(Program).Assembly.GetName().Version?.ToString()
    ?? "1.0.0";

Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.OpenTelemetry(options =>
    {
        options.Endpoint = otlpEndpoint;
        options.Protocol = OtlpProtocol.Grpc;
        options.ResourceAttributes = new Dictionary<string, object>
        {
            ["service.name"] = "Product.Order.API",
            ["service.version"] = serviceVersion
        };
        options.OnBeginSuppressInstrumentation =
            OpenTelemetry.SuppressInstrumentationScope.Begin;
    })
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
        serviceVersion: serviceVersion))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddSource("MassTransit")
        .AddOtlpExporter(options =>
        {
            options.Endpoint = new Uri(otlpEndpoint);
        }))
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddOtlpExporter(options =>
        {
            options.Endpoint = new Uri(otlpEndpoint);
        }));

// after other service registrations
builder.Services.AddHttpClient<IPaymentClient, PaymentApiClient>((sp, client) =>
{
    var configuration = sp.GetRequiredService<IConfiguration>();
    var baseUrl = configuration["PaymentApi:BaseUrl"] ?? "http://localhost:5180";
    client.BaseAddress = new Uri(baseUrl);
});

builder.Services.AddSingleton<TokenCredential>(services =>
{
    var environment = services.GetRequiredService<IHostEnvironment>();
    var configuration = services.GetRequiredService<IConfiguration>();

    if (environment.IsDevelopment())
    {
        var tenantId = configuration["PaymentIdentity:TenantId"]
            ?? throw new InvalidOperationException("PaymentIdentity:TenantId is required.");

        var clientId = configuration["PaymentIdentity:ClientId"]
            ?? throw new InvalidOperationException("PaymentIdentity:ClientId is required.");

        var clientSecret = configuration["PaymentIdentity:ClientSecret"]
            ?? throw new InvalidOperationException("PaymentIdentity:ClientSecret is required.");

        return new ClientSecretCredential(tenantId, clientId, clientSecret);
    }

    return new ManagedIdentityCredential();
});

var app = builder.Build();

app.UseHttpsRedirection();
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Product.Order.API v1");
    c.RoutePrefix = string.Empty;
});

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await app.RunAsync();