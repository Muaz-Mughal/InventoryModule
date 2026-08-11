using InventoryModule.Web.Models;

namespace InventoryModule.Web.Services;

public interface IProductService
{
    Task<List<Product>> SearchAsync(string? searchTerm, bool includeInactive = false);

    Task<Product?> GetByIdAsync(int id);

    /// <exception cref="Exceptions.DuplicateSkuException" />
    Task<Product> CreateAsync(Product product);

    /// <exception cref="Exceptions.DuplicateSkuException" />
    /// <exception cref="Exceptions.ProductNotFoundException" />
    Task UpdateAsync(Product product);

    /// <exception cref="Exceptions.ProductNotFoundException" />
    Task SetActiveAsync(int id, bool isActive);
}
