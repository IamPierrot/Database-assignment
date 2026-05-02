using MySqlConnector;
using server.Model;

namespace server.Service;

public interface IReportService
{
    Task<List<UserExpenseSplitReportItem>> GetUserExpenseSplitsByGroupAndDateAsync(
        int userId,
        int groupId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default);

    Task<List<DebtSummaryReportItem>> GetDebtSummaryByCreditorAsync(
        int creditorId,
        decimal minRemainingAmount,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default);

    Task<List<SpendingByCategoryItem>> GetSpendingByCategoryAsync(
        int userId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default);
}

public class ReportService(IMySqlConnectionFactory connectionFactory) : IReportService
{
    private readonly IMySqlConnectionFactory _connectionFactory = connectionFactory;

    public async Task<List<UserExpenseSplitReportItem>> GetUserExpenseSplitsByGroupAndDateAsync(
        int userId,
        int groupId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default)
    {
        var reports = new List<UserExpenseSplitReportItem>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = "CALL sp_GetUserExpenseSplitsByGroupAndDate(@p_user_id, @p_group_id, @p_from_date, @p_to_date);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@p_user_id", userId);
        command.Parameters.AddWithValue("@p_group_id", groupId);
        command.Parameters.AddWithValue("@p_from_date", fromDate.Date);
        command.Parameters.AddWithValue("@p_to_date", toDate.Date);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            reports.Add(new UserExpenseSplitReportItem
            {
                UserId = reader.GetInt32("user_id"),
                Username = reader.GetString("username"),
                GroupId = reader.GetInt32("group_id"),
                GroupName = reader.GetString("group_name"),
                ExpenseId = reader.GetInt32("expense_id"),
                ExpenseTitle = reader.GetString("expense_title"),
                ExpenseDate = reader.GetDateTime("expense_date"),
                TotalAmount = reader.GetDecimal("total_amount"),
                PayerName = reader.GetString("payer_name"),
                SplitAmount = reader.GetDecimal("split_amount")
            });
        }

        return reports;
    }

    public async Task<List<DebtSummaryReportItem>> GetDebtSummaryByCreditorAsync(
        int creditorId,
        decimal minRemainingAmount,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default)
    {
        var reports = new List<DebtSummaryReportItem>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = "CALL sp_ThongKeCongNoTheoChuNo(@p_creditor_id, @p_min_remaining_amount, @p_from_date, @p_to_date);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@p_creditor_id", creditorId);
        command.Parameters.AddWithValue("@p_min_remaining_amount", minRemainingAmount);
        command.Parameters.AddWithValue("@p_from_date", fromDate.Date);
        command.Parameters.AddWithValue("@p_to_date", toDate.Date);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            reports.Add(new DebtSummaryReportItem
            {
                CreditorId = reader.GetInt32("creditor_id"),
                CreditorName = reader.GetString("creditor_name"),
                DebtorId = reader.GetInt32("debtor_id"),
                DebtorName = reader.GetString("debtor_name"),
                TotalDebtRecords = reader.GetInt32("total_debt_records"),
                TotalOriginalAmount = reader.GetDecimal("total_original_amount"),
                TotalPaidAmount = reader.GetDecimal("total_paid_amount"),
                TotalRemainingAmount = reader.GetDecimal("total_remaining_amount")
            });
        }

        return reports;
    }

    public async Task<List<SpendingByCategoryItem>> GetSpendingByCategoryAsync(
        int userId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default)
    {
        var spendings = new List<SpendingByCategoryItem>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT 
                    c.category_id,
                    c.category_name,
                    SUM(t.amount) AS total_spent,
                    COUNT(t.transaction_id) AS transaction_count
            FROM `transaction` t
            INNER JOIN account a ON t.account_id = a.account_id
            INNER JOIN transaction_category_type tct ON t.transaction_id = tct.transaction_id
            INNER JOIN category_type ct ON tct.cate_type_id = ct.cate_type_id
            INNER JOIN category c ON ct.category_id = c.category_id
            WHERE a.user_id = @p_user_id
                    AND t.trans_type = 'expense'
                    AND t.date >= @p_from_date
                    AND t.date <= @p_to_date
            GROUP BY c.category_id, c.category_name
            ORDER BY total_spent DESC;
        ";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@p_user_id", userId);
        command.Parameters.AddWithValue("@p_from_date", fromDate.Date);
        command.Parameters.AddWithValue("@p_to_date", toDate.Date);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            spendings.Add(new SpendingByCategoryItem
            {
                CategoryId = reader.GetInt32("category_id"),
                CategoryName = reader.GetString("category_name"),
                TotalSpent = reader.GetDecimal("total_spent"),
                TransactionCount = reader.GetInt32("transaction_count")
            });
        }

        return spendings;
    }
}