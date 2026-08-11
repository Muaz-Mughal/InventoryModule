using InventoryModule.Web.Data;
using InventoryModule.Web.Exceptions;
using InventoryModule.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace InventoryModule.Web.Services;

public class ProductService : IProductService
{
    private readonly InventoryDbContext _context;

    public ProductService(InventoryDbContext context)
    {
        _context = context;
    }

    public async Task<List<Product>> SearchAsync(string? searchTerm, bool includeInactive = false)
    {
        var query = _context.Products.AsQueryable();

        if (!includeInactive)
        {
            query = query.Where(p => p.IsActive);
        }

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.Trim();
            query = query.Where(p =>
                EF.Functions.Like(p.Sku, $"%{term}%") ||
                EF.Functions.Like(p.Name, $"%{term}%"));
        }

        return await query.OrderBy(p => p.Sku).ToListAsync();
    }

    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _context.Products.FindAsync(id);
    }

    public async Task<Product> CreateAsync(Product product)
    {
        await EnsureSkuIsUniqueAsync(product.Sku, excludingProductId: null);

        product.Sku = product.Sku.Trim();
        product.Name = product.Name.Trim();
        product.CreatedUtc = DateTime.UtcNow;

        _context.Products.Add(product);

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            // Can't await in a catch filter; handle the race condition
            // by checking the SKU existence inside the catch block.
            if (await SkuExistsAsync(product.Sku, excludingProductId: null))
            {
                // Belt-and-braces: closes the tiny race window between the
                // pre-check above and the insert (two near-simultaneous
                // "create" requests with the same SKU). The unique index in
                // the database is the real source of truth here.
                throw new DuplicateSkuException(product.Sku);
            }

            throw;
        }

        return product;
    }

    public async Task UpdateAsync(Product product)
    {
        var existing = await _context.Products.FindAsync(product.Id)
            ?? throw new ProductNotFoundException(product.Id);

        await EnsureSkuIsUniqueAsync(product.Sku, excludingProductId: product.Id);

        existing.Sku = product.Sku.Trim();
        existing.Name = product.Name.Trim();
        existing.Description = string.IsNullOrWhiteSpace(product.Description) ? null : product.Description.Trim();
        existing.ReorderLevel = product.ReorderLevel;
        existing.IsActive = product.IsActive;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            if (await SkuExistsAsync(existing.Sku, excludingProductId: existing.Id))
            {
                throw new DuplicateSkuException(existing.Sku);
            }

            throw;
        }
    }

    public async Task SetActiveAsync(int id, bool isActive)
    {
        var product = await _context.Products.FindAsync(id)
            ?? throw new ProductNotFoundException(id);

        product.IsActive = isActive;
        await _context.SaveChangesAsync();
    }

    private async Task EnsureSkuIsUniqueAsync(string sku, int? excludingProductId)
    {
        if (await SkuExistsAsync(sku, excludingProductId))
        {
            throw new DuplicateSkuException(sku.Trim());
        }
    }

    private async Task<bool> SkuExistsAsync(string sku, int? excludingProductId)
    {
        var normalized = sku.Trim();
        return await _context.Products.AnyAsync(p =>
            p.Sku == normalized && (excludingProductId == null || p.Id != excludingProductId));
    }
}
