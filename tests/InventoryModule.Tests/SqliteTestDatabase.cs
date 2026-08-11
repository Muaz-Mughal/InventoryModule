using InventoryModule.Web.Data;
using Microsoft.EntityFrameworkCore;

namespace InventoryModule.Tests;

/// <summary>
/// Creates a throwaway, file-backed SQLite database for a single test.
/// A real file (rather than ":memory:") is used deliberately: the
/// concurrency tests need two independent connections/contexts that see
/// the same data, and SQLite's private ":memory:" databases aren't
/// shared across connections without extra shared-cache configuration.
/// </summary>
public sealed class SqliteTestDatabase : IDisposable
{
    private readonly string _dbPath;

    public SqliteTestDatabase()
    {
        _dbPath = Path.Combine(Path.GetTempPath(), $"inventory-tests-{Guid.NewGuid():N}.db");

        using var context = CreateContext();
        context.Database.EnsureCreated();
    }

    /// <summary>
    /// Each call opens a fresh connection against the same underlying
    /// file, mimicking separate requests hitting the same database.
    /// </summary>
    public InventoryDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<InventoryDbContext>()
            .UseSqlite($"Data Source={_dbPath}")
            .Options;

        return new InventoryDbContext(options);
    }

    public void Dispose()
    {
        try
        {
            if (File.Exists(_dbPath))
            {
                File.Delete(_dbPath);
            }
        }
        catch (IOException)
        {
            // Best-effort cleanup; a lingering temp file isn't worth failing the test run over.
        }
    }
}
