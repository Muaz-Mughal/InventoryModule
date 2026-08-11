using System.Data;
using InventoryModule.Web.Data;
using InventoryModule.Web.Exceptions;
using InventoryModule.Web.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace InventoryModule.Web.Services;

public class StockService : IStockService
{
    private readonly InventoryDbContext _context;
    private readonly ILogger<StockService> _logger;

    public StockService(InventoryDbContext context, ILogger<StockService>? logger = null)
    {
        _context = context;
        _logger = logger ?? Microsoft.Extensions.Logging.Abstractions.NullLogger<StockService>.Instance;
    }

    public async Task<int> GetCurrentStockAsync(int productId)
    {
        return await ComputeStockAsync(productId);
    }

    public async Task<Dictionary<int, int>> GetCurrentStockBulkAsync(IEnumerable<int> productIds)
    {
        var idList = productIds.ToList();

        var sums = await _context.StockMovements
            .Where(m => idList.Contains(m.ProductId))
            .GroupBy(m => m.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                Stock = g.Sum(m => m.Type == MovementType.In ? m.Quantity : -m.Quantity)
            })
            .ToDictionaryAsync(x => x.ProductId, x => x.Stock);

        // Products with no movements yet won't appear in the grouped
        // result at all - default them to zero so callers can always
        // index the dictionary safely.
        foreach (var id in idList)
        {
            sums.TryAdd(id, 0);
        }

        return sums;
    }

    public async Task<List<StockMovement>> GetMovementHistoryAsync(int productId)
    {
        return await _context.StockMovements
            .Where(m => m.ProductId == productId)
            .OrderByDescending(m => m.CreatedUtc)
            .ThenByDescending(m => m.Id)
            .ToListAsync();
    }

    public async Task<StockMovement> RecordMovementAsync(int productId, MovementType type, int quantity, string? note, string? createdBy = null)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be a positive whole number.");
        }

        _logger.LogDebug("Recording movement: productId={ProductId} type={Type} qty={Quantity}", productId, type, quantity);

        // --- Concurrency note -------------------------------------------------
        // The rule "an Out movement must never take stock below zero" is easy
        // to get wrong under load: two requests can both read "5 in stock",
        // both decide 5 is enough, and both write - leaving stock at -5.
        //
        // SQLite is single-writer by design, so the fix is to acquire the
        // write lock BEFORE reading the current stock, not after. A plain
        // `BEGIN` transaction in SQLite is deferred - it doesn't take the
        // write lock until the first write statement runs, which is too
        // late (the read already happened). `BEGIN IMMEDIATE` takes the
        // write lock immediately, so a second concurrent call blocks here
        // until the first transaction commits or rolls back, and always
        // sees the up-to-date stock. It's the SQLite equivalent of
        // `SELECT ... WITH (UPDLOCK, HOLDLOCK)` on SQL Server, or a
        // `SELECT ... FOR UPDATE` on Postgres.
        //
        // We disable EF Core's own implicit transaction so it doesn't try
        // to nest a second BEGIN inside the one we've already started.
        var isSqlite = _context.Database.IsSqlite();
        var connection = _context.Database.GetDbConnection();

        if (connection.State != ConnectionState.Open)
        {
            await connection.OpenAsync();
        }

        var previousAutoTransactionBehavior = _context.Database.AutoTransactionBehavior;
        IDbContextTransaction? efTransaction = null;

        if (isSqlite)
        {
            _context.Database.AutoTransactionBehavior = AutoTransactionBehavior.Never;
            await _context.Database.ExecuteSqlRawAsync("BEGIN IMMEDIATE");
        }
        else
        {
            efTransaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        }

        try
        {
            var product = await _context.Products.FindAsync(productId)
                ?? throw new ProductNotFoundException(productId);

            if (type == MovementType.Out)
            {
                var currentStock = await ComputeStockAsync(productId);
                if (currentStock < quantity)
                {
                    _logger.LogWarning("Insufficient stock for SKU {Sku}: available={Available} requested={Requested}", product.Sku, currentStock, quantity);
                    throw new InsufficientStockException(product.Sku, currentStock, quantity);
                }
            }

            var movement = new StockMovement
            {
                ProductId = productId,
                Type = type,
                Quantity = quantity,
                Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
                CreatedUtc = DateTime.UtcNow,
                CreatedBy = string.IsNullOrWhiteSpace(createdBy) ? "system" : createdBy.Trim()
            };

            _context.StockMovements.Add(movement);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Recorded movement {MovementId} for product {ProductId}: {Type} {Quantity}", movement.Id, productId, type, quantity);

            if (isSqlite)
            {
                await _context.Database.ExecuteSqlRawAsync("COMMIT");
            }
            else
            {
                await efTransaction!.CommitAsync();
            }

            return movement;
        }
        catch
        {
            if (isSqlite)
            {
                await _context.Database.ExecuteSqlRawAsync("ROLLBACK");
            }
            else if (efTransaction is not null)
            {
                await efTransaction.RollbackAsync();
            }

            _logger.LogError("Error while recording movement for product {ProductId}", productId);
            throw;
        }
        finally
        {
            if (isSqlite)
            {
                _context.Database.AutoTransactionBehavior = previousAutoTransactionBehavior;
            }

            efTransaction?.Dispose();
        }
    }

    private async Task<int> ComputeStockAsync(int productId)
    {
        return await _context.StockMovements
            .Where(m => m.ProductId == productId)
            .SumAsync(m => m.Type == MovementType.In ? m.Quantity : -m.Quantity);
    }
}
