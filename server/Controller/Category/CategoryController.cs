using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using server.Model;
using server.Service;
using System.Security.Claims;

namespace server.Controller.Category;

[ApiController]
[Authorize]
[Route("categories")]
public class CategoryController(ICategoryService categoryService, ILogger<CategoryController> logger) : ControllerBase
{
    private readonly ICategoryService _categoryService = categoryService;
    private readonly ILogger<CategoryController> _logger = logger;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoryModel>>> GetMyCategories()
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        return Ok(await _categoryService.GetMyCategoriesAsync(userId.Value, HttpContext.RequestAborted));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CategoryModel>> GetCategoryById(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        var category = await _categoryService.GetCategoryByIdAsync(userId.Value, id, HttpContext.RequestAborted);
        return category is null ? NotFound(new { message = "Category not found" }) : Ok(category);
    }

    [HttpPost]
    public async Task<ActionResult> CreateCategory([FromBody] CreateCategoryRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (string.IsNullOrWhiteSpace(request.CategoryName))
        {
            return BadRequest(new { message = "categoryName is required." });
        }

        try
        {
            var categoryId = await _categoryService.CreateCategoryAsync(userId.Value, request, HttpContext.RequestAborted);
            return Created($"/categories/{categoryId}", new { categoryId, request.CategoryName, request.Icon, request.BudgetId });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult> UpdateCategory(int id, [FromBody] UpdateCategoryRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (string.IsNullOrWhiteSpace(request.CategoryName))
        {
            return BadRequest(new { message = "categoryName is required." });
        }

        try
        {
            var updated = await _categoryService.UpdateCategoryAsync(userId.Value, id, request, HttpContext.RequestAborted);
            return updated ? NoContent() : NotFound(new { message = "Category not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> DeleteCategory(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        try
        {
            var deleted = await _categoryService.DeleteCategoryAsync(userId.Value, id, HttpContext.RequestAborted);
            return deleted ? NoContent() : NotFound(new { message = "Category not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpGet("{id:int}/types")]
    public async Task<ActionResult<IEnumerable<CategoryTypeModel>>> GetCategoryTypes(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        return Ok(await _categoryService.GetCategoryTypesAsync(userId.Value, id, HttpContext.RequestAborted));
    }

    [HttpPost("{id:int}/types")]
    public async Task<ActionResult> CreateCategoryType(int id, [FromBody] CreateCategoryTypeRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (string.IsNullOrWhiteSpace(request.TypeName))
        {
            return BadRequest(new { message = "typeName is required." });
        }

        try
        {
            var cateTypeId = await _categoryService.CreateCategoryTypeAsync(userId.Value, id, request, HttpContext.RequestAborted);
            return Created($"/categories/{id}/types/{cateTypeId}", new { cateTypeId, request.TypeName, request.Description, categoryId = id });
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Category not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpPut("types/{cateTypeId:int}")]
    public async Task<ActionResult> UpdateCategoryType(int cateTypeId, [FromBody] UpdateCategoryTypeRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (string.IsNullOrWhiteSpace(request.TypeName))
        {
            return BadRequest(new { message = "typeName is required." });
        }

        try
        {
            var updated = await _categoryService.UpdateCategoryTypeAsync(userId.Value, cateTypeId, request, HttpContext.RequestAborted);
            return updated ? NoContent() : NotFound(new { message = "Category type not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpDelete("types/{cateTypeId:int}")]
    public async Task<ActionResult> DeleteCategoryType(int cateTypeId)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        try
        {
            var deleted = await _categoryService.DeleteCategoryTypeAsync(userId.Value, cateTypeId, HttpContext.RequestAborted);
            return deleted ? NoContent() : NotFound(new { message = "Category type not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    private int? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        return int.TryParse(userIdClaim, out var userId) ? userId : null;
    }

    private ActionResult HandleDbException(MySqlException ex)
    {
        if (ex.SqlState == "45000")
        {
            return BadRequest(new { message = ex.Message });
        }

        _logger.LogError(ex, "Database error while handling category request.");
        return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Internal server error" });
    }
}