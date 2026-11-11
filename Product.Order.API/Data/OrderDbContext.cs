using MassTransit;
using Microsoft.EntityFrameworkCore;
using Product.Order.API.Models;
using Product.Order.API.Sagas;

namespace Product.Order.API.Data
{
    public class OrderDbContext : DbContext
    {
        public OrderDbContext(DbContextOptions<OrderDbContext> options) : base(options) { }

        public DbSet<OrderModel> Orders => Set<OrderModel>();
        public DbSet<OrderSagaState> OrderSagaStates => Set<OrderSagaState>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.AddOutboxMessageEntity();
            modelBuilder.AddOutboxStateEntity();
            modelBuilder.AddInboxStateEntity();

            modelBuilder.Entity<OrderSagaState>(entity =>
            {
                entity.ToTable("OrderSagaStates");
                entity.HasKey(x => x.CorrelationId);
                entity.Property(x => x.CurrentState).HasMaxLength(64);
                entity.Property(x => x.FailureReason).HasMaxLength(256);
                entity.HasIndex(x => x.OrderId).IsUnique();
            });
        }
    }
}