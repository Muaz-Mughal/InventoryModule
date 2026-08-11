using InventoryModule.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryModule.Web.Data;

public class InventoryDbContext : DbContext
{
    public InventoryDbContext(DbContextOptions<InventoryDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();

    public DbSet<StockMovement> StockMovements => Set<StockMovement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Product>(entity =>
        {
            // SKU must be unique - enforced at the DB level as the source
            // of truth, in addition to the friendly pre-check in the
            // service layer (see ProductService.CreateAsync).
            entity.HasIndex(p => p.Sku).IsUnique();
            entity.Property(p => p.Sku).IsRequired();
            entity.Property(p => p.Name).IsRequired();
        });

        modelBuilder.Entity<StockMovement>(entity =>
        {
            entity.HasOne(m => m.Product)
                  .WithMany(p => p.StockMovements)
                  .HasForeignKey(m => m.ProductId)
                  .OnDelete(DeleteBehavior.Restrict); // never cascade-delete the audit trail

            entity.HasIndex(m => m.ProductId);
        });
    }
}
