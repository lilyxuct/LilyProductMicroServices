using MassTransit;
using Microsoft.EntityFrameworkCore;
using Product.Order.API.Models;

namespace Product.Order.API.Data
{
    public class OrderDbContext : DbContext
    {
        public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options) { }

        public DbSet<OrderModel> Orders => Set<OrderModel>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.AddOutboxMessageEntity();
            modelBuilder.AddOutboxStateEntity();
            modelBuilder.AddInboxStateEntity();

            modelBuilder.Entity<OrderModel>(b =>
            {
                b.HasKey(x => x.Id);
                b.Property(x => x.Status).HasMaxLength(30).IsRequired();
                b.HasIndex(x => x.ProductId);
            });
        }
    }
}
