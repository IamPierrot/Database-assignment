namespace server.Model;

public class UserModel
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? Avatar { get; set; }
    public string? UserPhone { get; set; }
}

public class CreateUserRequest
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? Avatar { get; set; }
    public string? UserPhone { get; set; }
}

public class UpdatePasswordRequest
{
    public string NewPassword { get; set; } = string.Empty;
    public string OldPassword { get; set; } = string.Empty;
}

public class UpdateContactRequest
{
    public string Email { get; set; } = string.Empty;
    public string UserPhone { get; set; } = string.Empty;
}

public class UpdateAvatarRequest
{
    public string? Avatar { get; set; }
}
