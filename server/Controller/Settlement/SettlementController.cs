using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using server.Model;
using server.Service;
using System.Security.Claims;

namespace server.Controller.Settlement;

[ApiController]
[Authorize]
[Route("settlements")]
public class SettlementController(ISpendingService spendingService, ILogger<SettlementController> logger) : ControllerBase
{
    private readonly ISpendingService _spendingService = spendingService;
    private readonly ILogger<SettlementController> _logger = logger;

    [HttpPost]
    public async Task<ActionResult> CreateSettlement([FromBody] CreateSettlementRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (request.Amount <= 0 || request.DebtId <= 0)
        {
            return BadRequest(new { message = "amount and debtId are required." });
        }

        try
        {
            var settlementId = await _spendingService.CreateSettlementAsync(userId.Value, request, HttpContext.RequestAborted);
            return Created($"/settlements/{settlementId}", new { settlementId, request.Date, request.Amount, request.Note, request.DebtId });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult> UpdateSettlement(int id, [FromBody] UpdateSettlementRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (request.Amount <= 0 || request.DebtId <= 0)
        {
            return BadRequest(new { message = "amount and debtId are required." });
        }

        try
        {
            var updated = await _spendingService.UpdateSettlementAsync(userId.Value, id, request, HttpContext.RequestAborted);
            return updated ? NoContent() : NotFound(new { message = "Settlement not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> DeleteSettlement(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        try
        {
            var deleted = await _spendingService.DeleteSettlementAsync(userId.Value, id, HttpContext.RequestAborted);
            return deleted ? NoContent() : NotFound(new { message = "Settlement not found" });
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

        _logger.LogError(ex, "Database error while handling settlement request.");
        return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Internal server error" });
    }
}