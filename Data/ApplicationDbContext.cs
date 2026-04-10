namespace starter.api.Data;

/// <summary>
/// Application database context
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Customer> Customers => Set<Customer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure Product entity
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasQueryFilter(p => !p.IsDeleted);
            entity.HasIndex(p => p.Sku).IsUnique();
            entity.HasIndex(p => p.Category);
            entity.HasIndex(p => p.IsActive);
            entity.HasIndex(p => p.CreatedAt);
        });

        // Configure Customer entity
        modelBuilder.Entity<Customer>(entity =>
        {
            entity.HasQueryFilter(c => !c.IsDeleted);
            entity.HasIndex(c => c.Npwp).IsUnique();
            entity.HasIndex(c => c.Email);
            entity.HasIndex(c => c.IsActive);
            entity.HasIndex(c => c.CreatedAt);
        });

        // snake_case naming handled by UseSnakeCaseNamingConvention() in Program.cs
    }
}
