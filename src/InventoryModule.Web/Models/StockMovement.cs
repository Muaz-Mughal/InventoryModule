using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace InventoryModule.Web.Models;

/// <summary>
/// A single, immutable ledger entry for a product's stock. Movements are
/// append-only - nothing here is ever edited or deleted, which is what
/// lets current stock be trusted as a derived value instead of a field
/// someone could accidentally overwrite.
/// </summary>
public class StockMovement
{
    public int Id { get; set; }

    [Required]
    public int ProductId { get; set; }

    public Product? Product { get; set; }

    [Required]
    public MovementType Type { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be a positive whole number.")]
    public int Quantity { get; set; }

    [StringLength(500, ErrorMessage = "Note cannot exceed 500 characters.")]
    public string? Note { get; set; }

    [StringLength(100, ErrorMessage = "CreatedBy cannot exceed 100 characters.")]
    public string? CreatedBy { get; set; }

    [Column(TypeName = "TEXT")]
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
}
