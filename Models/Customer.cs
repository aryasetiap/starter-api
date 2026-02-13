namespace starter.api.Models;

/// <summary>
/// Customer entity
/// </summary>
[Table("customers")]
public class Customer : BaseEntity
{
    [Required]
    [MaxLength(200)]
    public string Nama { get; set; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string Alamat { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Npwp { get; set; } = string.Empty;

    [Required]
    [MaxLength(20)]
    public string Telp { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    [EmailAddress]
    public string Email { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;
}
