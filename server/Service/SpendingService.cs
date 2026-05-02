using MySqlConnector;
using server.Model;

namespace server.Service;

public interface ISpendingService
{
    Task<List<ExpenseModel>> GetMyExpensesAsync(int userId, CancellationToken cancellationToken = default);
    Task<List<GroupExpenseItemModel>> GetGroupExpensesAsync(int userId, int groupId, CancellationToken cancellationToken = default);
    Task<ExpenseModel?> GetExpenseByIdAsync(int userId, int expenseId, CancellationToken cancellationToken = default);
    Task<int> CreateExpenseAsync(int userId, CreateExpenseRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateExpenseAsync(int userId, int expenseId, UpdateExpenseRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteExpenseAsync(int userId, int expenseId, CancellationToken cancellationToken = default);
    Task<List<ExpenseSplitModel>> GetExpenseSplitsAsync(int userId, int expenseId, CancellationToken cancellationToken = default);
    Task<bool> ReplaceExpenseSplitsAsync(int userId, int expenseId, IReadOnlyCollection<CreateExpenseSplitRequest> splits, CancellationToken cancellationToken = default);
    Task<List<DebtModel>> GetMyDebtsAsync(int userId, CancellationToken cancellationToken = default);
    Task<List<GroupDebtItemModel>> GetGroupDebtsAsync(int userId, int groupId, CancellationToken cancellationToken = default);
    Task<DebtModel?> GetDebtByIdAsync(int userId, int debtId, CancellationToken cancellationToken = default);
    Task<int> CreateDebtAsync(int userId, CreateDebtRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateDebtAsync(int userId, int debtId, UpdateDebtRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteDebtAsync(int userId, int debtId, CancellationToken cancellationToken = default);
    Task<List<SettlementModel>> GetSettlementsByDebtAsync(int userId, int debtId, CancellationToken cancellationToken = default);
    Task<int> CreateSettlementAsync(int userId, CreateSettlementRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateSettlementAsync(int userId, int settlementId, UpdateSettlementRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteSettlementAsync(int userId, int settlementId, CancellationToken cancellationToken = default);
}

public class SpendingService(IMySqlConnectionFactory connectionFactory) : ISpendingService
{
    private readonly IMySqlConnectionFactory _connectionFactory = connectionFactory;

    public async Task<List<ExpenseModel>> GetMyExpensesAsync(int userId, CancellationToken cancellationToken = default)
    {
        var expenses = new List<ExpenseModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT e.expense_id, e.title, e.note, e.date, e.total_amount, e.group_id, e.payer_id
            FROM expense e
            INNER JOIN user_group ug ON e.group_id = ug.group_id
            WHERE ug.user_id = @user_id
            ORDER BY e.date DESC, e.expense_id DESC;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var noteOrdinal = reader.GetOrdinal("note");

        while (await reader.ReadAsync(cancellationToken))
        {
            expenses.Add(new ExpenseModel
            {
                ExpenseId = reader.GetInt32("expense_id"),
                Title = reader.GetString("title"),
                Note = reader.IsDBNull(noteOrdinal) ? null : reader.GetString(noteOrdinal),
                Date = reader.GetDateTime("date"),
                TotalAmount = reader.GetDecimal("total_amount"),
                GroupId = reader.GetInt32("group_id"),
                PayerId = reader.GetInt32("payer_id")
            });
        }

        return expenses;
    }

    public async Task<List<GroupExpenseItemModel>> GetGroupExpensesAsync(int userId, int groupId, CancellationToken cancellationToken = default)
    {
        var expenses = new List<GroupExpenseItemModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT e.expense_id,
                   e.title,
                   e.note,
                   e.date,
                   e.total_amount,
                   e.group_id,
                   e.payer_id,
                   u.username AS payer_name,
                   COUNT(es.user_id) AS split_count
            FROM expense e
            INNER JOIN user_group ug ON e.group_id = ug.group_id
            INNER JOIN `user` u ON e.payer_id = u.user_id
            LEFT JOIN expense_split es ON es.expense_id = e.expense_id
            WHERE ug.user_id = @user_id
              AND e.group_id = @group_id
            GROUP BY e.expense_id, e.title, e.note, e.date, e.total_amount, e.group_id, e.payer_id, u.username
            ORDER BY e.date DESC, e.expense_id DESC;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@group_id", groupId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var noteOrdinal = reader.GetOrdinal("note");

        while (await reader.ReadAsync(cancellationToken))
        {
            expenses.Add(new GroupExpenseItemModel
            {
                ExpenseId = reader.GetInt32("expense_id"),
                Title = reader.GetString("title"),
                Note = reader.IsDBNull(noteOrdinal) ? null : reader.GetString(noteOrdinal),
                Date = reader.GetDateTime("date"),
                TotalAmount = reader.GetDecimal("total_amount"),
                GroupId = reader.GetInt32("group_id"),
                PayerId = reader.GetInt32("payer_id"),
                PayerName = reader.GetString("payer_name"),
                SplitCount = Convert.ToInt32(reader["split_count"])
            });
        }

        return expenses;
    }

    public async Task<ExpenseModel?> GetExpenseByIdAsync(int userId, int expenseId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT e.expense_id, e.title, e.note, e.date, e.total_amount, e.group_id, e.payer_id
            FROM expense e
            INNER JOIN user_group ug ON e.group_id = ug.group_id
            WHERE ug.user_id = @user_id
              AND e.expense_id = @expense_id
            LIMIT 1;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@expense_id", expenseId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var noteOrdinal = reader.GetOrdinal("note");

        return new ExpenseModel
        {
            ExpenseId = reader.GetInt32("expense_id"),
            Title = reader.GetString("title"),
            Note = reader.IsDBNull(noteOrdinal) ? null : reader.GetString(noteOrdinal),
            Date = reader.GetDateTime("date"),
            TotalAmount = reader.GetDecimal("total_amount"),
            GroupId = reader.GetInt32("group_id"),
            PayerId = reader.GetInt32("payer_id")
        };
    }

    public async Task<int> CreateExpenseAsync(int userId, CreateExpenseRequest request, CancellationToken cancellationToken = default)
    {
        List<CreateExpenseSplitRequest>? normalizedSplits = null;
        if (request.Splits is not null)
        {
            if (request.Splits.Count == 0)
            {
                throw new InvalidOperationException("splits must contain at least one item.");
            }

            normalizedSplits = request.Splits
                .Select(split => new CreateExpenseSplitRequest
                {
                    UserId = split.UserId,
                    Amount = split.Amount
                })
                .ToList();

            if (normalizedSplits.Any(split => split.UserId <= 0 || split.Amount <= 0))
            {
                throw new InvalidOperationException("Split userId and amount must be greater than 0.");
            }

            if (normalizedSplits.GroupBy(split => split.UserId).Any(group => group.Count() > 1))
            {
                throw new InvalidOperationException("Duplicate split userId values are not allowed.");
            }

            var splitTotal = normalizedSplits.Sum(split => split.Amount);
            if (Math.Abs(splitTotal - request.TotalAmount) > 0.01m)
            {
                throw new InvalidOperationException("Tong split phai bang total_amount.");
            }
        }

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            const string sql = @"
                INSERT INTO expense (title, note, date, total_amount, group_id, payer_id)
                VALUES (@title, @note, @date, @total_amount, @group_id, @payer_id);";

            int expenseId;
            await using (var command = new MySqlCommand(sql, connection, transaction))
            {
                command.Parameters.AddWithValue("@title", request.Title.Trim());
                command.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(request.Note) ? DBNull.Value : request.Note.Trim());
                command.Parameters.AddWithValue("@date", request.Date ?? DateTime.Today);
                command.Parameters.AddWithValue("@total_amount", request.TotalAmount);
                command.Parameters.AddWithValue("@group_id", request.GroupId);
                command.Parameters.AddWithValue("@payer_id", request.PayerId);

                await command.ExecuteNonQueryAsync(cancellationToken);
                expenseId = Convert.ToInt32(command.LastInsertedId);
            }

            if (normalizedSplits is not null)
            {
                const string splitInsertSql = @"
                    INSERT INTO expense_split (expense_id, user_id, amount)
                    VALUES (@expense_id, @user_id, @amount);";

                foreach (var split in normalizedSplits)
                {
                    await using var splitCommand = new MySqlCommand(splitInsertSql, connection, transaction);
                    splitCommand.Parameters.AddWithValue("@expense_id", expenseId);
                    splitCommand.Parameters.AddWithValue("@user_id", split.UserId);
                    splitCommand.Parameters.AddWithValue("@amount", split.Amount);
                    await splitCommand.ExecuteNonQueryAsync(cancellationToken);
                }

                const string sumSql = @"
                    SELECT IFNULL(SUM(amount), 0)
                    FROM expense_split
                    WHERE expense_id = @expense_id;";

                decimal persistedTotal;
                await using (var sumCommand = new MySqlCommand(sumSql, connection, transaction))
                {
                    sumCommand.Parameters.AddWithValue("@expense_id", expenseId);
                    var sumResult = await sumCommand.ExecuteScalarAsync(cancellationToken);
                    persistedTotal = sumResult is null || sumResult is DBNull ? 0m : Convert.ToDecimal(sumResult);
                }

                if (Math.Abs(persistedTotal - request.TotalAmount) > 0.01m)
                {
                    throw new InvalidOperationException("Tong split phai bang total_amount.");
                }
            }

            await transaction.CommitAsync(cancellationToken);
            return expenseId;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<bool> UpdateExpenseAsync(int userId, int expenseId, UpdateExpenseRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            UPDATE expense e
            INNER JOIN user_group ug ON e.group_id = ug.group_id
            SET e.title = @title,
                e.note = @note,
                e.date = @date,
                e.total_amount = @total_amount,
                e.group_id = @group_id,
                e.payer_id = @payer_id
            WHERE ug.user_id = @user_id
              AND e.expense_id = @expense_id;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@expense_id", expenseId);
        command.Parameters.AddWithValue("@title", request.Title.Trim());
        command.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(request.Note) ? DBNull.Value : request.Note.Trim());
        command.Parameters.AddWithValue("@date", request.Date ?? DateTime.Today);
        command.Parameters.AddWithValue("@total_amount", request.TotalAmount);
        command.Parameters.AddWithValue("@group_id", request.GroupId);
        command.Parameters.AddWithValue("@payer_id", request.PayerId);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    public async Task<bool> DeleteExpenseAsync(int userId, int expenseId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            DELETE e
            FROM expense e
            INNER JOIN user_group ug ON e.group_id = ug.group_id
            WHERE ug.user_id = @user_id
              AND e.expense_id = @expense_id;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@expense_id", expenseId);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    public async Task<List<ExpenseSplitModel>> GetExpenseSplitsAsync(int userId, int expenseId, CancellationToken cancellationToken = default)
    {
        var splits = new List<ExpenseSplitModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT es.expense_id, es.user_id, u.username, es.amount
            FROM expense_split es
            INNER JOIN expense e ON es.expense_id = e.expense_id
            INNER JOIN user_group ug ON e.group_id = ug.group_id AND ug.user_id = @user_id
            INNER JOIN `user` u ON es.user_id = u.user_id
            WHERE es.expense_id = @expense_id
            ORDER BY u.username;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@expense_id", expenseId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            splits.Add(new ExpenseSplitModel
            {
                ExpenseId = reader.GetInt32("expense_id"),
                UserId = reader.GetInt32("user_id"),
                Username = reader.GetString("username"),
                Amount = reader.GetDecimal("amount")
            });
        }

        return splits;
    }

    public async Task<bool> ReplaceExpenseSplitsAsync(int userId, int expenseId, IReadOnlyCollection<CreateExpenseSplitRequest> splits, CancellationToken cancellationToken = default)
    {
        if (splits.Count == 0)
        {
            throw new InvalidOperationException("At least one split is required.");
        }

        var normalizedSplits = splits
            .Select(split => new CreateExpenseSplitRequest
            {
                UserId = split.UserId,
                Amount = split.Amount
            })
            .ToList();

        if (normalizedSplits.Any(split => split.UserId <= 0 || split.Amount <= 0))
        {
            throw new InvalidOperationException("Split userId and amount must be greater than 0.");
        }

        if (normalizedSplits.GroupBy(split => split.UserId).Any(group => group.Count() > 1))
        {
            throw new InvalidOperationException("Duplicate split userId values are not allowed.");
        }

        var expense = await GetExpenseByIdAsync(userId, expenseId, cancellationToken);
        if (expense is null)
        {
            return false;
        }

        var splitTotal = normalizedSplits.Sum(split => split.Amount);
        if (Math.Abs(splitTotal - expense.TotalAmount) > 0.01m)
        {
            throw new InvalidOperationException("Tong split phai bang total_amount.");
        }

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            const string deleteSql = @"
                DELETE FROM expense_split
                WHERE expense_id = @expense_id;";

            await using (var deleteCommand = new MySqlCommand(deleteSql, connection, transaction))
            {
                deleteCommand.Parameters.AddWithValue("@expense_id", expenseId);
                await deleteCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            const string insertSql = @"
                INSERT INTO expense_split (expense_id, user_id, amount)
                VALUES (@expense_id, @user_id, @amount);";

            foreach (var split in normalizedSplits)
            {
                await using var insertCommand = new MySqlCommand(insertSql, connection, transaction);
                insertCommand.Parameters.AddWithValue("@expense_id", expenseId);
                insertCommand.Parameters.AddWithValue("@user_id", split.UserId);
                insertCommand.Parameters.AddWithValue("@amount", split.Amount);
                await insertCommand.ExecuteNonQueryAsync(cancellationToken);
            }

            const string sumSql = @"
                SELECT IFNULL(SUM(amount), 0)
                FROM expense_split
                WHERE expense_id = @expense_id;";

            decimal persistedTotal;
            await using (var sumCommand = new MySqlCommand(sumSql, connection, transaction))
            {
                sumCommand.Parameters.AddWithValue("@expense_id", expenseId);
                var sumResult = await sumCommand.ExecuteScalarAsync(cancellationToken);
                persistedTotal = sumResult is null || sumResult is DBNull ? 0m : Convert.ToDecimal(sumResult);
            }

            if (Math.Abs(persistedTotal - expense.TotalAmount) > 0.01m)
            {
                throw new InvalidOperationException("Tong split phai bang total_amount.");
            }

            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<List<DebtModel>> GetMyDebtsAsync(int userId, CancellationToken cancellationToken = default)
    {
        var debts = new List<DebtModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT debt_id, name, amount, expense_id, creditor_id, debtor_id
            FROM debt
            WHERE creditor_id = @user_id OR debtor_id = @user_id
            ORDER BY debt_id DESC;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            debts.Add(new DebtModel
            {
                DebtId = reader.GetInt32("debt_id"),
                Name = reader.GetString("name"),
                Amount = reader.GetDecimal("amount"),
                ExpenseId = reader.GetInt32("expense_id"),
                CreditorId = reader.GetInt32("creditor_id"),
                DebtorId = reader.GetInt32("debtor_id")
            });
        }

        return debts;
    }

    public async Task<List<GroupDebtItemModel>> GetGroupDebtsAsync(int userId, int groupId, CancellationToken cancellationToken = default)
    {
        var debts = new List<GroupDebtItemModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT d.debt_id,
                   d.name,
                   d.amount,
                   d.expense_id,
                   d.creditor_id,
                   d.debtor_id,
                   exp.title AS expense_title,
                   creditor.username AS creditor_name,
                   debtor.username AS debtor_name,
                   IFNULL((SELECT SUM(s.amount) FROM settlement s WHERE s.debt_id = d.debt_id), 0) AS paid_amount
            FROM debt d
            INNER JOIN expense exp ON d.expense_id = exp.expense_id
            INNER JOIN user_group ug ON exp.group_id = ug.group_id
            INNER JOIN `user` creditor ON d.creditor_id = creditor.user_id
            INNER JOIN `user` debtor ON d.debtor_id = debtor.user_id
            WHERE ug.user_id = @user_id
              AND exp.group_id = @group_id
            ORDER BY d.debt_id DESC;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@group_id", groupId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var amount = reader.GetDecimal("amount");
            var paidAmount = Convert.ToDecimal(reader["paid_amount"]);

            debts.Add(new GroupDebtItemModel
            {
                DebtId = reader.GetInt32("debt_id"),
                Name = reader.GetString("name"),
                Amount = amount,
                PaidAmount = paidAmount,
                RemainingAmount = Math.Max(amount - paidAmount, 0),
                ExpenseId = reader.GetInt32("expense_id"),
                ExpenseTitle = reader.GetString("expense_title"),
                CreditorId = reader.GetInt32("creditor_id"),
                CreditorName = reader.GetString("creditor_name"),
                DebtorId = reader.GetInt32("debtor_id"),
                DebtorName = reader.GetString("debtor_name")
            });
        }

        return debts;
    }

    public async Task<DebtModel?> GetDebtByIdAsync(int userId, int debtId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT debt_id, name, amount, expense_id, creditor_id, debtor_id
            FROM debt
            WHERE debt_id = @debt_id
              AND (creditor_id = @user_id OR debtor_id = @user_id)
            LIMIT 1;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@debt_id", debtId);
        command.Parameters.AddWithValue("@user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new DebtModel
        {
            DebtId = reader.GetInt32("debt_id"),
            Name = reader.GetString("name"),
            Amount = reader.GetDecimal("amount"),
            ExpenseId = reader.GetInt32("expense_id"),
            CreditorId = reader.GetInt32("creditor_id"),
            DebtorId = reader.GetInt32("debtor_id")
        };
    }

    public async Task<int> CreateDebtAsync(int userId, CreateDebtRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            INSERT INTO debt (name, amount, expense_id, creditor_id, debtor_id)
            VALUES (@name, @amount, @expense_id, @creditor_id, @debtor_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@name", request.Name.Trim());
        command.Parameters.AddWithValue("@amount", request.Amount);
        command.Parameters.AddWithValue("@expense_id", request.ExpenseId);
        command.Parameters.AddWithValue("@creditor_id", request.CreditorId);
        command.Parameters.AddWithValue("@debtor_id", request.DebtorId);

        await command.ExecuteNonQueryAsync(cancellationToken);
        return Convert.ToInt32(command.LastInsertedId);
    }

    public async Task<bool> UpdateDebtAsync(int userId, int debtId, UpdateDebtRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            UPDATE debt
            SET name = @name,
                amount = @amount,
                expense_id = @expense_id,
                creditor_id = @creditor_id,
                debtor_id = @debtor_id
            WHERE debt_id = @debt_id
              AND (creditor_id = @user_id OR debtor_id = @user_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@debt_id", debtId);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@name", request.Name.Trim());
        command.Parameters.AddWithValue("@amount", request.Amount);
        command.Parameters.AddWithValue("@expense_id", request.ExpenseId);
        command.Parameters.AddWithValue("@creditor_id", request.CreditorId);
        command.Parameters.AddWithValue("@debtor_id", request.DebtorId);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    public async Task<bool> DeleteDebtAsync(int userId, int debtId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            DELETE FROM debt
            WHERE debt_id = @debt_id
              AND (creditor_id = @user_id OR debtor_id = @user_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@debt_id", debtId);
        command.Parameters.AddWithValue("@user_id", userId);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    public async Task<List<SettlementModel>> GetSettlementsByDebtAsync(int userId, int debtId, CancellationToken cancellationToken = default)
    {
        var settlements = new List<SettlementModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT s.settlement_id, s.date, s.amount, s.note, s.debt_id
            FROM settlement s
            INNER JOIN debt d ON s.debt_id = d.debt_id
            WHERE s.debt_id = @debt_id
              AND (d.creditor_id = @user_id OR d.debtor_id = @user_id)
            ORDER BY s.date DESC, s.settlement_id DESC;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@debt_id", debtId);
        command.Parameters.AddWithValue("@user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var noteOrdinal = reader.GetOrdinal("note");

        while (await reader.ReadAsync(cancellationToken))
        {
            settlements.Add(new SettlementModel
            {
                SettlementId = reader.GetInt32("settlement_id"),
                Date = reader.GetDateTime("date"),
                Amount = reader.GetDecimal("amount"),
                Note = reader.IsDBNull(noteOrdinal) ? null : reader.GetString(noteOrdinal),
                DebtId = reader.GetInt32("debt_id")
            });
        }

        return settlements;
    }

    public async Task<int> CreateSettlementAsync(int userId, CreateSettlementRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            INSERT INTO settlement (date, amount, note, debt_id)
            VALUES (@date, @amount, @note, @debt_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@date", request.Date ?? DateTime.Today);
        command.Parameters.AddWithValue("@amount", request.Amount);
        command.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(request.Note) ? DBNull.Value : request.Note.Trim());
        command.Parameters.AddWithValue("@debt_id", request.DebtId);

        await command.ExecuteNonQueryAsync(cancellationToken);
        return Convert.ToInt32(command.LastInsertedId);
    }

    public async Task<bool> UpdateSettlementAsync(int userId, int settlementId, UpdateSettlementRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            UPDATE settlement s
            INNER JOIN debt d ON s.debt_id = d.debt_id
            SET s.date = @date,
                s.amount = @amount,
                s.note = @note,
                s.debt_id = @debt_id
            WHERE s.settlement_id = @settlement_id
              AND (d.creditor_id = @user_id OR d.debtor_id = @user_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@settlement_id", settlementId);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@date", request.Date ?? DateTime.Today);
        command.Parameters.AddWithValue("@amount", request.Amount);
        command.Parameters.AddWithValue("@note", string.IsNullOrWhiteSpace(request.Note) ? DBNull.Value : request.Note.Trim());
        command.Parameters.AddWithValue("@debt_id", request.DebtId);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    public async Task<bool> DeleteSettlementAsync(int userId, int settlementId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            DELETE s
            FROM settlement s
            INNER JOIN debt d ON s.debt_id = d.debt_id
            WHERE s.settlement_id = @settlement_id
              AND (d.creditor_id = @user_id OR d.debtor_id = @user_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@settlement_id", settlementId);
        command.Parameters.AddWithValue("@user_id", userId);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }
}