using Iam.Plugin.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace starter.api.Controllers;

[ApiController]
[KemenkeuAuthorize]
[Route("[controller]")]
public class ProductController : ControllerBase
{
    private readonly IProductService _productService;
    private readonly ILogger<ProductController> _logger;

    public ProductController(IProductService productService, ILogger<ProductController> logger)
    {
        _productService = productService;
        _logger = logger;
    }

    private string GetUsername()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
            ?? User.FindFirst("preferred_username")?.Value 
            ?? "system";
    }

    /// <summary>
    /// Get all products
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<ProductDto>>>> GetAll()
    {
        var result = await _productService.GetAllAsync();
        return Ok(result);
    }

    /// <summary>
    /// Get products with pagination
    /// </summary>
    [HttpGet("paged")]
    public async Task<ActionResult<ApiResponse<PagedApiResponse<ProductDto>>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _productService.GetPagedAsync(page, pageSize);
        return Ok(result);
    }

    /// <summary>
    /// Get product by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> GetById(Guid id)
    {
        var result = await _productService.GetByIdAsync(id);
        
        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    /// <summary>
    /// Create new product
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<ProductDto>>> Create([FromBody] CreateProductDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<ProductDto>.ErrorResponse("Invalid input", ModelState));

        var username = GetUsername();
        var result = await _productService.CreateAsync(dto, username);

        if (!result.Success)
            return BadRequest(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data?.Id }, result);
    }

    /// <summary>
    /// Update product
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponse<ProductDto>>> Update(Guid id, [FromBody] UpdateProductDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<ProductDto>.ErrorResponse("Invalid input", ModelState));

        var username = GetUsername();
        var result = await _productService.UpdateAsync(id, dto, username);

        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    /// <summary>
    /// Soft delete product
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(Guid id)
    {
        var username = GetUsername();
        var result = await _productService.DeleteAsync(id, username);

        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    /// <summary>
    /// Hard delete product (admin only)
    /// </summary>
    [HttpDelete("{id}/hard")]
    [KemenkeuAuthorize("starter:products:hard-delete")]
    public async Task<ActionResult<ApiResponse<bool>>> HardDelete(Guid id)
    {
        var result = await _productService.HardDeleteAsync(id);

        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }
}
