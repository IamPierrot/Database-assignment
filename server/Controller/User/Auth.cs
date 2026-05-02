using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MySqlConnector;
using server.Model;
using server.Service;
using System.Security.Claims;

namespace server.Controller.User;

[ApiController]
[Route("auth")]
public class AuthController(IAuthService authService, ILogger<AuthController> logger) : ControllerBase
{
    private readonly IAuthService _authService = authService;
    private readonly ILogger<AuthController> _logger = logger;
    private const string AuthCookieName = "mm_jwt";

    /// Nhớ lưu token vào cookie hoặc storage ở mobile. và header request sau này sẽ là Authorization: Bearer {token}
    [HttpPost("register")]
    public async Task<ActionResult> Register([FromBody] CreateUserRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username)
            || string.IsNullOrWhiteSpace(request.Email)
            || string.IsNullOrWhiteSpace(request.Password)
            || string.IsNullOrWhiteSpace(request.UserPhone))
        {
            return BadRequest(new { message = "Username, email, password, userPhone are required." });
        }

        try
        {
            var result = await _authService.RegisterAsync(request);
            return Created(uri: $"/users/{result.UserId}", result);
        }
        catch (MySqlException ex)
        {
            return HandleDbException(ex);
        }
    }


    /// Nhớ lưu token vào cookie hoặc storage ở mobile. và header request sau này sẽ là Authorization: Bearer {token}
    [HttpPost("login")]
    public async Task<ActionResult> Login([FromBody] LoginRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Login) || string.IsNullOrWhiteSpace(request.Password))
        {
            return BadRequest(new { message = "login and password are required." });
        }

        var result = await _authService.LoginAsync(request);
        if (result is null)
        {
            return Unauthorized(new { message = "Invalid credentials." });
        }

        Response.Cookies.Append(AuthCookieName, result.Token, new CookieOptions
        {
            HttpOnly = true,
            Secure = Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/",
            Expires = DateTimeOffset.UtcNow.AddMinutes(120)
        });

        return Ok(result);
    }

    [HttpPost("logout")]
    public ActionResult Logout()
    {
        Response.Cookies.Delete(AuthCookieName, new CookieOptions
        {
            Path = "/"
        });

        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public ActionResult Me()
    {
        var userIdClaim = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub");
        if (!int.TryParse(userIdClaim, out var userId))
        {
            return Unauthorized(new { message = "Invalid token." });
        }

        return Ok(new
        {
            userId,
            username = User.Identity?.Name ?? User.FindFirstValue(ClaimTypes.Name) ?? User.FindFirstValue(ClaimTypes.GivenName),
            email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email")
        });
    }

    private ActionResult HandleDbException(MySqlException ex)
    {
        if (ex.SqlState == "45000")
        {
            return BadRequest(new { message = ex.Message });
        }

        _logger.LogError(ex, "Database error while handling auth request.");
        return StatusCode(StatusCodes.Status500InternalServerError, new { message = "Internal server error" });
    }
}