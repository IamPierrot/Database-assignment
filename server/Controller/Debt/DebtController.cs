using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using server.Model;
using server.Service;
using System.Security.Claims;

namespace server.Controller.Debt;

[ApiController]
[Authorize]
[Route("debts")]
public class DebtController(ISpendingService spendingService, ILogger<DebtController> logger) : ControllerBase
{
    private readonly ISpendingService _spendingService = spendingService;
    private readonly ILogger<DebtController> _logger = logger;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DebtModel>>> GetMyDebts()
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        return Ok(await _spendingService.GetMyDebtsAsync(userId.Value, HttpContext.RequestAborted));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DebtModel>> GetDebtById(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        var debt = await _spendingService.GetDebtByIdAsync(userId.Value, id, HttpContext.RequestAborted);
        return debt is null ? NotFound(new { message = "Debt not found" }) : Ok(debt);
    }

    [HttpPost]
    public async Task<ActionResult> CreateDebt([FromBody] CreateDebtRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (string.IsNullOrWhiteSpace(request.Name) || request.Amount <= 0 || request.ExpenseId <= 0 || request.CreditorId <= 0 || request.DebtorId <= 0)
        {
            return BadRequest(new { message = "name, amount, expenseId, creditorId, debtorId are required." });
        }

        try
        {
            var debtId = await _spendingService.CreateDebtAsync(userId.Value, request, HttpContext.RequestAborted);
            return Created($"/debts/{debtId}", new { debtId, request.Name, request.Amount, request.ExpenseId, request.CreditorId, request.DebtorId });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult> UpdateDebt(int id, [FromBody] UpdateDebtRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (string.IsNullOrWhiteSpace(request.Name) || request.Amount <= 0 || request.ExpenseId <= 0 || request.CreditorId <= 0 || request.DebtorId <= 0)
        {
            return BadRequest(new { message = "name, amount, expenseId, creditorId, debtorId are required." });
        }

        try
        {
            var updated = await _spendingService.UpdateDebtAsync(userId.Value, id, request, HttpContext.RequestAborted);
            return updated ? NoContent() : NotFound(new { message = "Debt not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> DeleteDebt(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        try
        {
            var deleted = await _spendingService.DeleteDebtAsync(userId.Value, id, HttpContext.RequestAborted);
            return deleted ? NoContent() : NotFound(new { message = "Debt not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpGet("{id:int}/settlements")]
    public async Task<ActionResult<IEnumerable<SettlementModel>>> GetSettlements(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        return Ok(await _spendingService.GetSettlementsByDebtAsync(userId.Value, id, HttpContext.RequestAborted));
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

        _logger.LogError(ex, "Database error while handling debt request.");
        return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Internal server error" });
    }
}