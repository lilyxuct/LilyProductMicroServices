using MassTransit;
using MassTransit.EntityFrameworkCoreIntegration;
using Microsoft.EntityFrameworkCore;


namespace Product.Search.API.Data
{
    public class ConsumerDbContext : DbContext
    {
        public ConsumerDbContext(DbContextOptions<ConsumerDbContext> options) : base(options) { }
        public DbSet<ConsumedMessage> ConsumedMessages { get; set; } = null!;


        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            // ConsumedMessages acts as a simple inbox/dedup table.
            modelBuilder.Entity<ConsumedMessage>(b =>       
            {
                b.HasKey(x => x.MessageId);
                b.Property(x => x.CreatedAt).IsRequired();
                b.Property(x => x.MessageType).HasMaxLength(200);
            });
        }
    }
}
