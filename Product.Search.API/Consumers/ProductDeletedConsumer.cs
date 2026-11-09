using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Product.Contracts.Events;
using Product.Search.API.Data;

namespace Product.Search.API.Consumers
{
    public class ProductDeletedConsumer : IConsumer<ProductDeleted>
    {
        private readonly SearchDbContext _db;
        readonly ILogger<ProductDeletedConsumer> _logger;

        public ProductDeletedConsumer(SearchDbContext db, ILogger<ProductDeletedConsumer> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task Consume(ConsumeContext<ProductDeleted> context)
        {
            var m = context.Message;

            var existing = await _db.Products.FirstOrDefaultAsync(x => x.Id == m.Id, context.CancellationToken);
            if (existing is not null)
            {
                _db.Products.Remove(existing);
                await _db.SaveChangesAsync(context.CancellationToken);
            }

            _logger.LogInformation("Indexed ProductDeleted {ProductId}", m.Id);
        }
    }
}
