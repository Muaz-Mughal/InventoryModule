using InventoryModule.Web.Models;

namespace InventoryModule.Web.Data;

/// <summary>
/// Creates the SQLite database (if it doesn't exist yet) and seeds a
/// handful of realistic products and movements so the app is useful the
/// moment it's run.
///
/// Note on migrations vs. EnsureCreated: the assignment allows either
/// "EF Core migrations or a seed script". This project uses
/// EnsureCreated() + this seeder rather than checked-in migration files -
/// see README "Assumptions" for the reasoning.
/// </summary>
public static class DbInitializer
{
    public static void Initialize(InventoryDbContext context)
    {
        context.Database.EnsureCreated();

        if (context.Products.Any())
        {
            return; // already seeded
        }

        var now = DateTime.UtcNow;

        var widget = new Product { Sku = "WGT-001", Name = "Standard Widget", Description = "General-purpose widget.", ReorderLevel = 20, IsActive = true, CreatedUtc = now };
        var bracket = new Product { Sku = "BRK-204", Name = "Steel Mounting Bracket", Description = "Heavy-duty bracket, zinc-plated.", ReorderLevel = 10, IsActive = true, CreatedUtc = now };
        var cable = new Product { Sku = "CBL-3M-BLK", Name = "3m USB-C Cable (Black)", ReorderLevel = 50, IsActive = true, CreatedUtc = now };
        var discontinued = new Product { Sku = "OLD-099", Name = "Discontinued Connector", Description = "Kept for history only.", ReorderLevel = 0, IsActive = false, CreatedUtc = now };

        context.Products.AddRange(widget, bracket, cable, discontinued);
        context.SaveChanges();

        context.StockMovements.AddRange(
            new StockMovement { ProductId = widget.Id, Type = MovementType.In, Quantity = 100, Note = "Initial stock", CreatedUtc = now.AddDays(-10) },
            new StockMovement { ProductId = widget.Id, Type = MovementType.Out, Quantity = 35, Note = "Order #1042", CreatedUtc = now.AddDays(-6) },
            new StockMovement { ProductId = widget.Id, Type = MovementType.Out, Quantity = 50, Note = "Order #1077", CreatedUtc = now.AddDays(-2) },

            new StockMovement { ProductId = bracket.Id, Type = MovementType.In, Quantity = 25, Note = "Initial stock", CreatedUtc = now.AddDays(-10) },
            new StockMovement { ProductId = bracket.Id, Type = MovementType.Out, Quantity = 20, Note = "Order #1050", CreatedUtc = now.AddDays(-4) },

            new StockMovement { ProductId = cable.Id, Type = MovementType.In, Quantity = 200, Note = "Initial stock", CreatedUtc = now.AddDays(-10) },
            new StockMovement { ProductId = cable.Id, Type = MovementType.In, Quantity = 50, Note = "Restock", CreatedUtc = now.AddDays(-1) },

            new StockMovement { ProductId = discontinued.Id, Type = MovementType.In, Quantity = 5, Note = "Legacy stock", CreatedUtc = now.AddDays(-30) },
            new StockMovement { ProductId = discontinued.Id, Type = MovementType.Out, Quantity = 5, Note = "Sold off", CreatedUtc = now.AddDays(-29) }
        );

        context.SaveChanges();
    }
}
