using Iam.Plugin.Attributes;

namespace starter.api.DTOs;

/// <summary>
/// Customer DTO for API responses
/// </summary>
[KemenkeuSieve]
public class CustomerDto
{
    public Guid Id { get; set; }
    public string Nama { get; set; } = string.Empty;
    public string Alamat { get; set; } = string.Empty;
    public string Npwp { get; set; } = string.Empty;
    public string Telp { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

/// <summary>
/// Create Customer DTO
/// </summary>
[KemenkeuSieve]
public class CreateCustomerDto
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

/// <summary>
/// Update Customer DTO
/// </summary>
[KemenkeuSieve]
public class UpdateCustomerDto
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

    public bool IsActive { get; set; }
}
