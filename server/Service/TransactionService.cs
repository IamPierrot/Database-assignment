using MySqlConnector;
using server.Model;

namespace server.Service;

public enum TransactionCategoryMutationResult
{
    NotFound,
    Conflict,
    Success
}

public interface ITransactionService
{
    Task<List<TransactionModel>> GetAllTransactionsAsync(int userId, CancellationToken cancellationToken = default);
    Task<TransactionModel?> GetTransactionByIdAsync(int userId, int transactionId, CancellationToken cancellationToken = default);
    Task<int> CreateTransactionAsync(int userId, CreateTransactionRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateTransactionAsync(int userId, int transactionId, UpdateTransactionRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteTransactionAsync(int userId, int transactionId, CancellationToken cancellationToken = default);
    Task<List<TransactionCategoryTypeModel>?> GetTransactionCategoriesAsync(int userId, int transactionId, CancellationToken cancellationToken = default);
    Task<TransactionCategoryMutationResult> AssignCategoryToTransactionAsync(int userId, int transactionId, int cateTypeId, CancellationToken cancellationToken = default);
    Task<TransactionCategoryMutationResult> UnassignCategoryFromTransactionAsync(int userId, int transactionId, int cateTypeId, CancellationToken cancellationToken = default);
}

public class TransactionService(IMySqlConnectionFactory connectionFactory) : ITransactionService
{
    private readonly IMySqlConnectionFactory _connectionFactory = connectionFactory;

    public async Task<List<TransactionModel>> GetAllTransactionsAsync(int userId, CancellationToken cancellationToken = default)
    {
        var transactions = new List<TransactionModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = "CALL sp_GetTransactionsByUser(@p_user_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@p_user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            transactions.Add(MapTransaction(reader));
        }

        return transactions;
    }

    public async Task<TransactionModel?> GetTransactionByIdAsync(int userId, int transactionId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = "CALL sp_GetTransactionById(@p_user_id, @p_transaction_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@p_user_id", userId);
        command.Parameters.AddWithValue("@p_transaction_id", transactionId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTransaction(reader);
    }

    public async Task<int> CreateTransactionAsync(int userId, CreateTransactionRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = "CALL sp_InsertTransaction(@p_user_id, @p_note, @p_amount, @p_date, @p_trans_type, @p_account_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@p_user_id", userId);
        command.Parameters.AddWithValue("@p_note", string.IsNullOrWhiteSpace(request.Note) ? DBNull.Value : request.Note.Trim());
        command.Parameters.AddWithValue("@p_amount", request.Amount);
        command.Parameters.AddWithValue("@p_date", request.Date ?? DateTime.Today);
        command.Parameters.AddWithValue("@p_trans_type", request.TransType.Trim().ToLowerInvariant());
        command.Parameters.AddWithValue("@p_account_id", request.AccountId);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result);
    }

    public async Task<bool> UpdateTransactionAsync(int userId, int transactionId, UpdateTransactionRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = "CALL sp_UpdateTransaction(@p_user_id, @p_transaction_id, @p_note, @p_amount, @p_date, @p_trans_type, @p_account_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@p_user_id", userId);
        command.Parameters.AddWithValue("@p_transaction_id", transactionId);
        command.Parameters.AddWithValue("@p_note", string.IsNullOrWhiteSpace(request.Note) ? DBNull.Value : request.Note.Trim());
        command.Parameters.AddWithValue("@p_amount", request.Amount);
        command.Parameters.AddWithValue("@p_date", request.Date ?? DateTime.Today);
        command.Parameters.AddWithValue("@p_trans_type", request.TransType.Trim().ToLowerInvariant());
        command.Parameters.AddWithValue("@p_account_id", request.AccountId);

        var affectedRows = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(affectedRows) > 0;
    }

    public async Task<bool> DeleteTransactionAsync(int userId, int transactionId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = "CALL sp_DeleteTransaction(@p_user_id, @p_transaction_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@p_user_id", userId);
        command.Parameters.AddWithValue("@p_transaction_id", transactionId);

        var affectedRows = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(affectedRows) > 0;
    }

    public async Task<List<TransactionCategoryTypeModel>?> GetTransactionCategoriesAsync(int userId, int transactionId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        var transaction = await GetOwnedTransactionAsync(connection, null, userId, transactionId, cancellationToken);
        if (transaction is null)
        {
            return null;
        }

        var categories = new List<TransactionCategoryTypeModel>();

        const string sql = @"
            SELECT tct.transaction_id,
                   tct.cate_type_id,
                   ct.type_name,
                   ct.description,
                   c.category_id,
                   c.category_name
            FROM transaction_category_type tct
            INNER JOIN category_type ct ON tct.cate_type_id = ct.cate_type_id
            INNER JOIN category c ON ct.category_id = c.category_id
            WHERE tct.transaction_id = @transaction_id
            ORDER BY ct.type_name;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@transaction_id", transactionId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var descriptionOrdinal = reader.GetOrdinal("description");

        while (await reader.ReadAsync(cancellationToken))
        {
            categories.Add(new TransactionCategoryTypeModel
            {
                TransactionId = reader.GetInt32("transaction_id"),
                CateTypeId = reader.GetInt32("cate_type_id"),
                TypeName = reader.GetString("type_name"),
                Description = reader.IsDBNull(descriptionOrdinal) ? null : reader.GetString(descriptionOrdinal),
                CategoryId = reader.GetInt32("category_id"),
                CategoryName = reader.GetString("category_name")
            });
        }

        return categories;
    }

    public async Task<TransactionCategoryMutationResult> AssignCategoryToTransactionAsync(int userId, int transactionId, int cateTypeId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var dbTransaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var transaction = await GetOwnedTransactionAsync(connection, dbTransaction, userId, transactionId, cancellationToken);
            if (transaction is null)
            {
                return TransactionCategoryMutationResult.NotFound;
            }

            var categoryType = await GetOwnedCategoryTypeAsync(connection, dbTransaction, cateTypeId, userId, cancellationToken);
            if (categoryType is null)
            {
                return TransactionCategoryMutationResult.NotFound;
            }

            const string existsSql = @"
                SELECT 1
                FROM transaction_category_type
                WHERE transaction_id = @transaction_id AND cate_type_id = @cate_type_id
                LIMIT 1;";

            await using (var existsCommand = new MySqlCommand(existsSql, connection, dbTransaction))
            {
                existsCommand.Parameters.AddWithValue("@transaction_id", transactionId);
                existsCommand.Parameters.AddWithValue("@cate_type_id", cateTypeId);

                var exists = await existsCommand.ExecuteScalarAsync(cancellationToken);
                if (exists is not null)
                {
                    return TransactionCategoryMutationResult.Conflict;
                }
            }

            const string insertSql = @"
                INSERT INTO transaction_category_type (transaction_id, cate_type_id)
                VALUES (@transaction_id, @cate_type_id);";

            await using (var insertCommand = new MySqlCommand(insertSql, connection, dbTransaction))
            {
                insertCommand.Parameters.AddWithValue("@transaction_id", transactionId);
                insertCommand.Parameters.AddWithValue("@cate_type_id", cateTypeId);
                await insertCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            await dbTransaction.CommitAsync(cancellationToken);
            return TransactionCategoryMutationResult.Success;
        }
        catch
        {
            await dbTransaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<TransactionCategoryMutationResult> UnassignCategoryFromTransactionAsync(int userId, int transactionId, int cateTypeId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var dbTransaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            var transaction = await GetOwnedTransactionAsync(connection, dbTransaction, userId, transactionId, cancellationToken);
            if (transaction is null)
            {
                return TransactionCategoryMutationResult.NotFound;
            }

            const string deleteSql = @"
                DELETE tct
                FROM transaction_category_type tct
                INNER JOIN category_type ct ON tct.cate_type_id = ct.cate_type_id
                INNER JOIN category c ON ct.category_id = c.category_id
                INNER JOIN account a ON a.account_id = @account_id
                WHERE tct.transaction_id = @transaction_id
                  AND tct.cate_type_id = @cate_type_id
                  AND a.user_id = @user_id;";

            await using var command = new MySqlCommand(deleteSql, connection, dbTransaction);
            command.Parameters.AddWithValue("@transaction_id", transactionId);
            command.Parameters.AddWithValue("@cate_type_id", cateTypeId);
            command.Parameters.AddWithValue("@account_id", transaction.AccountId);
            command.Parameters.AddWithValue("@user_id", userId);

            var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
            if (affectedRows == 0)
            {
                return TransactionCategoryMutationResult.NotFound;
            }

            await dbTransaction.CommitAsync(cancellationToken);
            return TransactionCategoryMutationResult.Success;
        }
        catch
        {
            await dbTransaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    private static async Task<TransactionModel?> GetOwnedTransactionAsync(MySqlConnection connection, MySqlTransaction? transaction, int userId, int transactionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT t.transaction_id, t.note, t.amount, t.date, t.trans_type, t.account_id
            FROM `transaction` t
            INNER JOIN account a ON t.account_id = a.account_id
            WHERE t.transaction_id = @transaction_id AND a.user_id = @user_id
            LIMIT 1;";

        await using var command = transaction is null
            ? new MySqlCommand(sql, connection)
            : new MySqlCommand(sql, connection, transaction);

        command.Parameters.AddWithValue("@transaction_id", transactionId);
        command.Parameters.AddWithValue("@user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTransaction(reader);
    }

    private static async Task<TransactionCategoryTypeModel?> GetOwnedCategoryTypeAsync(MySqlConnection connection, MySqlTransaction transaction, int cateTypeId, int userId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT ct.cate_type_id,
                   ct.type_name,
                   ct.description,
                   c.category_id,
                   c.category_name
            FROM category_type ct
            INNER JOIN category c ON ct.category_id = c.category_id
            WHERE ct.cate_type_id = @cate_type_id
              AND c.user_id = @user_id
            LIMIT 1;";

        await using var command = new MySqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@cate_type_id", cateTypeId);
        command.Parameters.AddWithValue("@user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var descriptionOrdinal = reader.GetOrdinal("description");

        return new TransactionCategoryTypeModel
        {
            CateTypeId = reader.GetInt32("cate_type_id"),
            TypeName = reader.GetString("type_name"),
            Description = reader.IsDBNull(descriptionOrdinal) ? null : reader.GetString(descriptionOrdinal),
            CategoryId = reader.GetInt32("category_id"),
            CategoryName = reader.GetString("category_name")
        };
    }

    private static TransactionModel MapTransaction(MySqlDataReader reader)
    {
        var noteOrdinal = reader.GetOrdinal("note");

        return new TransactionModel
        {
            TransactionId = reader.GetInt32("transaction_id"),
            Note = reader.IsDBNull(noteOrdinal) ? null : reader.GetString(noteOrdinal),
            Amount = reader.GetDecimal("amount"),
            Date = reader.GetDateTime("date"),
            TransType = reader.GetString("trans_type"),
            AccountId = reader.GetInt32("account_id")
        };
    }
}