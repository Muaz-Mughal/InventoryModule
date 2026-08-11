using System.ComponentModel.DataAnnotations;

namespace InventoryModule.Web.Models;

/// <summary>
/// A stock-keeping product. Current stock is never stored here directly -
/// it is always derived from the <see cref="StockMovement"/> log
/// (see <see cref="Services.IStockService.GetCurrentStockAsync"/>).
/// </summary>
public class Product
{
    public int Id { get; set; }

    [Required(ErrorMessage = "SKU is required.")]
    [StringLength(64, ErrorMessage = "SKU cannot exceed 64 characters.")]
    [Display(Name = "SKU")]
    public string Sku { get; set; } = string.Empty;

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(200, ErrorMessage = "Name cannot exceed 200 characters.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description cannot exceed 1000 characters.")]
    public string? Description { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Reorder level cannot be negative.")]
    [Display(Name = "Reorder level")]
    public int ReorderLevel { get; set; }

    /// <summary>
    /// Soft-delete flag. Deactivated products are hidden from the active
    /// catalog but their movement history is preserved - see README for
    /// the reasoning (audit trail, referential integrity with movements).
    /// </summary>
    public bool IsActive { get; set; } = true;

    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;

    [StringLength(100, ErrorMessage = "CreatedBy cannot exceed 100 characters.")]
    public string? CreatedBy { get; set; }

    public ICollection<StockMovement> StockMovements { get; set; } = new List<StockMovement>();
}
