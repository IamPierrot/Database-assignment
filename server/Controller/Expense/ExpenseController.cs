using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using server.Model;
using server.Service;
using System.Security.Claims;

namespace server.Controller.Expense;

[ApiController]
[Authorize]
[Route("expenses")]
public class ExpenseController(ISpendingService spendingService, ILogger<ExpenseController> logger) : ControllerBase
{
    private readonly ISpendingService _spendingService = spendingService;
    private readonly ILogger<ExpenseController> _logger = logger;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ExpenseModel>>> GetMyExpenses()
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        return Ok(await _spendingService.GetMyExpensesAsync(userId.Value, HttpContext.RequestAborted));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ExpenseModel>> GetExpenseById(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        var expense = await _spendingService.GetExpenseByIdAsync(userId.Value, id, HttpContext.RequestAborted);
        return expense is null ? NotFound(new { message = "Expense not found" }) : Ok(expense);
    }

    [HttpPost]
    public async Task<ActionResult> CreateExpense([FromBody] CreateExpenseRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (string.IsNullOrWhiteSpace(request.Title) || request.TotalAmount <= 0 || request.GroupId <= 0 || request.PayerId <= 0)
        {
            return BadRequest(new { message = "title, totalAmount, groupId, payerId are required." });
        }

        try
        {
            var expenseId = await _spendingService.CreateExpenseAsync(userId.Value, request, HttpContext.RequestAborted);
            return Created($"/expenses/{expenseId}", new { expenseId, request.Title, request.Note, request.Date, request.TotalAmount, request.GroupId, request.PayerId, request.Splits });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult> UpdateExpense(int id, [FromBody] UpdateExpenseRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (string.IsNullOrWhiteSpace(request.Title) || request.TotalAmount <= 0 || request.GroupId <= 0 || request.PayerId <= 0)
        {
            return BadRequest(new { message = "title, totalAmount, groupId, payerId are required." });
        }

        try
        {
            var updated = await _spendingService.UpdateExpenseAsync(userId.Value, id, request, HttpContext.RequestAborted);
            return updated ? NoContent() : NotFound(new { message = "Expense not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> DeleteExpense(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        try
        {
            var deleted = await _spendingService.DeleteExpenseAsync(userId.Value, id, HttpContext.RequestAborted);
            return deleted ? NoContent() : NotFound(new { message = "Expense not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpGet("{id:int}/splits")]
    public async Task<ActionResult<IEnumerable<ExpenseSplitModel>>> GetExpenseSplits(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        return Ok(await _spendingService.GetExpenseSplitsAsync(userId.Value, id, HttpContext.RequestAborted));
    }

    [HttpPut("{id:int}/splits")]
    public async Task<ActionResult> ReplaceExpenseSplits(int id, [FromBody] List<CreateExpenseSplitRequest> splits)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (splits is null || splits.Count == 0)
        {
            return BadRequest(new { message = "splits is required." });
        }

        try
        {
            var replaced = await _spendingService.ReplaceExpenseSplitsAsync(userId.Value, id, splits, HttpContext.RequestAborted);
            return replaced ? NoContent() : NotFound(new { message = "Expense not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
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

        _logger.LogError(ex, "Database error while handling expense request.");
        return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Internal server error" });
    }
}