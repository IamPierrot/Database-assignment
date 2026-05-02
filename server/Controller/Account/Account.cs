using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using server.Model;
using server.Service;
using System.Security.Claims;

namespace server.Controller.Account;

[ApiController]
[Authorize]
[Route("accounts")]
public class AccountController(IAccountService accountService, ILogger<AccountController> logger) : ControllerBase
{
    private readonly IAccountService _accountService = accountService;
    private readonly ILogger<AccountController> _logger = logger;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<AccountModel>>> GetAllAccounts()
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        return Ok(await _accountService.GetAllAccountsAsync(userId.Value, HttpContext.RequestAborted));
    }

    [HttpGet("types")]
    public async Task<ActionResult<IEnumerable<AccountTypeModel>>> GetAccountTypes()
    {
        try
        {
            var types = await _accountService.GetAccountTypesAsync(HttpContext.RequestAborted);
            return Ok(types);
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<AccountModel>> GetAccountById(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        var account = await _accountService.GetAccountByIdAsync(userId.Value, id, HttpContext.RequestAborted);
        if (account is null)
        {
            return NotFound(new { message = "Account not found" });
        }

        return Ok(account);
    }

    [HttpPost]
    public async Task<ActionResult> CreateAccount([FromBody] CreateAccountRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (string.IsNullOrWhiteSpace(request.AccountName))
        {
            return BadRequest(new { message = "accountName is required." });
        }

        if (request.AccTypeId <= 0)
        {
            return BadRequest(new { message = "accTypeId is required." });
        }

        try
        {
            var accountId = await _accountService.CreateAccountAsync(userId.Value, request, HttpContext.RequestAborted);
            return Created($"/accounts/{accountId}", new
            {
                accountId,
                request.AccountName,
                userId = userId.Value,
                request.AccTypeId
            });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult> UpdateAccount(int id, [FromBody] UpdateAccountRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (id <= 0)
        {
            return BadRequest(new { message = "Invalid account id." });
        }

        if (string.IsNullOrWhiteSpace(request.AccountName))
        {
            return BadRequest(new { message = "accountName is required." });
        }

        if (request.AccTypeId <= 0)
        {
            return BadRequest(new { message = "accTypeId is required." });
        }

        try
        {
            var updated = await _accountService.UpdateAccountAsync(userId.Value, id, request, HttpContext.RequestAborted);
            if (!updated)
            {
                return NotFound(new { message = "Account not found" });
            }

            return NoContent();
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> DeleteAccount(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (id <= 0)
        {
            return BadRequest(new { message = "Invalid account id." });
        }

        try
        {
            var deleted = await _accountService.DeleteAccountAsync(userId.Value, id, HttpContext.RequestAborted);
            if (!deleted)
            {
                return NotFound(new { message = "Account not found" });
            }

            return NoContent();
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

        _logger.LogError(ex, "Database error while handling account request.");
        return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Internal server error" });
    }
}