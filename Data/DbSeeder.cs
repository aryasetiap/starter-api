namespace starter.api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(WebApplication app, CancellationToken ct = default)
    {
        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");

        await dbContext.Database.MigrateAsync(ct);

        // Seed Products
        if (!await dbContext.Products.AnyAsync(ct))
        {
            var seedProducts = await SeedProductsAsync(dbContext, logger, ct);
            logger.LogInformation("Seed completed: {Count} product(s) inserted.", seedProducts);
        }
        else
        {
            logger.LogInformation("Seed skipped: products table already has data.");
        }

        // Seed Customers
        if (!await dbContext.Customers.AnyAsync(ct))
        {
            var seedCustomers = await SeedCustomersAsync(dbContext, logger, ct);
            logger.LogInformation("Seed completed: {Count} customer(s) inserted.", seedCustomers);
        }
        else
        {
            logger.LogInformation("Seed skipped: customers table already has data.");
        }
    }

    private static async Task<int> SeedProductsAsync(ApplicationDbContext dbContext, ILogger logger, CancellationToken ct)
    {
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

        return seedProducts.Count;
    }

    private static async Task<int> SeedCustomersAsync(ApplicationDbContext dbContext, ILogger logger, CancellationToken ct)
    {
        var seedCustomers = new List<Customer>
        {
            new()
            {
                Nama = "PT Maju Bersama Indonesia",
                Alamat = "Jl. Sudirman No. 123, Jakarta Pusat, DKI Jakarta 10220",
                Npwp = "01.234.567.8-901.000",
                Telp = "021-5551234",
                Email = "info@majubersama.co.id",
                IsActive = true,
                CreatedBy = "seed"
            },
            new()
            {
                Nama = "CV Sejahtera Mandiri",
                Alamat = "Jl. Gatot Subroto No. 45, Bandung, Jawa Barat 40262",
                Npwp = "02.345.678.9-012.000",
                Telp = "022-4567890",
                Email = "contact@sejahteramandiri.com",
                IsActive = true,
                CreatedBy = "seed"
            },
            new()
            {
                Nama = "PT Teknologi Nusantara",
                Alamat = "Jl. HR Rasuna Said Kav. C-5, Kuningan, Jakarta Selatan 12940",
                Npwp = "03.456.789.0-123.000",
                Telp = "021-8889900",
                Email = "admin@teknusantara.co.id",
                IsActive = true,
                CreatedBy = "seed"
            },
            new()
            {
                Nama = "Toko Berkah Jaya",
                Alamat = "Jl. Malioboro No. 88, Yogyakarta, DIY 55271",
                Npwp = "04.567.890.1-234.000",
                Telp = "0274-556677",
                Email = "berkah.jaya@gmail.com",
                IsActive = true,
                CreatedBy = "seed"
            },
            new()
            {
                Nama = "PT Sumber Rejeki Sentosa",
                Alamat = "Jl. Ahmad Yani No. 200, Surabaya, Jawa Timur 60234",
                Npwp = "05.678.901.2-345.000",
                Telp = "031-7778899",
                Email = "info@sumberrejeki.co.id",
                IsActive = true,
                CreatedBy = "seed"
            },
            new()
            {
                Nama = "CV Cahaya Digital",
                Alamat = "Jl. Asia Afrika No. 77, Bandung, Jawa Barat 40111",
                Npwp = "06.789.012.3-456.000",
                Telp = "022-3334455",
                Email = "halo@cahayadigital.com",
                IsActive = true,
                CreatedBy = "seed"
            },
            new()
            {
                Nama = "PT Global Prima Sejahtera",
                Alamat = "Kawasan Industri MM2100 Blok A-1, Cikarang Barat, Bekasi 17520",
                Npwp = "07.890.123.4-567.000",
                Telp = "021-89761234",
                Email = "corporate@globalprima.co.id",
                IsActive = true,
                CreatedBy = "seed"
            },
            new()
            {
                Nama = "UD Harapan Mulia",
                Alamat = "Jl. Veteran No. 15, Malang, Jawa Timur 65145",
                Npwp = "08.901.234.5-678.000",
                Telp = "0341-554433",
                Email = "harapanmulia@yahoo.co.id",
                IsActive = true,
                CreatedBy = "seed"
            }
        };

        await dbContext.Customers.AddRangeAsync(seedCustomers, ct);
        await dbContext.SaveChangesAsync(ct);

        return seedCustomers.Count;
    }
}