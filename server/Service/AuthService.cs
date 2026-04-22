using MySqlConnector;
using server.Model;

namespace server.Service;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(CreateUserRequest request, CancellationToken cancellationToken = default);
    Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}

public class AuthService(IMySqlConnectionFactory connectionFactory, IJwtTokenService jwtTokenService) : IAuthService
{
    private readonly IMySqlConnectionFactory _connectionFactory = connectionFactory;
    private readonly IJwtTokenService _jwtTokenService = jwtTokenService;

    public async Task<AuthResponse> RegisterAsync(CreateUserRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string spSql = @"
			CALL sp_InsertUser(
				@p_username,
				@p_email,
				@p_password,
				@p_phone,
				@p_avatar
			);";

        await using (var command = new MySqlCommand(spSql, connection))
        {
            command.Parameters.AddWithValue("@p_username", request.Username.Trim());
            command.Parameters.AddWithValue("@p_email", request.Email.Trim());
            command.Parameters.AddWithValue("@p_password", request.Password);
            command.Parameters.AddWithValue("@p_phone", request.UserPhone!.Trim());
            command.Parameters.AddWithValue("@p_avatar", (object?)request.Avatar ?? DBNull.Value);

            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        var user = await GetUserByEmailAsync(connection, request.Email.Trim(), cancellationToken);
        return BuildAuthResponse(user);
    }

    public async Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
			SELECT user_id, username, email, password, avatar, user_phone
			FROM `user`
			WHERE email = @login OR username = @login
			LIMIT 1;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@login", request.Login.Trim());

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var password = reader.GetString("password");
        if (!string.Equals(password, request.Password, StringComparison.Ordinal))
        {
            return null;
        }

        var user = MapUser(reader);
        return BuildAuthResponse(user);
    }

    private async static Task<UserModel> GetUserByEmailAsync(MySqlConnection connection, string email, CancellationToken cancellationToken)
    {
        const string sql = @"
			SELECT user_id, username, email, password, avatar, user_phone
			FROM `user`
			WHERE email = @email
			LIMIT 1;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@email", email);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("The newly created user could not be loaded.");
        }

        return MapUser(reader);
    }

    private AuthResponse BuildAuthResponse(UserModel user)
    {
        return new AuthResponse
        {
            UserId = user.UserId,
            Username = user.Username,
            Email = user.Email,
            Avatar = user.Avatar,
            UserPhone = user.UserPhone,
            Token = _jwtTokenService.CreateToken(user)
        };
    }

    private static UserModel MapUser(MySqlDataReader reader)
    {
        var avatarOrdinal = reader.GetOrdinal("avatar");
        var userPhoneOrdinal = reader.GetOrdinal("user_phone");

        return new UserModel
        {
            UserId = reader.GetInt32("user_id"),
            Username = reader.GetString("username"),
            Email = reader.GetString("email"),
            Password = reader.GetString("password"),
            Avatar = reader.IsDBNull(avatarOrdinal) ? null : reader.GetString(avatarOrdinal),
            UserPhone = reader.IsDBNull(userPhoneOrdinal) ? null : reader.GetString(userPhoneOrdinal)
        };
    }
}