using InventoryModule.Web.Models;

namespace InventoryModule.Web.Services;

public interface IStockService
{
    /// <summary>
    /// Current stock for a product, derived as sum(In) - sum(Out) over its
    /// movement log. Never stored as an editable field.
    /// </summary>
    Task<int> GetCurrentStockAsync(int productId);

    /// <summary>
    /// Current stock for many products in one round trip (used by the
    /// product list screen to avoid N+1 queries).
    /// </summary>
    Task<Dictionary<int, int>> GetCurrentStockBulkAsync(IEnumerable<int> productIds);

    Task<List<StockMovement>> GetMovementHistoryAsync(int productId);

    /// <summary>
    /// Appends a movement to the ledger. For an "Out" movement this
    /// enforces, under concurrency, that stock can never go negative -
    /// see the implementation for how the race between two near-
    /// simultaneous requests is closed.
    /// </summary>
    /// <exception cref="Exceptions.ProductNotFoundException" />
    /// <exception cref="Exceptions.InsufficientStockException" />
    Task<StockMovement> RecordMovementAsync(int productId, MovementType type, int quantity, string? note, string? createdBy = null);
}
