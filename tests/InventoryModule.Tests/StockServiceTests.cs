using InventoryModule.Web.Exceptions;
using InventoryModule.Web.Models;
using InventoryModule.Web.Services;

namespace InventoryModule.Tests;

public class StockServiceTests : IDisposable
{
    private readonly SqliteTestDatabase _db = new();

    [Fact]
    public async Task GetCurrentStock_WithNoMovements_IsZero()
    {
        var productId = await SeedProductAsync();

        using var context = _db.CreateContext();
        var service = new StockService(context);

        var stock = await service.GetCurrentStockAsync(productId);

        Assert.Equal(0, stock);
    }

    [Fact]
    public async Task RecordMovement_In_IncreasesStock()
    {
        var productId = await SeedProductAsync();

        using var context = _db.CreateContext();
        var service = new StockService(context);

        await service.RecordMovementAsync(productId, MovementType.In, 100, "Initial stock");
        var stock = await service.GetCurrentStockAsync(productId);

        Assert.Equal(100, stock);
    }

    [Fact]
    public async Task RecordMovement_Out_WithSufficientStock_DecreasesStock()
    {
        var productId = await SeedProductAsync();

        using (var context = _db.CreateContext())
        {
            await new StockService(context).RecordMovementAsync(productId, MovementType.In, 50, null);
        }

        using var context2 = _db.CreateContext();
        var service = new StockService(context2);
        await service.RecordMovementAsync(productId, MovementType.Out, 20, "Order #1");

        var stock = await service.GetCurrentStockAsync(productId);
        Assert.Equal(30, stock);
    }

    [Fact]
    public async Task RecordMovement_Out_ExceedingStock_ThrowsAndLeavesStockUnchanged()
    {
        var productId = await SeedProductAsync();

        using (var context = _db.CreateContext())
        {
            await new StockService(context).RecordMovementAsync(productId, MovementType.In, 10, null);
        }

        using var context2 = _db.CreateContext();
        var service = new StockService(context2);

        var ex = await Assert.ThrowsAsync<InsufficientStockException>(
            () => service.RecordMovementAsync(productId, MovementType.Out, 11, null));

        Assert.Equal(10, ex.Available);
        Assert.Equal(11, ex.Requested);

        var stock = await service.GetCurrentStockAsync(productId);
        Assert.Equal(10, stock); // unchanged - the failed attempt must not have been recorded
    }

    [Fact]
    public async Task RecordMovement_Out_ForExactlyAvailableQuantity_Succeeds_ResultingInZero()
    {
        var productId = await SeedProductAsync();

        using (var context = _db.CreateContext())
        {
            await new StockService(context).RecordMovementAsync(productId, MovementType.In, 5, null);
        }

        using var context2 = _db.CreateContext();
        var service = new StockService(context2);
        await service.RecordMovementAsync(productId, MovementType.Out, 5, null);

        var stock = await service.GetCurrentStockAsync(productId);
        Assert.Equal(0, stock);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task RecordMovement_WithNonPositiveQuantity_Throws(int quantity)
    {
        var productId = await SeedProductAsync();

        using var context = _db.CreateContext();
        var service = new StockService(context);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => service.RecordMovementAsync(productId, MovementType.In, quantity, null));
    }

    [Fact]
    public async Task RecordMovement_ForUnknownProduct_ThrowsProductNotFound()
    {
        using var context = _db.CreateContext();
        var service = new StockService(context);

        await Assert.ThrowsAsync<ProductNotFoundException>(
            () => service.RecordMovementAsync(productId: 9999, MovementType.In, 1, null));
    }

    /// <summary>
    /// The scenario the assignment explicitly calls out: two "Out" requests
    /// for the same product arrive at (almost) the same time, and together
    /// they ask for more than is in stock. Exactly one should win; stock
    /// must never go negative. This exercises the real BEGIN IMMEDIATE
    /// locking in StockService against two independent connections to the
    /// same SQLite file, standing in for two concurrent web requests.
    /// </summary>
    [Fact]
    public async Task RecordMovement_TwoConcurrentOutRequests_OnlyOneSucceeds_StockNeverGoesNegative()
    {
        var productId = await SeedProductAsync();

        using (var context = _db.CreateContext())
        {
            await new StockService(context).RecordMovementAsync(productId, MovementType.In, 10, null);
        }

        using var contextA = _db.CreateContext();
        using var contextB = _db.CreateContext();
        var serviceA = new StockService(contextA);
        var serviceB = new StockService(contextB);

        // Both requests ask for 8 out of the 10 available - only one can win.
        var taskA = SafeRecordAsync(serviceA, productId, 8);
        var taskB = SafeRecordAsync(serviceB, productId, 8);

        var results = await Task.WhenAll(taskA, taskB);

        Assert.Single(results, succeeded => succeeded);
        Assert.Single(results, succeeded => !succeeded);

        using var verifyContext = _db.CreateContext();
        var finalStock = await new StockService(verifyContext).GetCurrentStockAsync(productId);

        Assert.Equal(2, finalStock); // 10 - 8 from the single winning request
        Assert.True(finalStock >= 0);
    }

    private static async Task<bool> SafeRecordAsync(IStockService service, int productId, int quantity)
    {
        try
        {
            await service.RecordMovementAsync(productId, MovementType.Out, quantity, null);
            return true;
        }
        catch (InsufficientStockException)
        {
            return false;
        }
    }

    private async Task<int> SeedProductAsync()
    {
        using var context = _db.CreateContext();
        var product = new Product { Sku = "TEST-001", Name = "Test Product", ReorderLevel = 5 };
        context.Products.Add(product);
        await context.SaveChangesAsync();
        return product.Id;
    }

    public void Dispose() => _db.Dispose();
}
