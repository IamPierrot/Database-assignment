using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using server.Model;
using server.Service;
using System.Security.Claims;

namespace server.Controller.Transaction;

[ApiController]
[Authorize]
[Route("transactions")]
public class TransactionController(ITransactionService transactionService, ILogger<TransactionController> logger) : ControllerBase
{
    private readonly ITransactionService _transactionService = transactionService;
    private readonly ILogger<TransactionController> _logger = logger;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TransactionModel>>> GetAllTransactions()
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        return Ok(await _transactionService.GetAllTransactionsAsync(userId.Value, HttpContext.RequestAborted));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TransactionModel>> GetTransactionById(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        var transaction = await _transactionService.GetTransactionByIdAsync(userId.Value, id, HttpContext.RequestAborted);
        if (transaction is null)
        {
            return NotFound(new { message = "Transaction not found" });
        }

        return Ok(transaction);
    }

    [HttpPost]
    public async Task<ActionResult> CreateTransaction([FromBody] CreateTransactionRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (request.AccountId <= 0)
        {
            return BadRequest(new { message = "accountId is required." });
        }

        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "amount must be greater than 0." });
        }

        if (!IsValidTransactionType(request.TransType))
        {
            return BadRequest(new { message = "transType must be income or expense." });
        }

        var transactionDate = request.Date ?? DateTime.Today;

        try
        {
            var transactionId = await _transactionService.CreateTransactionAsync(userId.Value, request, HttpContext.RequestAborted);

            return Created($"/transactions/{transactionId}", new
            {
                transactionId,
                request.Note,
                request.Amount,
                date = transactionDate,
                request.TransType,
                request.AccountId
            });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Account not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult> UpdateTransaction(int id, [FromBody] UpdateTransactionRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (id <= 0)
        {
            return BadRequest(new { message = "Invalid transaction id." });
        }

        if (request.AccountId <= 0)
        {
            return BadRequest(new { message = "accountId is required." });
        }

        if (request.Amount <= 0)
        {
            return BadRequest(new { message = "amount must be greater than 0." });
        }

        if (!IsValidTransactionType(request.TransType))
        {
            return BadRequest(new { message = "transType must be income or expense." });
        }

        var transactionDate = request.Date ?? DateTime.Today;

        try
        {
            var updated = await _transactionService.UpdateTransactionAsync(userId.Value, id, request, HttpContext.RequestAborted);
            if (!updated)
            {
                return NotFound(new { message = "Transaction not found" });
            }

            return NoContent();
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Account not found" });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> DeleteTransaction(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (id <= 0)
        {
            return BadRequest(new { message = "Invalid transaction id." });
        }

        try
        {
            var deleted = await _transactionService.DeleteTransactionAsync(userId.Value, id, HttpContext.RequestAborted);
            if (!deleted)
            {
                return NotFound(new { message = "Transaction not found" });
            }

            return NoContent();
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new { message = "Account not found" });
        }
    }

    [HttpGet("{transactionId:int}/categories")]
    public async Task<ActionResult<IEnumerable<TransactionCategoryTypeModel>>> GetTransactionCategories(int transactionId)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        var categories = await _transactionService.GetTransactionCategoriesAsync(userId.Value, transactionId, HttpContext.RequestAborted);
        if (categories is null)
        {
            return NotFound(new { message = "Transaction not found" });
        }
        return Ok(categories);
    }

    [HttpPost("{transactionId:int}/categories/{cateTypeId:int}")]
    public async Task<ActionResult> AssignCategoryToTransaction(int transactionId, int cateTypeId)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        try
        {
            var result = await _transactionService.AssignCategoryToTransactionAsync(userId.Value, transactionId, cateTypeId, HttpContext.RequestAborted);
            return result switch
            {
                TransactionCategoryMutationResult.Success => NoContent(),
                TransactionCategoryMutationResult.Conflict => Conflict(new { message = "Category type already assigned to this transaction" }),
                _ => NotFound(new { message = "Transaction or category type not found" })
            };
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpDelete("{transactionId:int}/categories/{cateTypeId:int}")]
    public async Task<ActionResult> UnassignCategoryFromTransaction(int transactionId, int cateTypeId)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        try
        {
            var result = await _transactionService.UnassignCategoryFromTransactionAsync(userId.Value, transactionId, cateTypeId, HttpContext.RequestAborted);
            return result switch
            {
                TransactionCategoryMutationResult.Success => NoContent(),
                _ => NotFound(new { message = "Transaction category assignment not found" })
            };
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    private static bool IsValidTransactionType(string transType)
    {
        return string.Equals(transType, "income", StringComparison.OrdinalIgnoreCase)
            || string.Equals(transType, "expense", StringComparison.OrdinalIgnoreCase);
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

        _logger.LogError(ex, "Database error while handling transaction request.");
        return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Internal server error" });
    }
}