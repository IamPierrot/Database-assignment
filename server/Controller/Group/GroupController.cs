using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using server.Model;
using server.Service;
using System.Security.Claims;

namespace server.Controller.Group;

[ApiController]
[Authorize]
[Route("groups")]
public class GroupController(IGroupService groupService, ISpendingService spendingService, ILogger<GroupController> logger) : ControllerBase
{
    private readonly IGroupService _groupService = groupService;
    private readonly ISpendingService _spendingService = spendingService;
    private readonly ILogger<GroupController> _logger = logger;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<GroupModel>>> GetMyGroups()
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        return Ok(await _groupService.GetMyGroupsAsync(userId.Value, HttpContext.RequestAborted));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<GroupModel>> GetGroupById(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        var group = await _groupService.GetGroupByIdAsync(userId.Value, id, HttpContext.RequestAborted);
        return group is null ? NotFound(new { message = "Group not found" }) : Ok(group);
    }

    [HttpPost]
    public async Task<ActionResult> CreateGroup([FromBody] CreateGroupRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (string.IsNullOrWhiteSpace(request.GroupName))
        {
            return BadRequest(new { message = "groupName is required." });
        }

        try
        {
            var groupId = await _groupService.CreateGroupAsync(userId.Value, request, HttpContext.RequestAborted);
            return Created($"/groups/{groupId}", new { groupId, request.GroupName, request.Description });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult> UpdateGroup(int id, [FromBody] UpdateGroupRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (string.IsNullOrWhiteSpace(request.GroupName))
        {
            return BadRequest(new { message = "groupName is required." });
        }

        try
        {
            var updated = await _groupService.UpdateGroupAsync(userId.Value, id, request, HttpContext.RequestAborted);
            return updated ? NoContent() : NotFound(new { message = "Group not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> DeleteGroup(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        try
        {
            var deleted = await _groupService.DeleteGroupAsync(userId.Value, id, HttpContext.RequestAborted);
            return deleted ? NoContent() : NotFound(new { message = "Group not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpPost("{id:int}/join")]
    public async Task<ActionResult> JoinGroup(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        var joined = await _groupService.JoinGroupAsync(userId.Value, id, HttpContext.RequestAborted);
        return joined ? NoContent() : NotFound(new { message = "Group not found" });
    }

    [HttpDelete("{id:int}/join")]
    public async Task<ActionResult> LeaveGroup(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        var left = await _groupService.LeaveGroupAsync(userId.Value, id, HttpContext.RequestAborted);
        return left ? NoContent() : NotFound(new { message = "Membership not found" });
    }

    [HttpGet("{id:int}/members")]
    public async Task<ActionResult<IEnumerable<GroupMemberModel>>> GetMembers(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        return Ok(await _groupService.GetMembersAsync(userId.Value, id, HttpContext.RequestAborted));
    }

    [HttpPost("{id:int}/members")]
    public async Task<ActionResult> AddMember(int id, [FromBody] AddGroupMemberRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        if (string.IsNullOrWhiteSpace(request.Username))
        {
            return BadRequest(new { message = "username is required." });
        }

        try
        {
            var added = await _groupService.AddMemberAsync(userId.Value, id, request.Username, HttpContext.RequestAborted);
            return added ? NoContent() : NotFound(new { message = "User or group not found" });
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpGet("{id:int}/expenses")]
    public async Task<ActionResult<IEnumerable<GroupExpenseItemModel>>> GetExpenses(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        return Ok(await _spendingService.GetGroupExpensesAsync(userId.Value, id, HttpContext.RequestAborted));
    }

    [HttpGet("{id:int}/debts")]
    public async Task<ActionResult<IEnumerable<GroupDebtItemModel>>> GetDebts(int id)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        return Ok(await _spendingService.GetGroupDebtsAsync(userId.Value, id, HttpContext.RequestAborted));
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

        _logger.LogError(ex, "Database error while handling group request.");
        return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Internal server error" });
    }
}