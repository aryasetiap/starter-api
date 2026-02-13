namespace starter.api.Services;

/// <summary>
/// Customer service implementation
/// </summary>
public class CustomerService : ICustomerService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CustomerService> _logger;

    public CustomerService(ApplicationDbContext context, ILogger<CustomerService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<ApiResponse<List<CustomerDto>>> GetAllAsync()
    {
        try
        {
            var customers = await _context.Customers
                .Where(c => !c.IsDeleted)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new CustomerDto
                {
                    Id = c.Id,
                    Nama = c.Nama,
                    Alamat = c.Alamat,
                    Npwp = c.Npwp,
                    Telp = c.Telp,
                    Email = c.Email,
                    IsActive = c.IsActive,
                    CreatedAt = c.CreatedAt,
                    UpdatedAt = c.UpdatedAt
                })
                .ToListAsync();

            return ApiResponse<List<CustomerDto>>.SuccessResponse(customers, "Customers retrieved successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving customers");
            return ApiResponse<List<CustomerDto>>.ErrorResponse("Failed to retrieve customers", ex.Message);
        }
    }

    public async Task<ApiResponse<PagedApiResponse<CustomerDto>>> GetPagedAsync(int page, int pageSize)
    {
        try
        {
            var query = _context.Customers.Where(c => !c.IsDeleted);
            var totalCount = await query.CountAsync();

            var customers = await query
                .OrderByDescending(c => c.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(c => new CustomerDto
                {
                    Id = c.Id,
                    Nama = c.Nama,
                    Alamat = c.Alamat,
                    Npwp = c.Npwp,
                    Telp = c.Telp,
                    Email = c.Email,
                    IsActive = c.IsActive,
                    CreatedAt = c.CreatedAt,
                    UpdatedAt = c.UpdatedAt
                })
                .ToListAsync();

            var pagedResponse = PagedApiResponse<CustomerDto>.SuccessResponse(
                customers, page, pageSize, totalCount, "Customers retrieved successfully");

            return ApiResponse<PagedApiResponse<CustomerDto>>.SuccessResponse(pagedResponse);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged customers");
            return ApiResponse<PagedApiResponse<CustomerDto>>.ErrorResponse("Failed to retrieve customers", ex.Message);
        }
    }

    public async Task<ApiResponse<CustomerDto>> GetByIdAsync(Guid id)
    {
        try
        {
            var customer = await _context.Customers
                .Where(c => c.Id == id && !c.IsDeleted)
                .Select(c => new CustomerDto
                {
                    Id = c.Id,
                    Nama = c.Nama,
                    Alamat = c.Alamat,
                    Npwp = c.Npwp,
                    Telp = c.Telp,
                    Email = c.Email,
                    IsActive = c.IsActive,
                    CreatedAt = c.CreatedAt,
                    UpdatedAt = c.UpdatedAt
                })
                .FirstOrDefaultAsync();

            if (customer == null)
                return ApiResponse<CustomerDto>.ErrorResponse("Customer not found");

            return ApiResponse<CustomerDto>.SuccessResponse(customer, "Customer retrieved successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving customer {CustomerId}", id);
            return ApiResponse<CustomerDto>.ErrorResponse("Failed to retrieve customer", ex.Message);
        }
    }

    public async Task<ApiResponse<CustomerDto>> CreateAsync(CreateCustomerDto dto, string username)
    {
        try
        {
            var customer = new Customer
            {
                Nama = dto.Nama,
                Alamat = dto.Alamat,
                Npwp = dto.Npwp,
                Telp = dto.Telp,
                Email = dto.Email,
                IsActive = dto.IsActive,
                CreatedBy = username,
                CreatedAt = DateTime.UtcNow
            };

            _context.Customers.Add(customer);
            await _context.SaveChangesAsync();

            var customerDto = new CustomerDto
            {
                Id = customer.Id,
                Nama = customer.Nama,
                Alamat = customer.Alamat,
                Npwp = customer.Npwp,
                Telp = customer.Telp,
                Email = customer.Email,
                IsActive = customer.IsActive,
                CreatedAt = customer.CreatedAt,
                UpdatedAt = customer.UpdatedAt
            };

            return ApiResponse<CustomerDto>.SuccessResponse(customerDto, "Customer created successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating customer");
            return ApiResponse<CustomerDto>.ErrorResponse("Failed to create customer", ex.Message);
        }
    }

    public async Task<ApiResponse<CustomerDto>> UpdateAsync(Guid id, UpdateCustomerDto dto, string username)
    {
        try
        {
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

            if (customer == null)
                return ApiResponse<CustomerDto>.ErrorResponse("Customer not found");

            customer.Nama = dto.Nama;
            customer.Alamat = dto.Alamat;
            customer.Npwp = dto.Npwp;
            customer.Telp = dto.Telp;
            customer.Email = dto.Email;
            customer.IsActive = dto.IsActive;
            customer.UpdatedBy = username;
            customer.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var customerDto = new CustomerDto
            {
                Id = customer.Id,
                Nama = customer.Nama,
                Alamat = customer.Alamat,
                Npwp = customer.Npwp,
                Telp = customer.Telp,
                Email = customer.Email,
                IsActive = customer.IsActive,
                CreatedAt = customer.CreatedAt,
                UpdatedAt = customer.UpdatedAt
            };

            return ApiResponse<CustomerDto>.SuccessResponse(customerDto, "Customer updated successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating customer {CustomerId}", id);
            return ApiResponse<CustomerDto>.ErrorResponse("Failed to update customer", ex.Message);
        }
    }

    public async Task<ApiResponse<bool>> DeleteAsync(Guid id, string username)
    {
        try
        {
            var customer = await _context.Customers
                .FirstOrDefaultAsync(c => c.Id == id && !c.IsDeleted);

            if (customer == null)
                return ApiResponse<bool>.ErrorResponse("Customer not found");

            // Soft delete
            customer.IsDeleted = true;
            customer.DeletedAt = DateTime.UtcNow;
            customer.DeletedBy = username;

            await _context.SaveChangesAsync();

            return ApiResponse<bool>.SuccessResponse(true, "Customer deleted successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting customer {CustomerId}", id);
            return ApiResponse<bool>.ErrorResponse("Failed to delete customer", ex.Message);
        }
    }

    public async Task<ApiResponse<bool>> HardDeleteAsync(Guid id)
    {
        try
        {
            var customer = await _context.Customers.FindAsync(id);

            if (customer == null)
                return ApiResponse<bool>.ErrorResponse("Customer not found");

            _context.Customers.Remove(customer);
            await _context.SaveChangesAsync();

            return ApiResponse<bool>.SuccessResponse(true, "Customer permanently deleted");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error hard deleting customer {CustomerId}", id);
            return ApiResponse<bool>.ErrorResponse("Failed to delete customer", ex.Message);
        }
    }
}
