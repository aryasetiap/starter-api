using Iam.Plugin.Attributes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace starter.api.Controllers;

[ApiController]
[KemenkeuAuthorize]
[Route("[controller]")]
public class CustomerController : ControllerBase
{
    private readonly ICustomerService _customerService;
    private readonly ILogger<CustomerController> _logger;

    public CustomerController(ICustomerService customerService, ILogger<CustomerController> logger)
    {
        _customerService = customerService;
        _logger = logger;
    }

    private string GetUsername()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value 
            ?? User.FindFirst("preferred_username")?.Value 
            ?? "system";
    }

    /// <summary>
    /// Get all customers
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<CustomerDto>>>> GetAll()
    {
        var result = await _customerService.GetAllAsync();
        return Ok(result);
    }

    /// <summary>
    /// Get customers with pagination
    /// </summary>
    [HttpGet("paged")]
    public async Task<ActionResult<ApiResponse<PagedApiResponse<CustomerDto>>>> GetPaged(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10)
    {
        var result = await _customerService.GetPagedAsync(page, pageSize);
        return Ok(result);
    }

    /// <summary>
    /// Get customer by ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponse<CustomerDto>>> GetById(Guid id)
    {
        var result = await _customerService.GetByIdAsync(id);
        
        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    /// <summary>
    /// Create new customer
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<CustomerDto>>> Create([FromBody] CreateCustomerDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<CustomerDto>.ErrorResponse("Invalid input", ModelState));

        var username = GetUsername();
        var result = await _customerService.CreateAsync(dto, username);

        if (!result.Success)
            return BadRequest(result);

        return CreatedAtAction(nameof(GetById), new { id = result.Data?.Id }, result);
    }

    /// <summary>
    /// Update customer
    /// </summary>
    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponse<CustomerDto>>> Update(Guid id, [FromBody] UpdateCustomerDto dto)
    {
        if (!ModelState.IsValid)
            return BadRequest(ApiResponse<CustomerDto>.ErrorResponse("Invalid input", ModelState));

        var username = GetUsername();
        var result = await _customerService.UpdateAsync(id, dto, username);

        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    /// <summary>
    /// Soft delete customer
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponse<bool>>> Delete(Guid id)
    {
        var username = GetUsername();
        var result = await _customerService.DeleteAsync(id, username);

        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }

    /// <summary>
    /// Hard delete customer (admin only)
    /// </summary>
    [HttpDelete("{id}/hard")]
    [KemenkeuAuthorize("starter:customers:hard-delete")]
    public async Task<ActionResult<ApiResponse<bool>>> HardDelete(Guid id)
    {
        var result = await _customerService.HardDeleteAsync(id);

        if (!result.Success)
            return NotFound(result);

        return Ok(result);
    }
}
