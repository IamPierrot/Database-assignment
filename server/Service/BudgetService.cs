using MySqlConnector;
using server.Model;

namespace server.Service;

public interface IBudgetService
{
    Task<List<BudgetModel>> GetAllBudgetsAsync(int userId, CancellationToken cancellationToken = default);
    Task<BudgetModel?> GetBudgetByIdAsync(int userId, int budgetId, CancellationToken cancellationToken = default);
    Task<int> CreateBudgetAsync(CreateBudgetRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateBudgetAsync(int budgetId, UpdateBudgetRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteBudgetAsync(int budgetId, CancellationToken cancellationToken = default);
}

public class BudgetService(IMySqlConnectionFactory connectionFactory) : IBudgetService
{
    private readonly IMySqlConnectionFactory _connectionFactory = connectionFactory;

    public async Task<List<BudgetModel>> GetAllBudgetsAsync(int userId, CancellationToken cancellationToken = default)
    {
        var budgets = new List<BudgetModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT DISTINCT b.budget_id, b.limit_amount, b.period
            FROM budget b
            INNER JOIN category c ON c.budget_id = b.budget_id
            WHERE c.user_id = @user_id
            ORDER BY b.budget_id;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            budgets.Add(MapBudget(reader));
        }

        return budgets;
    }

    public async Task<BudgetModel?> GetBudgetByIdAsync(int userId, int budgetId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT b.budget_id, b.limit_amount, b.period
            FROM budget b
            INNER JOIN category c ON c.budget_id = b.budget_id
            WHERE b.budget_id = @budget_id
              AND c.user_id = @user_id
            LIMIT 1;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@budget_id", budgetId);
        command.Parameters.AddWithValue("@user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapBudget(reader);
    }

    public async Task<int> CreateBudgetAsync(CreateBudgetRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            INSERT INTO budget (limit_amount, period)
            VALUES (@limit_amount, @period);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@limit_amount", request.LimitAmount);
        command.Parameters.AddWithValue("@period", request.Period.Trim().ToLowerInvariant());

        await command.ExecuteNonQueryAsync(cancellationToken);
        return Convert.ToInt32(command.LastInsertedId);
    }

    public async Task<bool> UpdateBudgetAsync(int budgetId, UpdateBudgetRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            UPDATE budget
            SET limit_amount = @limit_amount,
                period = @period
            WHERE budget_id = @budget_id;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@budget_id", budgetId);
        command.Parameters.AddWithValue("@limit_amount", request.LimitAmount);
        command.Parameters.AddWithValue("@period", request.Period.Trim().ToLowerInvariant());

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    public async Task<bool> DeleteBudgetAsync(int budgetId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            DELETE FROM budget
            WHERE budget_id = @budget_id;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@budget_id", budgetId);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    private static BudgetModel MapBudget(MySqlDataReader reader)
    {
        return new BudgetModel
        {
            BudgetId = reader.GetInt32("budget_id"),
            LimitAmount = reader.GetDecimal("limit_amount"),
            Period = reader.GetString("period")
        };
    }
}