using InventoryModule.Web.Exceptions;
using InventoryModule.Web.Models;
using InventoryModule.Web.Services;

namespace InventoryModule.Tests;

public class ProductServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();

    [Fact]
    public async Task CreateAsync_WithNewSku_Succeeds()
    {
        using var context = _db.CreateContext();
        var service = new ProductService(context);

        var product = await service.CreateAsync(new Product { Sku = "ABC-123", Name = "Widget" });

        Assert.True(product.Id > 0);
    }

    [Fact]
    public async Task CreateAsync_WithDuplicateSku_ThrowsDuplicateSkuException()
    {
        using (var context = _db.CreateContext())
        {
            await new ProductService(context).CreateAsync(new Product { Sku = "ABC-123", Name = "Widget" });
        }

        using var context2 = _db.CreateContext();
        var service = new ProductService(context2);

        await Assert.ThrowsAsync<DuplicateSkuException>(
            () => service.CreateAsync(new Product { Sku = "ABC-123", Name = "A different widget" }));
    }

    [Fact]
    public async Task UpdateAsync_KeepingSameSku_DoesNotThrow()
    {
        int productId;
        using (var context = _db.CreateContext())
        {
            var created = await new ProductService(context).CreateAsync(new Product { Sku = "ABC-123", Name = "Widget" });
            productId = created.Id;
        }

        using var context2 = _db.CreateContext();
        var service = new ProductService(context2);

        await service.UpdateAsync(new Product { Id = productId, Sku = "ABC-123", Name = "Widget v2", ReorderLevel = 3, IsActive = true });

        var updated = await service.GetByIdAsync(productId);
        Assert.Equal("Widget v2", updated!.Name);
    }

    [Fact]
    public async Task UpdateAsync_ForUnknownProduct_ThrowsProductNotFound()
    {
        using var context = _db.CreateContext();
        var service = new ProductService(context);

        await Assert.ThrowsAsync<ProductNotFoundException>(() =>
            service.UpdateAsync(new Product { Id = 9999, Sku = "X", Name = "X" }));
    }

    [Fact]
    public async Task SetActiveAsync_Deactivate_HidesProductFromDefaultSearch()
    {
        int productId;
        using (var context = _db.CreateContext())
        {
            var created = await new ProductService(context).CreateAsync(new Product { Sku = "ABC-123", Name = "Widget" });
            productId = created.Id;
        }

        using var context2 = _db.CreateContext();
        var service = new ProductService(context2);
        await service.SetActiveAsync(productId, isActive: false);

        var activeOnly = await service.SearchAsync(searchTerm: null, includeInactive: false);
        var includingInactive = await service.SearchAsync(searchTerm: null, includeInactive: true);

        Assert.DoesNotContain(activeOnly, p => p.Id == productId);
        Assert.Contains(includingInactive, p => p.Id == productId);
    }

    public void Dispose() => _db.Dispose();
}
