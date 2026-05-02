using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using server.Model;
using server.Service;
using System.Text.RegularExpressions;

namespace server.Controller.User;


[ApiController]
[Authorize]
[Route("users")]
public partial class UserController(IMySqlConnectionFactory connectionFactory, ILogger<UserController> logger) : ControllerBase
{
    private readonly IMySqlConnectionFactory _connectionFactory = connectionFactory;
    private readonly ILogger<UserController> _logger = logger;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserModel>>> GetAllUsers()
    {
        var users = new List<UserModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        const string sql = @"
            SELECT user_id, username, email, password, avatar, user_phone
            FROM `user`;";

        await using var command = new MySqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();

        while (await reader.ReadAsync())
        {
            var avatarOrdinal = reader.GetOrdinal("avatar");
            var userPhoneOrdinal = reader.GetOrdinal("user_phone");

            users.Add(new UserModel
            {
                UserId = reader.GetInt32("user_id"),
                Username = reader.GetString("username"),
                Email = reader.GetString("email"),
                Password = reader.GetString("password"),
                Avatar = reader.IsDBNull(avatarOrdinal) ? null : reader.GetString(avatarOrdinal),
                UserPhone = reader.IsDBNull(userPhoneOrdinal) ? null : reader.GetString(userPhoneOrdinal)
            });
        }

        return Ok(users);
    }

    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<UserLookupModel>>> SearchUsers([FromQuery] string? query)
    {
        var users = new List<UserLookupModel>();

        var term = query?.Trim();
        if (string.IsNullOrWhiteSpace(term))
        {
            return Ok(users);
        }

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        const string sql = @"
            SELECT user_id, username, email
            FROM `user`
            WHERE username LIKE @term OR email LIKE @term
            ORDER BY username
            LIMIT 8;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@term", $"%{term}%");

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            users.Add(new UserLookupModel
            {
                UserId = reader.GetInt32("user_id"),
                Username = reader.GetString("username"),
                Email = reader.GetString("email")
            });
        }

        return Ok(users);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UserModel>> GetUserById(int id)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        const string sql = @"
            SELECT user_id, username, email, password, avatar, user_phone
            FROM `user`
            WHERE user_id = @id;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@id", id);

        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
        {
            return NotFound(new { message = "User not found" });
        }

        var avatarOrdinal = reader.GetOrdinal("avatar");
        var userPhoneOrdinal = reader.GetOrdinal("user_phone");

        var user = new UserModel
        {
            UserId = reader.GetInt32("user_id"),
            Username = reader.GetString("username"),
            Email = reader.GetString("email"),
            Password = reader.GetString("password"),
            Avatar = reader.IsDBNull(avatarOrdinal) ? null : reader.GetString(avatarOrdinal),
            UserPhone = reader.IsDBNull(userPhoneOrdinal) ? null : reader.GetString(userPhoneOrdinal)
        };

        return Ok(user);
    }

    [HttpPut("{id:int}/password")]
    public async Task<ActionResult> UpdatePassword(int id, [FromBody] UpdatePasswordRequest request)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Invalid user id." });
        }

        if (string.IsNullOrWhiteSpace(request.NewPassword))
        {
            return BadRequest(new { message = "newPassword is required." });
        }

        if (string.IsNullOrWhiteSpace(request.OldPassword))
        {
            return BadRequest(new { message = "oldPassword is required." });
        }

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        try
        {
            const string spSql = "CALL sp_UpdatePassword(@p_user_id, @p_old_password, @p_new_password);";

            await using var command = new MySqlCommand(spSql, connection);
            command.Parameters.AddWithValue("@p_user_id", id);
            command.Parameters.AddWithValue("@p_old_password", request.OldPassword);
            command.Parameters.AddWithValue("@p_new_password", request.NewPassword);

            await command.ExecuteNonQueryAsync();
            return NoContent();
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpPut("{id:int}/contact")]
    public async Task<ActionResult> UpdateContact(int id, [FromBody] UpdateContactRequest request)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Invalid user id." });
        }

        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.UserPhone))
        {
            return BadRequest(new { message = "email and userPhone are required." });
        }

        if (!IsValidEmail(request.Email) || !IsValidPhone(request.UserPhone))
        {
            return BadRequest(new { message = "Email or phone format is invalid." });
        }

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        try
        {
            const string spSql = "CALL sp_UpdateUserContact(@p_user_id, @p_email, @p_phone);";

            await using var command = new MySqlCommand(spSql, connection);
            command.Parameters.AddWithValue("@p_user_id", id);
            command.Parameters.AddWithValue("@p_email", request.Email.Trim());
            command.Parameters.AddWithValue("@p_phone", request.UserPhone.Trim());

            await command.ExecuteNonQueryAsync();
            return NoContent();
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpPut("{id:int}/avatar")]
    public async Task<ActionResult> UpdateAvatar(int id, [FromBody] UpdateAvatarRequest request)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Invalid user id." });
        }

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        try
        {
            const string spSql = "CALL sp_UpdateUserAvatar(@p_user_id, @p_new_avatar);";

            await using var command = new MySqlCommand(spSql, connection);
            command.Parameters.AddWithValue("@p_user_id", id);
            command.Parameters.AddWithValue("@p_new_avatar", (object?)request.Avatar ?? DBNull.Value);

            await command.ExecuteNonQueryAsync();
            return NoContent();
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> DeleteUser(int id)
    {
        if (id <= 0)
        {
            return BadRequest(new { message = "Invalid user id." });
        }

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync();

        try
        {
            const string spSql = "CALL sp_DeleteUser(@p_user_id);";
            await using var command = new MySqlCommand(spSql, connection);
            command.Parameters.AddWithValue("@p_user_id", id);

            await command.ExecuteNonQueryAsync();
            return NoContent();
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }

    private ActionResult HandleDbException(MySqlException ex)
    {
        if (ex.SqlState == "45000")
        {
            return BadRequest(new { message = ex.Message });
        }

        _logger.LogError(ex, "Database error while executing stored procedure.");
        return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Internal server error" });
    }

    private static bool IsValidEmail(string email)
    {
        return Email().IsMatch(email.Trim());
    }

    private static bool IsValidPhone(string phone)
    {
        return Phone().IsMatch(phone.Trim());
    }

    [GeneratedRegex(@"^[^\s@]+@[^\s@]+\.[^\s@]+$")]
    private static partial Regex Email();

    [GeneratedRegex(@"^[0-9]{10,}$")]
    private static partial Regex Phone();
}