using MassTransit;
using Microsoft.EntityFrameworkCore;
using Product.Inventory.API.Models;

namespace Product.Inventory.API.Data
{
    public class InventoryDbContext : DbContext
    {
        public InventoryDbContext(DbContextOptions<InventoryDbContext> options) : base(options) { }

        public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.AddOutboxMessageEntity();
            modelBuilder.AddOutboxStateEntity();
            modelBuilder.AddInboxStateEntity();

            modelBuilder.Entity<InventoryItem>(b =>
            {
                b.HasKey(x => x.ProductId);
            });
        }
    }
}