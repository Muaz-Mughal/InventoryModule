using InventoryModule.Web.Data;
using InventoryModule.Web.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<InventoryDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Default")
        ?? "Data Source=inventory.db"));

builder.Services.AddScoped<IProductService, ProductService>();
builder.Services.AddScoped<IStockService, StockService>();

var app = builder.Build();

// Add a logging scope per request with RequestId, RemoteIp and User for structured logging.
app.Use(async (context, next) =>
{
    var scope = new Dictionary<string, object?>
    {
        ["RequestId"] = context.TraceIdentifier,
        ["RemoteIp"] = context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        ["User"] = context.User?.Identity?.Name ?? "anonymous"
    };

    using (app.Logger.BeginScope(scope))
    {
        await next();
    }
});

// Create (if missing) and seed the SQLite database on startup so the app
// runs with zero manual setup - see README for details.
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<InventoryDbContext>();
    DbInitializer.Initialize(context);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStatusCodePagesWithReExecute("/Home/StatusCode/{0}");
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Products}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();

// Exposed for WebApplicationFactory-based integration tests, if added later.
public partial class Program { }
