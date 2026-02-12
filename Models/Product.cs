namespace starter.api.Models;

/// <summary>
/// Sample Product model demonstrating entity structure
/// </summary>
[Table("products")]
public class Product : BaseEntity
{
    [Required]
    [MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal Price { get; set; }

    [Required]
    public int Stock { get; set; }

    [MaxLength(100)]
    public string? Category { get; set; }

    [MaxLength(50)]
    public string Sku { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
