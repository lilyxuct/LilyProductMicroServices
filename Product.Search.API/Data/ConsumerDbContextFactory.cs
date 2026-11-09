using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Product.Search.API.Data
{
    public class ConsumerDbContextFactory : IDesignTimeDbContextFactory<ConsumerDbContext>
    {
        public ConsumerDbContext CreateDbContext(string[] args)
        {
            var builder = new DbContextOptionsBuilder<ConsumerDbContext>();

            // Use the same connection string you configured for the worker
            // Adjust path if you want the DB stored elsewhere
            builder.UseSqlite("Data Source=consumer_db.sqlite");

            return new ConsumerDbContext(builder.Options);
        }
    }
}