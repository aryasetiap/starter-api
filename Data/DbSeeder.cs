namespace starter.api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(WebApplication app, CancellationToken ct = default)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        await dbContext.Database.MigrateAsync(ct);

        if (await dbContext.Products.AnyAsync(ct))
        {
            logger.LogInformation("Seed skipped: products table already has data.");
            return;
        }

        var seedProducts = new List<Product>
        {
            new()
            {
                Name = "Laptop Pro 14",
                Description = "Laptop untuk produktivitas harian",
                Price = 18500000,
                Stock = 25,
                Category = "Electronics",
                Sku = "LP14-001",
                IsActive = true,
                CreatedBy = "seed"
            },
            new()
            {
                Name = "Mechanical Keyboard",
                Description = "Keyboard mekanik switch tactile",
                Price = 1250000,
                Stock = 60,
                Category = "Accessories",
                Sku = "KB-MECH-002",
                IsActive = true,
                CreatedBy = "seed"
            },
            new()
            {
                Name = "Wireless Mouse",
                Description = "Mouse nirkabel ergonomis",
                Price = 450000,
                Stock = 120,
                Category = "Accessories",
                Sku = "MS-WLS-003",
                IsActive = true,
                CreatedBy = "seed"
            },
            new()
            {
                Name = "27 Inch Monitor",
                Description = "Monitor IPS 27 inci QHD",
                Price = 4200000,
                Stock = 35,
                Category = "Electronics",
                Sku = "MN-27-004",
                IsActive = true,
                CreatedBy = "seed"
            },
            new()
            {
                Name = "USB-C Dock",
                Description = "Docking station multi-port",
                Price = 1350000,
                Stock = 45,
                Category = "Accessories",
                Sku = "DOCK-USBC-005",
                IsActive = true,
                CreatedBy = "seed"
            }
        };

        await dbContext.Products.AddRangeAsync(seedProducts, ct);
        await dbContext.SaveChangesAsync(ct);

        logger.LogInformation("Seed completed: {Count} product(s) inserted.", seedProducts.Count);
    }
}