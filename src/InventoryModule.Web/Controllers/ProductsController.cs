using InventoryModule.Web.Exceptions;
using InventoryModule.Web.Models;
using InventoryModule.Web.Services;
using InventoryModule.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using System.Text;

namespace InventoryModule.Web.Controllers;

public class ProductsController : Controller
{
    private readonly IProductService _productService;
    private readonly IStockService _stockService;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(IProductService productService, IStockService stockService, ILogger<ProductsController> logger)
    {
        _productService = productService;
        _stockService = stockService;
        _logger = logger;
    }

    // GET /Products/ExportMovements/5
    public async Task<IActionResult> ExportMovements(int id)
    {
        var product = await _productService.GetByIdAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        var movements = await _stockService.GetMovementHistoryAsync(id);

        string EscapeCsv(string? s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return '"' + s.Replace("\"", "\"\"") + '"';
        }

        var sb = new StringBuilder();
        sb.AppendLine("CreatedUtc,Type,Quantity,Note");

        foreach (var m in movements.OrderBy(m => m.CreatedUtc).ThenBy(m => m.Id))
        {
            sb.Append(m.CreatedUtc.ToString("o"));
            sb.Append(',');
            sb.Append(m.Type.ToString());
            sb.Append(',');
            sb.Append(m.Quantity);
            sb.Append(',');
            sb.Append(EscapeCsv(m.Note));
            sb.AppendLine();
        }

        var bytes = Encoding.UTF8.GetBytes(sb.ToString());
        var fileName = $"{product.Sku}-movements.csv";
        return File(bytes, "text/csv; charset=utf-8", fileName);
    }

    // GET /Products?searchTerm=...
    public async Task<IActionResult> Index(string? searchTerm)
    {
        var products = await _productService.SearchAsync(searchTerm);
        var stockByProduct = await _stockService.GetCurrentStockBulkAsync(products.Select(p => p.Id));

        var viewModel = new ProductIndexViewModel
        {
            SearchTerm = searchTerm,
            Products = products.Select(p => new ProductListItemViewModel
            {
                Id = p.Id,
                Sku = p.Sku,
                Name = p.Name,
                ReorderLevel = p.ReorderLevel,
                IsActive = p.IsActive,
                CurrentStock = stockByProduct.GetValueOrDefault(p.Id)
            }).ToList()
        };

        return View(viewModel);
    }

    // GET /Products/Details/5
    public async Task<IActionResult> Details(int id)
    {
        var product = await _productService.GetByIdAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        var viewModel = new ProductDetailViewModel
        {
            Product = product,
            CurrentStock = await _stockService.GetCurrentStockAsync(id),
            Movements = await _stockService.GetMovementHistoryAsync(id),
            NewMovement = new RecordMovementInputModel { ProductId = id }
        };

        return View(viewModel);
    }

    // POST /Products/RecordMovement
    // Parameter is deliberately named "NewMovement" (not "input") so the
    // default model binder matches the "NewMovement.Type" / "NewMovement.Quantity"
    // field names posted by the Details view's asp-for="NewMovement.*" fields
    // (binding uses the parameter name as the property prefix, case-insensitively).
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecordMovement(RecordMovementInputModel NewMovement)
    {
        var input = NewMovement;
        if (!ModelState.IsValid)
        {
            return await RedisplayDetails(input.ProductId, input);
        }

        try
        {
            var createdBy = User?.Identity?.Name ?? "system";
            await _stockService.RecordMovementAsync(input.ProductId, input.Type, input.Quantity, input.Note, createdBy);
        }
        catch (ProductNotFoundException)
        {
            return NotFound();
        }
        catch (InsufficientStockException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return await RedisplayDetails(input.ProductId, input);
        }

        TempData["Success"] = $"Recorded {(input.Type == MovementType.In ? "goods in" : "goods out")}: {input.Quantity} unit(s).";
        return RedirectToAction(nameof(Details), new { id = input.ProductId });
    }

    private async Task<IActionResult> RedisplayDetails(int productId, RecordMovementInputModel attemptedInput)
    {
        var product = await _productService.GetByIdAsync(productId);
        if (product is null)
        {
            return NotFound();
        }

        var viewModel = new ProductDetailViewModel
        {
            Product = product,
            CurrentStock = await _stockService.GetCurrentStockAsync(productId),
            Movements = await _stockService.GetMovementHistoryAsync(productId),
            NewMovement = attemptedInput
        };

        return View(nameof(Details), viewModel);
    }

    // GET /Products/Create
    public IActionResult Create()
    {
        return View(new ProductFormViewModel());
    }

    // POST /Products/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormViewModel form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        try
        {
            var product = await _productService.CreateAsync(new Product
            {
                Sku = form.Sku,
                Name = form.Name,
                Description = form.Description,
                ReorderLevel = form.ReorderLevel,
                IsActive = form.IsActive
            });

            TempData["Success"] = $"Product '{product.Sku}' created.";
            return RedirectToAction(nameof(Details), new { id = product.Id });
        }
        catch (DuplicateSkuException ex)
        {
            ModelState.AddModelError(nameof(form.Sku), ex.Message);
            return View(form);
        }
    }

    // GET /Products/Edit/5
    public async Task<IActionResult> Edit(int id)
    {
        var product = await _productService.GetByIdAsync(id);
        if (product is null)
        {
            return NotFound();
        }

        var form = new ProductFormViewModel
        {
            Id = product.Id,
            Sku = product.Sku,
            Name = product.Name,
            Description = product.Description,
            ReorderLevel = product.ReorderLevel,
            IsActive = product.IsActive
        };

        return View(form);
    }

    // POST /Products/Edit/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, ProductFormViewModel form)
    {
        if (id != form.Id)
        {
            return BadRequest();
        }

        if (!ModelState.IsValid)
        {
            return View(form);
        }

        try
        {
            await _productService.UpdateAsync(new Product
            {
                Id = id,
                Sku = form.Sku,
                Name = form.Name,
                Description = form.Description,
                ReorderLevel = form.ReorderLevel,
                IsActive = form.IsActive
            });

            TempData["Success"] = $"Product '{form.Sku}' updated.";
            return RedirectToAction(nameof(Details), new { id });
        }
        catch (ProductNotFoundException)
        {
            return NotFound();
        }
        catch (DuplicateSkuException ex)
        {
            ModelState.AddModelError(nameof(form.Sku), ex.Message);
            return View(form);
        }
    }

    // POST /Products/Deactivate/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(int id)
    {
        try
        {
            await _productService.SetActiveAsync(id, isActive: false);
            TempData["Success"] = "Product deactivated.";
        }
        catch (ProductNotFoundException)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    // POST /Products/Reactivate/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reactivate(int id)
    {
        try
        {
            await _productService.SetActiveAsync(id, isActive: true);
            TempData["Success"] = "Product reactivated.";
        }
        catch (ProductNotFoundException)
        {
            return NotFound();
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}
