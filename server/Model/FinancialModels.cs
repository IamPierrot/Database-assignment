namespace server.Model;

public class AccountModel
{
    public int AccountId { get; set; }
    public string AccountName { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public int UserId { get; set; }
    public int AccTypeId { get; set; }
    public string? AccTypeName { get; set; }
    public string? AccTypeDescription { get; set; }
}

public class CreateAccountRequest
{
    public string AccountName { get; set; } = string.Empty;
    public int AccTypeId { get; set; }
}

public class UpdateAccountRequest
{
    public string AccountName { get; set; } = string.Empty;
    public int AccTypeId { get; set; }
}

public class TransactionModel
{
    public int TransactionId { get; set; }
    public string? Note { get; set; }
    public decimal Amount { get; set; }
    public DateTime Date { get; set; }
    public string TransType { get; set; } = string.Empty;
    public int AccountId { get; set; }
}

public class CreateTransactionRequest
{
    public string? Note { get; set; }
    public decimal Amount { get; set; }
    public DateTime? Date { get; set; }
    public string TransType { get; set; } = string.Empty;
    public int AccountId { get; set; }
}

public class UpdateTransactionRequest
{
    public string? Note { get; set; }
    public decimal Amount { get; set; }
    public DateTime? Date { get; set; }
    public string TransType { get; set; } = string.Empty;
    public int AccountId { get; set; }
}

public class TransactionCategoryTypeModel
{
    public int TransactionId { get; set; }
    public int CateTypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
}

public class GroupModel
{
    public int GroupId { get; set; }
    public string GroupName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class CreateGroupRequest
{
    public string GroupName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class UpdateGroupRequest
{
    public string GroupName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class GroupMemberModel
{
    public int UserId { get; set; }
    public int GroupId { get; set; }
    public DateTime JoinedAt { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class UserLookupModel
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

public class AddGroupMemberRequest
{
    public string Username { get; set; } = string.Empty;
}

public class GroupExpenseItemModel
{
    public int ExpenseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime Date { get; set; }
    public decimal TotalAmount { get; set; }
    public int GroupId { get; set; }
    public int PayerId { get; set; }
    public string PayerName { get; set; } = string.Empty;
    public int SplitCount { get; set; }
}

public class GroupDebtItemModel
{
    public int DebtId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public int ExpenseId { get; set; }
    public string ExpenseTitle { get; set; } = string.Empty;
    public int CreditorId { get; set; }
    public string CreditorName { get; set; } = string.Empty;
    public int DebtorId { get; set; }
    public string DebtorName { get; set; } = string.Empty;
}

public class CategoryModel
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public int? BudgetId { get; set; }
    public int UserId { get; set; }
}

public class CreateCategoryRequest
{
    public string CategoryName { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public int? BudgetId { get; set; }
}

public class UpdateCategoryRequest
{
    public string CategoryName { get; set; } = string.Empty;
    public string? Icon { get; set; }
    public int? BudgetId { get; set; }
}

public class BudgetModel
{
    public int BudgetId { get; set; }
    public decimal LimitAmount { get; set; }
    public string Period { get; set; } = string.Empty;
}

public class CreateBudgetRequest
{
    public decimal LimitAmount { get; set; }
    public string Period { get; set; } = string.Empty;
}

public class UpdateBudgetRequest
{
    public decimal LimitAmount { get; set; }
    public string Period { get; set; } = string.Empty;
}

public class CategoryTypeModel
{
    public int CateTypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int CategoryId { get; set; }
}

public class AccountTypeModel
{
    public int AccTypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class CreateCategoryTypeRequest
{
    public string TypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class UpdateCategoryTypeRequest
{
    public string TypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
}

public class ExpenseModel
{
    public int ExpenseId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime Date { get; set; }
    public decimal TotalAmount { get; set; }
    public int GroupId { get; set; }
    public int PayerId { get; set; }
}

public class ExpenseSplitModel
{
    public int ExpenseId { get; set; }
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public decimal Amount { get; set; }
}

public class CreateExpenseSplitRequest
{
    public int UserId { get; set; }
    public decimal Amount { get; set; }
}

public class CreateExpenseRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime? Date { get; set; }
    public decimal TotalAmount { get; set; }
    public int GroupId { get; set; }
    public int PayerId { get; set; }
    public List<CreateExpenseSplitRequest>? Splits { get; set; }
}

public class UpdateExpenseRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Note { get; set; }
    public DateTime? Date { get; set; }
    public decimal TotalAmount { get; set; }
    public int GroupId { get; set; }
    public int PayerId { get; set; }
}

public class DebtModel
{
    public int DebtId { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int ExpenseId { get; set; }
    public int CreditorId { get; set; }
    public int DebtorId { get; set; }
}

public class CreateDebtRequest
{
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int ExpenseId { get; set; }
    public int CreditorId { get; set; }
    public int DebtorId { get; set; }
}

public class UpdateDebtRequest
{
    public string Name { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public int ExpenseId { get; set; }
    public int CreditorId { get; set; }
    public int DebtorId { get; set; }
}

public class SettlementModel
{
    public int SettlementId { get; set; }
    public DateTime Date { get; set; }
    public decimal Amount { get; set; }
    public string? Note { get; set; }
    public int DebtId { get; set; }
}

public class CreateSettlementRequest
{
    public DateTime? Date { get; set; }
    public decimal Amount { get; set; }
    public string? Note { get; set; }
    public int DebtId { get; set; }
}

public class UpdateSettlementRequest
{
    public DateTime? Date { get; set; }
    public decimal Amount { get; set; }
    public string? Note { get; set; }
    public int DebtId { get; set; }
}

public class UserExpenseSplitReportItem
{
    public int UserId { get; set; }
    public string Username { get; set; } = string.Empty;
    public int GroupId { get; set; }
    public string GroupName { get; set; } = string.Empty;
    public int ExpenseId { get; set; }
    public string ExpenseTitle { get; set; } = string.Empty;
    public DateTime ExpenseDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string PayerName { get; set; } = string.Empty;
    public decimal SplitAmount { get; set; }
}

public class DebtSummaryReportItem
{
    public int CreditorId { get; set; }
    public string CreditorName { get; set; } = string.Empty;
    public int DebtorId { get; set; }
    public string DebtorName { get; set; } = string.Empty;
    public int TotalDebtRecords { get; set; }
    public decimal TotalOriginalAmount { get; set; }
    public decimal TotalPaidAmount { get; set; }
    public decimal TotalRemainingAmount { get; set; }
}

public class SpendingByCategoryItem
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public decimal TotalSpent { get; set; }
    public int TransactionCount { get; set; }
}