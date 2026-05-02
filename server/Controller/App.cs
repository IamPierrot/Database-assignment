using Microsoft.AspNetCore.Mvc;
using server.Model;
using System.Net.Http.Headers;
using System.Text.Json;

public class App : Controller
{
    private const string AuthCookieName = "mm_jwt";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public IActionResult Login()
    {
        if (HasAuthToken())
        {
            return RedirectToAction(nameof(Index));
        }

        return View();
    }

    public IActionResult Register()
    {
        if (HasAuthToken())
        {
            return RedirectToAction(nameof(Index));
        }

        return View();
    }

    public async Task<IActionResult> Index()
    {
        var token = GetAuthToken();
        if (token is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var model = await BuildHomeViewModelAsync(token);
        if (model is null)
        {
            return RedirectToAction(nameof(Login));
        }

        return View(model);
    }

    public async Task<IActionResult> Profile()
    {
        var token = GetAuthToken();
        if (token is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var model = await BuildProfileViewModelAsync(token);
        if (model is null)
        {
            return RedirectToAction(nameof(Login));
        }

        return View(model);
    }

    public async Task<IActionResult> AddAccount()
    {
        var token = GetAuthToken();
        if (token is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var model = await BuildAddAccountViewModelAsync(token);
        if (model is null)
        {
            return RedirectToAction(nameof(Login));
        }

        return View(model);
    }

    public async Task<IActionResult> Budget()
    {
        var token = GetAuthToken();
        if (token is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var model = await BuildBudgetViewModelAsync(token);
        if (model is null)
        {
            return RedirectToAction(nameof(Login));
        }

        return View(model);
    }

    public async Task<IActionResult> BudgetForm(int? id)
    {
        var token = GetAuthToken();
        if (token is null)
            return RedirectToAction(nameof(Login));

        using var client = CreateClient();

        BudgetModel? budget = null;

        if (id.HasValue)
        {
            budget = await GetJsonAsync<BudgetModel>(client, $"/budgets/{id}", token);
        }

        return View(budget);
    }

    public async Task<IActionResult> Activity()
    {
        var token = GetAuthToken();
        if (token is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var model = await BuildActivityViewModelAsync(token);
        if (model is null)
        {
            return RedirectToAction(nameof(Login));
        }

        return View(model);
    }

    public async Task<IActionResult> Group()
    {
        var token = GetAuthToken();
        if (token is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var model = await BuildGroupViewModelAsync(token);
        if (model is null)
        {
            return RedirectToAction(nameof(Login));
        }

        return View(model);
    }

    public async Task<IActionResult> Category()
    {
        var token = GetAuthToken();
        if (token is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var model = await BuildCategoryViewModelAsync(token);
        if (model is null)
        {
            return RedirectToAction(nameof(Login));
        }

        return View(model);
    }

    public async Task<IActionResult> AddTransaction()
    {
        var token = GetAuthToken();
        if (token is null)
        {
            return RedirectToAction(nameof(Login));
        }

        var model = await BuildAddTransactionViewModelAsync(token);
        if (model is null)
        {
            return RedirectToAction(nameof(Login));
        }

        return View(model);
    }

    private bool HasAuthToken() => !string.IsNullOrWhiteSpace(GetAuthToken());

    private string? GetAuthToken() => Request.Cookies[AuthCookieName];

    private HttpClient CreateClient()
    {
        return new HttpClient
        {
            BaseAddress = new Uri($"{Request.Scheme}://{Request.Host}")
        };
    }

    private async Task<AppHomeViewModel?> BuildHomeViewModelAsync(string token)
    {
        var currentUser = await GetCurrentUserAsync(token);
        if (currentUser is null)
        {
            return null;
        }

        using var client = CreateClient();
        var accounts = await GetJsonAsync<List<AccountModel>>(client, "/accounts", token) ?? [];
        var transactions = await GetJsonAsync<List<TransactionModel>>(client, "/transactions", token) ?? [];

        var accountNames = accounts
            .GroupBy(account => account.AccountId)
            .ToDictionary(group => group.Key, group => group.First().AccountName);

        var recentTransactions = transactions
            .OrderByDescending(transaction => transaction.Date)
            .Take(5)
            .Select(transaction => new AppHomeTransactionViewModel
            {
                Title = transaction.Note?.Trim() is { Length: > 0 } note ? note : "Transaction",
                Subtitle = accountNames.TryGetValue(transaction.AccountId, out var accountName)
                    ? accountName
                    : "Account",
                Amount = transaction.Amount,
                IsIncome = transaction.TransType.Equals("income", StringComparison.OrdinalIgnoreCase),
                Date = transaction.Date
            })
            .ToList();

        return new AppHomeViewModel
        {
            User = currentUser,
            Accounts = accounts,
            TotalBalance = accounts.Sum(account => account.Balance),
            IncomeTotal = transactions.Where(transaction => transaction.TransType.Equals("income", StringComparison.OrdinalIgnoreCase)).Sum(transaction => transaction.Amount),
            ExpenseTotal = transactions.Where(transaction => transaction.TransType.Equals("expense", StringComparison.OrdinalIgnoreCase)).Sum(transaction => transaction.Amount),
            RecentTransactions = recentTransactions
        };
    }

    private async Task<AppProfileViewModel?> BuildProfileViewModelAsync(string token)
    {
        var currentUser = await GetCurrentUserAsync(token);
        if (currentUser is null)
        {
            return null;
        }

        using var client = CreateClient();
        var accounts = await GetJsonAsync<List<AccountModel>>(client, "/accounts", token) ?? [];

        return new AppProfileViewModel
        {
            User = currentUser,
            Accounts = accounts.OrderByDescending(account => account.Balance).ToList()
        };
    }

    private async Task<AppBudgetViewModel?> BuildBudgetViewModelAsync(string token)
    {
        var currentUser = await GetCurrentUserAsync(token);
        if (currentUser is null)
        {
            return null;
        }

        using var client = CreateClient();
        var budgets = await GetJsonAsync<List<BudgetModel>>(client, "/budgets", token) ?? [];

        var budgetItems = budgets
            .Select((budget, index) => new AppBudgetItemViewModel
            {
                BudgetId = budget.BudgetId,
                LimitAmount = budget.LimitAmount,
                Period = budget.Period,
                UsedAmount = budget.LimitAmount * (0.45m + (index % 3) * 0.15m)
            })
            .ToList();

        var totalLimit = budgetItems.Sum(item => item.LimitAmount);
        var totalSpent = budgetItems.Sum(item => item.UsedAmount);

        return new AppBudgetViewModel
        {
            User = currentUser,
            Budgets = budgetItems,
            TotalLimit = totalLimit,
            TotalSpent = totalSpent,
            DaysLeft = 12
        };
    }

    private async Task<AppGroupViewModel?> BuildGroupViewModelAsync(string token)
    {
        var currentUser = await GetCurrentUserAsync(token);
        if (currentUser is null)
        {
            return null;
        }

        using var client = CreateClient();
        var groups = await GetJsonAsync<List<GroupModel>>(client, "/groups", token) ?? [];

        var memberCounts = new Dictionary<int, int>();
        var selectedGroup = groups.FirstOrDefault();
        List<AppGroupMemberViewModel> selectedMembers = [];

        foreach (var group in groups)
        {
            var members = await GetJsonAsync<List<GroupMemberModel>>(client, $"/groups/{group.GroupId}/members", token) ?? [];
            memberCounts[group.GroupId] = members.Count;

            if (selectedGroup is not null && group.GroupId == selectedGroup.GroupId)
            {
                selectedMembers = members
                    .Select(member => new AppGroupMemberViewModel
                    {
                        UserId = member.UserId,
                        Username = member.Username,
                        Email = member.Email
                    })
                    .ToList();
            }
        }

        return new AppGroupViewModel
        {
            User = currentUser,
            Groups = groups,
            MemberCounts = memberCounts,
            SelectedGroup = selectedGroup,
            SelectedMembers = selectedMembers
        };
    }

    private async Task<AppActivityViewModel?> BuildActivityViewModelAsync(string token)
    {
        var currentUser = await GetCurrentUserAsync(token);
        if (currentUser is null)
        {
            return null;
        }

        using var client = CreateClient();
        var transactions = await GetJsonAsync<List<TransactionModel>>(client, "/transactions", token) ?? [];
        var accounts = await GetJsonAsync<List<AccountModel>>(client, "/accounts", token) ?? [];

        var accountNames = accounts
            .GroupBy(account => account.AccountId)
            .ToDictionary(group => group.Key, group => group.First().AccountName);

        var sortedTransactions = transactions
            .OrderByDescending(transaction => transaction.Date)
            .ToList();

        return new AppActivityViewModel
        {
            User = currentUser,
            Transactions = sortedTransactions,
            Accounts = accounts,
            AccountNames = accountNames
        };
    }

    private async Task<AppAddTransactionViewModel?> BuildAddTransactionViewModelAsync(string token)
    {
        var currentUser = await GetCurrentUserAsync(token);
        if (currentUser is null)
        {
            return null;
        }

        using var client = CreateClient();
        var accounts = await GetJsonAsync<List<AccountModel>>(client, "/accounts", token) ?? [];
        var categories = await GetJsonAsync<List<CategoryModel>>(client, "/categories", token) ?? [];

        return new AppAddTransactionViewModel
        {
            User = currentUser,
            Accounts = accounts,
            Categories = categories
        };
    }

    private async Task<AppAddAccountViewModel?> BuildAddAccountViewModelAsync(string token)
    {
        var currentUser = await GetCurrentUserAsync(token);
        if (currentUser is null)
        {
            return null;
        }

        return new AppAddAccountViewModel
        {
            User = currentUser
        };
    }

    private async Task<AppCategoryViewModel?> BuildCategoryViewModelAsync(string token)
    {
        var currentUser = await GetCurrentUserAsync(token);
        if (currentUser is null)
        {
            return null;
        }

        using var client = CreateClient();
        var categories = await GetJsonAsync<List<CategoryModel>>(client, "/categories", token) ?? [];

        return new AppCategoryViewModel
        {
            User = currentUser,
            Categories = categories
        };
    }

    private async Task<AppUserViewModel?> GetCurrentUserAsync(string token)
    {
        using var client = CreateClient();
        var summary = await GetJsonAsync<CurrentUserSummary>(client, "/auth/me", token);
        if (summary is null)
        {
            return null;
        }

        var user = await GetJsonAsync<UserModel>(client, $"/users/{summary.UserId}", token);
        if (user is null)
        {
            return null;
        }

        return new AppUserViewModel
        {
            UserId = user.UserId,
            Username = user.Username,
            Email = user.Email,
            Avatar = user.Avatar,
            UserPhone = user.UserPhone
        };
    }

    private async Task<T?> GetJsonAsync<T>(HttpClient client, string endpoint, string token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, endpoint);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, HttpContext.RequestAborted);
        if (!response.IsSuccessStatusCode)
        {
            return default;
        }

        await using var stream = await response.Content.ReadAsStreamAsync(HttpContext.RequestAborted);
        return await JsonSerializer.DeserializeAsync<T>(stream, JsonOptions, HttpContext.RequestAborted);
    }

    private sealed class CurrentUserSummary
    {
        public int UserId { get; set; }
    }
}