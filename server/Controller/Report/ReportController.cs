using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using server.Model;
using server.Service;
using System.Security.Claims;

namespace server.Controller.Report;

[ApiController]
[Authorize]
[Route("reports")]
public class ReportController(IReportService reportService, ILogger<ReportController> logger) : ControllerBase
{
    private readonly IReportService _reportService = reportService;
    private readonly ILogger<ReportController> _logger = logger;

    [HttpGet("expense-splits")]
    public async Task<ActionResult<IEnumerable<UserExpenseSplitReportItem>>> GetExpenseSplitsReport(
        [FromQuery] int groupId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (groupId <= 0)
        {
            return BadRequest(new { message = "groupId must be greater than 0." });
        }

        if (fromDate == default || toDate == default)
        {
            return BadRequest(new { message = "fromDate and toDate are required (yyyy-MM-dd)." });
        }

        if (fromDate.Date > toDate.Date)
        {
            return BadRequest(new { message = "fromDate must be before or equal to toDate." });
        }

        try
        {
            var data = await _reportService.GetUserExpenseSplitsByGroupAndDateAsync(
                userId.Value,
                groupId,
                fromDate,
                toDate,
                HttpContext.RequestAborted);

            return Ok(data);
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpGet("debt-summary")]
    public async Task<ActionResult<IEnumerable<DebtSummaryReportItem>>> GetDebtSummaryReport(
        [FromQuery] decimal minRemainingAmount,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (minRemainingAmount < 0)
        {
            return BadRequest(new { message = "minRemainingAmount must be greater than or equal to 0." });
        }

        if (fromDate == default || toDate == default)
        {
            return BadRequest(new { message = "fromDate and toDate are required (yyyy-MM-dd)." });
        }

        if (fromDate.Date > toDate.Date)
        {
            return BadRequest(new { message = "fromDate must be before or equal to toDate." });
        }

        try
        {
            var data = await _reportService.GetDebtSummaryByCreditorAsync(
                userId.Value,
                minRemainingAmount,
                fromDate,
                toDate,
                HttpContext.RequestAborted);

            return Ok(data);
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpGet("spending-by-category")]
    public async Task<ActionResult<IEnumerable<SpendingByCategoryItem>>> GetSpendingByCategory(
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (fromDate == default || toDate == default)
        {
            return BadRequest(new { message = "fromDate and toDate are required (yyyy-MM-dd)." });
        }

        if (fromDate.Date > toDate.Date)
        {
            return BadRequest(new { message = "fromDate must be before or equal to toDate." });
        }

        try
        {
            var data = await _reportService.GetSpendingByCategoryAsync(
                userId.Value,
                fromDate,
                toDate,
                HttpContext.RequestAborted);

            return Ok(data);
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

        _logger.LogError(ex, "Database error while handling report request.");
        return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Internal server error" });
    }
}