using Iam.Plugin.Services;

namespace starter.api.Services;

/// <summary>
/// Product service implementation.
/// Demonstrates <b>scope filtering</b> via <c>.ApplyScope()</c> — the extension pushes
/// WHERE clauses into the database query so only authorized rows are fetched.
/// </summary>
public class ProductService : IProductService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ProductService> _logger;
    private readonly IKemenkeuScopeContext _scopeContext;

    public ProductService(
        ApplicationDbContext context,
        ILogger<ProductService> logger,
        IKemenkeuScopeContext scopeContext)
    {
        _context = context;
        _logger = logger;
        _scopeContext = scopeContext;
    }

    public async Task<ApiResponse<List<ProductDto>>> GetAllAsync()
    {
        try
        {
            // Pre-processing: fetch user scopes and push filtering into SQL
            var scopes = await _scopeContext.GetScopesAsync();

            var products = await _context.Products
                .Where(p => !p.IsDeleted)
                .Select(p => new ProductDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    Stock = p.Stock,
                    Category = p.Category,
                    Sku = p.Sku,
                    IsActive = p.IsActive,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt
                })
                .ApplyScope(scopes) // → SQL WHERE category IN (...)
                .OrderByDescending(p => p.CreatedAt)
                .ToListAsync();

            return ApiResponse<List<ProductDto>>.SuccessResponse(products, "Products retrieved successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving products");
            return ApiResponse<List<ProductDto>>.ErrorResponse("Failed to retrieve products", ex.Message);
        }
    }

    public async Task<ApiResponse<PagedApiResponse<ProductDto>>> GetPagedAsync(int page, int pageSize)
    {
        try
        {
            // Pre-processing: fetch user scopes and push filtering into SQL
            var scopes = await _scopeContext.GetScopesAsync();

            var baseQuery = _context.Products
                .Where(p => !p.IsDeleted)
                .Select(p => new ProductDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    Stock = p.Stock,
                    Category = p.Category,
                    Sku = p.Sku,
                    IsActive = p.IsActive,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt
                })
                .ApplyScope(scopes); // → SQL WHERE category IN (...)

            var totalCount = await baseQuery.CountAsync();

            var products = await baseQuery
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var pagedResponse = PagedApiResponse<ProductDto>.SuccessResponse(
                products, page, pageSize, totalCount, "Products retrieved successfully");

            return ApiResponse<PagedApiResponse<ProductDto>>.SuccessResponse(pagedResponse);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving paged products");
            return ApiResponse<PagedApiResponse<ProductDto>>.ErrorResponse("Failed to retrieve products", ex.Message);
        }
    }

    public async Task<ApiResponse<ProductDto>> GetByIdAsync(Guid id)
    {
        try
        {
            var product = await _context.Products
                .Where(p => p.Id == id && !p.IsDeleted)
                .Select(p => new ProductDto
                {
                    Id = p.Id,
                    Name = p.Name,
                    Description = p.Description,
                    Price = p.Price,
                    Stock = p.Stock,
                    Category = p.Category,
                    Sku = p.Sku,
                    IsActive = p.IsActive,
                    CreatedAt = p.CreatedAt,
                    UpdatedAt = p.UpdatedAt
                })
                .FirstOrDefaultAsync();

            if (product == null)
                return ApiResponse<ProductDto>.ErrorResponse("Product not found");

            return ApiResponse<ProductDto>.SuccessResponse(product, "Product retrieved successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving product {ProductId}", id);
            return ApiResponse<ProductDto>.ErrorResponse("Failed to retrieve product", ex.Message);
        }
    }

    public async Task<ApiResponse<ProductDto>> CreateAsync(CreateProductDto dto, string username)
    {
        try
        {
            var product = new Product
            {
                Name = dto.Name,
                Description = dto.Description,
                Price = dto.Price,
                Stock = dto.Stock,
                Category = dto.Category,
                Sku = dto.Sku,
                IsActive = dto.IsActive,
                CreatedBy = username,
                CreatedAt = DateTime.UtcNow
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            var productDto = new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                Stock = product.Stock,
                Category = product.Category,
                Sku = product.Sku,
                IsActive = product.IsActive,
                CreatedAt = product.CreatedAt,
                UpdatedAt = product.UpdatedAt
            };

            return ApiResponse<ProductDto>.SuccessResponse(productDto, "Product created successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating product");
            return ApiResponse<ProductDto>.ErrorResponse("Failed to create product", ex.Message);
        }
    }

    public async Task<ApiResponse<ProductDto>> UpdateAsync(Guid id, UpdateProductDto dto, string username)
    {
        try
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (product == null)
                return ApiResponse<ProductDto>.ErrorResponse("Product not found");

            product.Name = dto.Name;
            product.Description = dto.Description;
            product.Price = dto.Price;
            product.Stock = dto.Stock;
            product.Category = dto.Category;
            product.Sku = dto.Sku;
            product.IsActive = dto.IsActive;
            product.UpdatedBy = username;
            product.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            var productDto = new ProductDto
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                Stock = product.Stock,
                Category = product.Category,
                Sku = product.Sku,
                IsActive = product.IsActive,
                CreatedAt = product.CreatedAt,
                UpdatedAt = product.UpdatedAt
            };

            return ApiResponse<ProductDto>.SuccessResponse(productDto, "Product updated successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating product {ProductId}", id);
            return ApiResponse<ProductDto>.ErrorResponse("Failed to update product", ex.Message);
        }
    }

    public async Task<ApiResponse<bool>> DeleteAsync(Guid id, string username)
    {
        try
        {
            var product = await _context.Products
                .FirstOrDefaultAsync(p => p.Id == id && !p.IsDeleted);

            if (product == null)
                return ApiResponse<bool>.ErrorResponse("Product not found");

            // Soft delete
            product.IsDeleted = true;
            product.DeletedAt = DateTime.UtcNow;
            product.DeletedBy = username;

            await _context.SaveChangesAsync();

            return ApiResponse<bool>.SuccessResponse(true, "Product deleted successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting product {ProductId}", id);
            return ApiResponse<bool>.ErrorResponse("Failed to delete product", ex.Message);
        }
    }

    public async Task<ApiResponse<bool>> HardDeleteAsync(Guid id)
    {
        try
        {
            var product = await _context.Products.FindAsync(id);

            if (product == null)
                return ApiResponse<bool>.ErrorResponse("Product not found");

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return ApiResponse<bool>.SuccessResponse(true, "Product permanently deleted");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error hard deleting product {ProductId}", id);
            return ApiResponse<bool>.ErrorResponse("Failed to delete product", ex.Message);
        }
    }
}
