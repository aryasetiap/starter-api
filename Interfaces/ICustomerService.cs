namespace starter.api.Interfaces;

/// <summary>
/// Customer service interface
/// </summary>
public interface ICustomerService
{
    Task<ApiResponse<List<CustomerDto>>> GetAllAsync();
    Task<ApiResponse<PagedApiResponse<CustomerDto>>> GetPagedAsync(int page, int pageSize);
    Task<ApiResponse<CustomerDto>> GetByIdAsync(Guid id);
    Task<ApiResponse<CustomerDto>> CreateAsync(CreateCustomerDto dto, string username);
    Task<ApiResponse<CustomerDto>> UpdateAsync(Guid id, UpdateCustomerDto dto, string username);
    Task<ApiResponse<bool>> DeleteAsync(Guid id, string username);
    Task<ApiResponse<bool>> HardDeleteAsync(Guid id);
}
