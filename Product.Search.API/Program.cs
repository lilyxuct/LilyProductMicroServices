using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Product.Search.API.Data;
using Product.Search.API.Messaging;
using Serilog;
using Asp.Versioning;
using Asp.Versioning.ApiExplorer;

var builder = WebApplication.CreateBuilder(args);

// SQLite file path for search read model
var searchDbPath = Path.Combine(builder.Environment.ContentRootPath, "search_db.sqlite");
builder.Configuration["ConnectionStrings:SearchConnection"] = $"Data Source={searchDbPath}";

// Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .CreateLogger();

builder.Host.UseSerilog();

// MVC + Swagger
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
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Search read-model DB
builder.Services.AddDbContext<SearchDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("SearchConnection")));

// Durable idempotency store (separate sqlite file)
var idempotencyDbPath = Path.Combine(builder.Environment.ContentRootPath, "consumer_db.sqlite");
builder.Configuration["ConnectionStrings:DefaultConnection"] ??= $"Data Source={idempotencyDbPath}";

builder.Services.AddDbContext<ConsumerDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped(typeof(IdempotencyFilter<>));

// RabbitMQ config
builder.Services.Configure<RabbitMqOptions>(builder.Configuration.GetSection("RabbitMq"));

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

        cfg.UseConsumeFilter(typeof(IdempotencyFilter<>), context);

        cfg.ConfigureEndpoints(context);
    });
});

var app = builder.Build();

// Create/migrate search DB on startup
//using (var scope = app.Services.CreateScope())
//{
//    var db = scope.ServiceProvider.GetRequiredService<SearchDbContext>();
//    await db.Database.MigrateAsync();
//}

app.UseSwagger();
app.UseSwaggerUI();

app.UseHttpsRedirection();
app.MapControllers();

await app.RunAsync();