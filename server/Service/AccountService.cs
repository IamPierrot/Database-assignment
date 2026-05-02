using MySqlConnector;
using server.Model;

namespace server.Service;

public interface IAccountService
{
    Task<List<AccountModel>> GetAllAccountsAsync(int userId, CancellationToken cancellationToken = default);
    Task<AccountModel?> GetAccountByIdAsync(int userId, int accountId, CancellationToken cancellationToken = default);
    Task<int> CreateAccountAsync(int userId, CreateAccountRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateAccountAsync(int userId, int accountId, UpdateAccountRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteAccountAsync(int userId, int accountId, CancellationToken cancellationToken = default);
    Task<AccountModel?> GetOwnedAccountAsync(MySqlConnection connection, MySqlTransaction? transaction, int userId, int accountId, CancellationToken cancellationToken = default);
    Task<List<AccountTypeModel>> GetAccountTypesAsync(CancellationToken cancellationToken = default);
}

public class AccountService(IMySqlConnectionFactory connectionFactory) : IAccountService
{
    private readonly IMySqlConnectionFactory _connectionFactory = connectionFactory;

    public async Task<List<AccountModel>> GetAllAccountsAsync(int userId, CancellationToken cancellationToken = default)
    {
        var accounts = new List<AccountModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = "CALL sp_GetAccountsByUser(@p_user_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@p_user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            accounts.Add(MapAccount(reader));
        }

        return accounts;
    }

    public async Task<AccountModel?> GetAccountByIdAsync(int userId, int accountId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = "CALL sp_GetAccountById(@p_user_id, @p_account_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@p_user_id", userId);
        command.Parameters.AddWithValue("@p_account_id", accountId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapAccount(reader);
    }

    public async Task<int> CreateAccountAsync(int userId, CreateAccountRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = "CALL sp_InsertAccount(@p_user_id, @p_account_name, @p_acc_type_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@p_user_id", userId);
        command.Parameters.AddWithValue("@p_account_name", request.AccountName.Trim());
        command.Parameters.AddWithValue("@p_acc_type_id", request.AccTypeId);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result);
    }

    public async Task<bool> UpdateAccountAsync(int userId, int accountId, UpdateAccountRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = "CALL sp_UpdateAccount(@p_user_id, @p_account_id, @p_account_name, @p_acc_type_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@p_user_id", userId);
        command.Parameters.AddWithValue("@p_account_id", accountId);
        command.Parameters.AddWithValue("@p_account_name", request.AccountName.Trim());
        command.Parameters.AddWithValue("@p_acc_type_id", request.AccTypeId);

        var affectedRows = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(affectedRows) > 0;
    }

    public async Task<bool> DeleteAccountAsync(int userId, int accountId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = "CALL sp_DeleteAccount(@p_user_id, @p_account_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@p_user_id", userId);
        command.Parameters.AddWithValue("@p_account_id", accountId);

        var affectedRows = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(affectedRows) > 0;
    }

    public async Task<AccountModel?> GetOwnedAccountAsync(MySqlConnection connection, MySqlTransaction? transaction, int userId, int accountId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT a.account_id,
                   a.account_name,
                   a.balance,
                   a.user_id,
                   a.acc_type_id,
                   at.type_name,
                   at.description AS acc_type_description
            FROM account a
            INNER JOIN account_type at ON a.acc_type_id = at.acc_type_id
            WHERE a.account_id = @account_id AND a.user_id = @user_id
            LIMIT 1;";

        await using var command = transaction is null
            ? new MySqlCommand(sql, connection)
            : new MySqlCommand(sql, connection, transaction);

        command.Parameters.AddWithValue("@account_id", accountId);
        command.Parameters.AddWithValue("@user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapAccount(reader);
    }

    public async Task<List<AccountTypeModel>> GetAccountTypesAsync(CancellationToken cancellationToken = default)
    {
        var types = new List<AccountTypeModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"SELECT acc_type_id, type_name, description FROM account_type ORDER BY acc_type_id;";

        await using var command = new MySqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            types.Add(new AccountTypeModel
            {
                AccTypeId = reader.GetInt32("acc_type_id"),
                TypeName = reader.IsDBNull(reader.GetOrdinal("type_name")) ? string.Empty : reader.GetString("type_name"),
                Description = reader.IsDBNull(reader.GetOrdinal("description")) ? null : reader.GetString("description")
            });
        }

        return types;
    }

    private static AccountModel MapAccount(MySqlDataReader reader)
    {
        return new AccountModel
        {
            AccountId = reader.GetInt32("account_id"),
            AccountName = reader.GetString("account_name"),
            Balance = reader.GetDecimal("balance"),
            UserId = reader.GetInt32("user_id"),
            AccTypeId = reader.GetInt32("acc_type_id"),
            AccTypeName = reader.IsDBNull(reader.GetOrdinal("type_name")) ? null : reader.GetString("type_name"),
            AccTypeDescription = reader.IsDBNull(reader.GetOrdinal("acc_type_description")) ? null : reader.GetString("acc_type_description")
        };
    }
}