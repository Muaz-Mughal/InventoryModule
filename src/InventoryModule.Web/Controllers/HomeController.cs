using System;
using InventoryModule.Web.Models;
using InventoryModule.Web.Services;
using InventoryModule.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace InventoryModule.Web.Controllers;

/// <summary>
/// Hosts the shared error and HTTP status code pages. Product screens
/// live in <see cref="ProductsController"/>, which is also the app's
/// default landing page.
/// </summary>
public class HomeController : Controller
{
    private readonly IProductService _productService;
    private readonly IStockService _stockService;
    private readonly ILogger<HomeController> _logger;

    public HomeController(IProductService productService, IStockService stockService, ILogger<HomeController> logger)
    {
        _productService = productService;
        _stockService = stockService;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        try
        {
            return View();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error rendering Error view");
            return StatusCode(500);
        }
    }

    // Friendly page for HTTP status codes like 404, reached via
    // UseStatusCodePagesWithReExecute in Program.cs - avoids a bare,
    // unstyled response when a product id doesn't exist.
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    [ActionName("StatusCode")]
    public IActionResult StatusCodePage(int code)
    {
        try
        {
            // If there is any logic that could throw, keep it here.
            // For now, render a view passing the status code as the model.
            return View("StatusCode", code);
        }
        catch (Exception ex)
        {
            // Log the exception rather than leaving the variable unused.
            _logger.LogError(ex, "Error rendering StatusCode view for code {Code}", code);
            // Fallback to an appropriate status code response.
            return StatusCode(500);
        }
    }

    // Tiny dashboard: total SKUs and count at-or-below reorder level.
    public async Task<IActionResult> Dashboard()
    {
        try
        {
            var products = await _productService.SearchAsync(null);
            var stock = await _stockService.GetCurrentStockBulkAsync(products.Select(p => p.Id));

            var model = new DashboardViewModel
            {
                TotalSkus = products.Count,
                CountAtOrBelowReorder = products.Count(p => stock.GetValueOrDefault(p.Id) <= p.ReorderLevel)
            };

            return View(model);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to build dashboard");
            return StatusCode(500);
        }
    }
}
