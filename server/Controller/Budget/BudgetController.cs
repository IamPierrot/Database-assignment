using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using server.Model;
using server.Service;
using System.Security.Claims;

namespace server.Controller.Budget;

[ApiController]
[Authorize]
[Route("budgets")]
public class BudgetController(IBudgetService budgetService, ILogger<BudgetController> logger) : ControllerBase
{
    private readonly IBudgetService _budgetService = budgetService;
    private readonly ILogger<BudgetController> _logger = logger;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<BudgetModel>>> GetBudgets()
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        return Ok(await _budgetService.GetAllBudgetsAsync(userId.Value, HttpContext.RequestAborted));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<BudgetModel>> GetBudgetById(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Invalid budget id." });
        }

        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        var budget = await _budgetService.GetBudgetByIdAsync(userId.Value, id, HttpContext.RequestAborted);
        return budget is null ? NotFound(new { message = "Budget not found" }) : Ok(budget);
    }

    [HttpPost]
    public async Task<ActionResult> CreateBudget([FromBody] CreateBudgetRequest request)
    {
        if (request.LimitAmount <= 0)
        {
            return BadRequest(new { message = "limitAmount must be greater than 0." });
        }

        if (!IsValidPeriod(request.Period))
        {
            return BadRequest(new { message = "period must be one of: daily, weekly, monthly, yearly." });
        }

        try
        {
            var budgetId = await _budgetService.CreateBudgetAsync(request, HttpContext.RequestAborted);
            return Created($"/budgets/{budgetId}", new { budgetId, request.LimitAmount, period = request.Period.Trim().ToLowerInvariant() });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult> UpdateBudget(int id, [FromBody] UpdateBudgetRequest request)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Invalid budget id." });
        }

        if (request.LimitAmount <= 0)
        {
            return BadRequest(new { message = "limitAmount must be greater than 0." });
        }

        if (!IsValidPeriod(request.Period))
        {
            return BadRequest(new { message = "period must be one of: daily, weekly, monthly, yearly." });
        }

        try
        {
            var updated = await _budgetService.UpdateBudgetAsync(id, request, HttpContext.RequestAborted);
            return updated ? NoContent() : NotFound(new { message = "Budget not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> DeleteBudget(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Invalid budget id." });
        }

        try
        {
            var deleted = await _budgetService.DeleteBudgetAsync(id, HttpContext.RequestAborted);
            return deleted ? NoContent() : NotFound(new { message = "Budget not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    private static bool IsValidPeriod(string period)
    {
        var normalizedPeriod = period.Trim().ToLowerInvariant();
        return normalizedPeriod is "daily" or "weekly" or "monthly" or "yearly";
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

        _logger.LogError(ex, "Database error while handling budget request.");
        return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Internal server error" });
    }
}