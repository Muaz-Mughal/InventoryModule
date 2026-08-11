using System.ComponentModel.DataAnnotations;
using InventoryModule.Web.Models;

namespace InventoryModule.Web.ViewModels;

public class ProductListItemViewModel
{
    public int Id { get; set; }
    public string Sku { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int CurrentStock { get; set; }
    public int ReorderLevel { get; set; }
    public bool IsActive { get; set; }

    public bool IsLowStock => CurrentStock <= ReorderLevel;
}

public class ProductIndexViewModel
{
    public string? SearchTerm { get; set; }
    public List<ProductListItemViewModel> Products { get; set; } = new();
}

public class ProductDetailViewModel
{
    public Product Product { get; set; } = null!;
    public int CurrentStock { get; set; }
    public List<StockMovement> Movements { get; set; } = new();
    public RecordMovementInputModel NewMovement { get; set; } = new();
}

public class RecordMovementInputModel
{
    public int ProductId { get; set; }

    [Required(ErrorMessage = "Choose a movement type.")]
    public MovementType Type { get; set; } = MovementType.In;

    [Required(ErrorMessage = "Quantity is required.")]
    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be a positive whole number.")]
    public int Quantity { get; set; }

    [StringLength(500, ErrorMessage = "Note cannot exceed 500 characters.")]
    public string? Note { get; set; }
}

public class ProductFormViewModel
{
    public int? Id { get; set; }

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

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    public bool IsEdit => Id.HasValue;
}

public class DashboardViewModel
{
    public int TotalSkus { get; set; }

    public int CountAtOrBelowReorder { get; set; }
}
