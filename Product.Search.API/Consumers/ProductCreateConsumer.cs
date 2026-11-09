using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Product.Contracts.Events;
using Product.Search.API.Data;

namespace Product.Search.API.Consumers
{
    public class ProductCreatedConsumer : IConsumer<ProductCreated>
    {
        private readonly SearchDbContext _db;
        readonly ILogger<ProductCreatedConsumer> _logger;

        public ProductCreatedConsumer(SearchDbContext db, ILogger<ProductCreatedConsumer> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task Consume(ConsumeContext<ProductCreated> context)
        {
            var m = context.Message;

            var existing = await _db.Products.FirstOrDefaultAsync(x => x.Id == m.Id, context.CancellationToken);
            if (existing is null)
            {
                _db.Products.Add(new SearchProduct
                {
                    Id = m.Id,
                    Name = m.Name,
                    Description = m.Description,
                    Price = m.Price,
                    UpdatedAtUtc = DateTime.UtcNow
                });
            }
            else
            {
                existing.Name = m.Name;
                existing.Description = m.Description;
                existing.Price = m.Price;
                existing.UpdatedAtUtc = DateTime.UtcNow;
            }

            await _db.SaveChangesAsync(context.CancellationToken);
            _logger.LogInformation("Indexed ProductCreated {ProductId}", m.Id);
        }
    }
}