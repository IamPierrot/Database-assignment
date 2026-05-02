namespace server.Model;

public sealed class AppUserViewModel
{
    public int UserId { get; init; }
    public string Username { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
    public string? Avatar { get; init; }
    public string? UserPhone { get; init; }
}

public sealed class AppHomeTransactionViewModel
{
    public string Title { get; init; } = string.Empty;
    public string Subtitle { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public bool IsIncome { get; init; }
    public DateTime Date { get; init; }
}

public sealed class AppHomeViewModel
{
    public AppUserViewModel User { get; init; } = new();
    public decimal TotalBalance { get; init; }
    public decimal IncomeTotal { get; init; }
    public decimal ExpenseTotal { get; init; }
    public IReadOnlyList<AccountModel> Accounts { get; init; } = [];
    public IReadOnlyList<AppHomeTransactionViewModel> RecentTransactions { get; init; } = [];
}

public sealed class AppProfileViewModel
{
    public AppUserViewModel User { get; init; } = new();
    public IReadOnlyList<AccountModel> Accounts { get; init; } = [];
}

public sealed class AppBudgetItemViewModel
{
    public int BudgetId { get; init; }
    public decimal LimitAmount { get; init; }
    public string Period { get; init; } = string.Empty;
    public decimal UsedAmount { get; init; }
    public decimal RemainingAmount => LimitAmount - UsedAmount;
    public bool IsOverLimit => UsedAmount > LimitAmount;
    public decimal PercentUsed => LimitAmount <= 0 ? 0 : Math.Min(UsedAmount / LimitAmount * 100, 100);
}

public sealed class AppBudgetViewModel
{
    public AppUserViewModel User { get; init; } = new();
    public IReadOnlyList<AppBudgetItemViewModel> Budgets { get; init; } = [];
    public decimal TotalSpent { get; init; }
    public decimal TotalLimit { get; init; }
    public decimal SavingsRate => TotalLimit <= 0 ? 0 : Math.Max((TotalLimit - TotalSpent) / TotalLimit * 100, 0);
    public int DaysLeft { get; init; }
}

public sealed class AppGroupMemberViewModel
{
    public int UserId { get; init; }
    public string Username { get; init; } = string.Empty;
    public string Email { get; init; } = string.Empty;
}

public sealed class AppGroupViewModel
{
    public AppUserViewModel User { get; init; } = new();
    public IReadOnlyList<GroupModel> Groups { get; init; } = [];
    public IReadOnlyDictionary<int, int> MemberCounts { get; init; } = new Dictionary<int, int>();
    public GroupModel? SelectedGroup { get; init; }
    public IReadOnlyList<AppGroupMemberViewModel> SelectedMembers { get; init; } = [];
}

public sealed class AppActivityViewModel
{
    public AppUserViewModel User { get; init; } = new();
    public IReadOnlyList<TransactionModel> Transactions { get; init; } = [];
    public IReadOnlyList<AccountModel> Accounts { get; init; } = [];
    public IReadOnlyDictionary<int, string> AccountNames { get; init; } = new Dictionary<int, string>();
}

public sealed class AppAddTransactionViewModel
{
    public AppUserViewModel User { get; init; } = new();
    public IReadOnlyList<AccountModel> Accounts { get; init; } = [];
    public IReadOnlyList<CategoryModel> Categories { get; init; } = [];
}

public sealed class AppAddAccountViewModel
{
    public AppUserViewModel User { get; init; } = new();
}

public sealed class AppCategoryViewModel
{
    public AppUserViewModel User { get; init; } = new();
    public IReadOnlyList<CategoryModel> Categories { get; init; } = [];
}
