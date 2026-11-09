using Microsoft.EntityFrameworkCore;

namespace Product.Search.API.Data
{
    public class SearchDbContext : DbContext
    {
        public SearchDbContext(DbContextOptions<SearchDbContext> options) : base(options) { }

        public DbSet<SearchProduct> Products => Set<SearchProduct>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<SearchProduct>(b =>
            {
                b.HasKey(x => x.Id);
                b.Property(x => x.Name).HasMaxLength(200).IsRequired();
                b.Property(x => x.Description).HasMaxLength(2000).IsRequired();
                b.Property(x => x.Price).HasColumnType("TEXT");
                b.Property(x => x.UpdatedAtUtc).IsRequired();

                b.HasIndex(x => x.Name);
                b.HasIndex(x => x.Price);
            });
        }
    }
}