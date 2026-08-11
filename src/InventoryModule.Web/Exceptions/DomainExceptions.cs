namespace InventoryModule.Web.Exceptions;

/// <summary>
/// Base type for expected, "business rule" failures that should be shown
/// to the user as a friendly message rather than surfacing as a 500 /
/// yellow screen of death.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message) : base(message)
    {
    }
}

public sealed class DuplicateSkuException : DomainException
{
    public string Sku { get; }

    public DuplicateSkuException(string sku)
        : base($"A product with SKU '{sku}' already exists. SKUs must be unique.")
    {
        Sku = sku;
    }
}

public sealed class InsufficientStockException : DomainException
{
    public string Sku { get; }
    public int Available { get; }
    public int Requested { get; }

    public InsufficientStockException(string sku, int available, int requested)
        : base($"Cannot issue {requested} unit(s) of '{sku}' - only {available} currently available.")
    {
        Sku = sku;
        Available = available;
        Requested = requested;
    }
}

public sealed class ProductNotFoundException : DomainException
{
    public ProductNotFoundException(int id)
        : base($"Product #{id} was not found.")
    {
    }
}
