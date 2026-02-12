namespace starter.api.Interfaces;

/// <summary>
/// Product service interface
/// </summary>
public interface IProductService
{
    Task<ApiResponse<List<ProductDto>>> GetAllAsync();
    Task<ApiResponse<PagedApiResponse<ProductDto>>> GetPagedAsync(int page, int pageSize);
    Task<ApiResponse<ProductDto>> GetByIdAsync(Guid id);
    Task<ApiResponse<ProductDto>> CreateAsync(CreateProductDto dto, string username);
    Task<ApiResponse<ProductDto>> UpdateAsync(Guid id, UpdateProductDto dto, string username);
    Task<ApiResponse<bool>> DeleteAsync(Guid id, string username);
    Task<ApiResponse<bool>> HardDeleteAsync(Guid id);
}
