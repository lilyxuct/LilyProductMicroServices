using Microsoft.EntityFrameworkCore;
using Product.Payment.API.Models;

namespace Product.Payment.API.Data;

public class PaymentDbContext(DbContextOptions<PaymentDbContext> options) : DbContext(options)
{
    public DbSet<PaymentRecord> Payments => Set<PaymentRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<PaymentRecord>(b =>
        {
            b.HasKey(x => x.PaymentId);
            b.HasIndex(x => x.OrderId).IsUnique();
            b.Property(x => x.Amount).HasPrecision(18, 2);
            b.Property(x => x.Currency).HasMaxLength(8);
            b.Property(x => x.Status).HasMaxLength(32);
            b.Property(x => x.FailureReason).HasMaxLength(256);
        });
    }
}