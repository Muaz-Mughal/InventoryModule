using System.Diagnostics;
using InventoryModule.Web.Models;
using Microsoft.AspNetCore.Mvc;

namespace InventoryModule.Web.Controllers;

/// <summary>
/// Hosts the shared error and HTTP status code pages. Product screens
/// live in <see cref="ProductsController"/>, which is also the app's
/// default landing page.
/// </summary>
public class HomeController : Controller
{
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    // Friendly page for HTTP status codes like 404, reached via
    // UseStatusCodePagesWithReExecute in Program.cs - avoids a bare,
    // unstyled response when a product id doesn't exist.
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult StatusCode(int code)
    {
        Response.StatusCode = code;
        return View(code);
    }
}
