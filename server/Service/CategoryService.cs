using MySqlConnector;
using server.Model;

namespace server.Service;

public interface ICategoryService
{
    Task<List<CategoryModel>> GetMyCategoriesAsync(int userId, CancellationToken cancellationToken = default);
    Task<CategoryModel?> GetCategoryByIdAsync(int userId, int categoryId, CancellationToken cancellationToken = default);
    Task<int> CreateCategoryAsync(int userId, CreateCategoryRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateCategoryAsync(int userId, int categoryId, UpdateCategoryRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteCategoryAsync(int userId, int categoryId, CancellationToken cancellationToken = default);
    Task<List<CategoryTypeModel>> GetCategoryTypesAsync(int userId, int categoryId, CancellationToken cancellationToken = default);
    Task<int> CreateCategoryTypeAsync(int userId, int categoryId, CreateCategoryTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateCategoryTypeAsync(int userId, int cateTypeId, UpdateCategoryTypeRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteCategoryTypeAsync(int userId, int cateTypeId, CancellationToken cancellationToken = default);
}

public class CategoryService(IMySqlConnectionFactory connectionFactory) : ICategoryService
{
    private readonly IMySqlConnectionFactory _connectionFactory = connectionFactory;

    public async Task<List<CategoryModel>> GetMyCategoriesAsync(int userId, CancellationToken cancellationToken = default)
    {
        var categories = new List<CategoryModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT category_id, category_name, icon, budget_id, user_id
            FROM category
            WHERE user_id = @user_id
            ORDER BY category_name;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var iconOrdinal = reader.GetOrdinal("icon");
        var budgetOrdinal = reader.GetOrdinal("budget_id");

        while (await reader.ReadAsync(cancellationToken))
        {
            categories.Add(new CategoryModel
            {
                CategoryId = reader.GetInt32("category_id"),
                CategoryName = reader.GetString("category_name"),
                Icon = reader.IsDBNull(iconOrdinal) ? null : reader.GetString(iconOrdinal),
                BudgetId = reader.IsDBNull(budgetOrdinal) ? null : reader.GetInt32(budgetOrdinal),
                UserId = reader.GetInt32("user_id")
            });
        }

        return categories;
    }

    public async Task<CategoryModel?> GetCategoryByIdAsync(int userId, int categoryId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT category_id, category_name, icon, budget_id, user_id
            FROM category
            WHERE user_id = @user_id
              AND category_id = @category_id
            LIMIT 1;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@category_id", categoryId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var iconOrdinal = reader.GetOrdinal("icon");
        var budgetOrdinal = reader.GetOrdinal("budget_id");

        return new CategoryModel
        {
            CategoryId = reader.GetInt32("category_id"),
            CategoryName = reader.GetString("category_name"),
            Icon = reader.IsDBNull(iconOrdinal) ? null : reader.GetString(iconOrdinal),
            BudgetId = reader.IsDBNull(budgetOrdinal) ? null : reader.GetInt32(budgetOrdinal),
            UserId = reader.GetInt32("user_id")
        };
    }

    public async Task<int> CreateCategoryAsync(int userId, CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            INSERT INTO category (category_name, icon, budget_id, user_id)
            VALUES (@category_name, @icon, @budget_id, @user_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@category_name", request.CategoryName.Trim());
        command.Parameters.AddWithValue("@icon", string.IsNullOrWhiteSpace(request.Icon) ? DBNull.Value : request.Icon.Trim());
        command.Parameters.AddWithValue("@budget_id", request.BudgetId.HasValue ? request.BudgetId.Value : DBNull.Value);
        command.Parameters.AddWithValue("@user_id", userId);

        await command.ExecuteNonQueryAsync(cancellationToken);
        return Convert.ToInt32(command.LastInsertedId);
    }

    public async Task<bool> UpdateCategoryAsync(int userId, int categoryId, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            UPDATE category
            SET category_name = @category_name,
                icon = @icon,
                budget_id = @budget_id
            WHERE category_id = @category_id
              AND user_id = @user_id;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@category_id", categoryId);
        command.Parameters.AddWithValue("@category_name", request.CategoryName.Trim());
        command.Parameters.AddWithValue("@icon", string.IsNullOrWhiteSpace(request.Icon) ? DBNull.Value : request.Icon.Trim());
        command.Parameters.AddWithValue("@budget_id", request.BudgetId.HasValue ? request.BudgetId.Value : DBNull.Value);
        command.Parameters.AddWithValue("@user_id", userId);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    public async Task<bool> DeleteCategoryAsync(int userId, int categoryId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            DELETE FROM category
            WHERE category_id = @category_id
              AND user_id = @user_id;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@category_id", categoryId);
        command.Parameters.AddWithValue("@user_id", userId);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    public async Task<List<CategoryTypeModel>> GetCategoryTypesAsync(int userId, int categoryId, CancellationToken cancellationToken = default)
    {
        var types = new List<CategoryTypeModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT ct.cate_type_id, ct.type_name, ct.description, ct.category_id
            FROM category_type ct
            INNER JOIN category c ON ct.category_id = c.category_id
            WHERE c.user_id = @user_id
              AND c.category_id = @category_id
            ORDER BY ct.type_name;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@category_id", categoryId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var descriptionOrdinal = reader.GetOrdinal("description");

        while (await reader.ReadAsync(cancellationToken))
        {
            types.Add(new CategoryTypeModel
            {
                CateTypeId = reader.GetInt32("cate_type_id"),
                TypeName = reader.GetString("type_name"),
                Description = reader.IsDBNull(descriptionOrdinal) ? null : reader.GetString(descriptionOrdinal),
                CategoryId = reader.GetInt32("category_id")
            });
        }

        return types;
    }

    public async Task<int> CreateCategoryTypeAsync(int userId, int categoryId, CreateCategoryTypeRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string checkSql = @"
            SELECT 1
            FROM category
            WHERE category_id = @category_id
              AND user_id = @user_id
            LIMIT 1;";

        await using (var checkCommand = new MySqlCommand(checkSql, connection))
        {
            checkCommand.Parameters.AddWithValue("@category_id", categoryId);
            checkCommand.Parameters.AddWithValue("@user_id", userId);

            var exists = await checkCommand.ExecuteScalarAsync(cancellationToken);
            if (exists is null)
            {
                throw new KeyNotFoundException("Category not found");
            }
        }

        const string sql = @"
            INSERT INTO category_type (type_name, description, category_id)
            VALUES (@type_name, @description, @category_id);";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@type_name", request.TypeName.Trim());
        command.Parameters.AddWithValue("@description", string.IsNullOrWhiteSpace(request.Description) ? DBNull.Value : request.Description.Trim());
        command.Parameters.AddWithValue("@category_id", categoryId);

        await command.ExecuteNonQueryAsync(cancellationToken);
        return Convert.ToInt32(command.LastInsertedId);
    }

    public async Task<bool> UpdateCategoryTypeAsync(int userId, int cateTypeId, UpdateCategoryTypeRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            UPDATE category_type ct
            INNER JOIN category c ON ct.category_id = c.category_id
            SET ct.type_name = @type_name,
                ct.description = @description
            WHERE ct.cate_type_id = @cate_type_id
              AND c.user_id = @user_id;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@cate_type_id", cateTypeId);
        command.Parameters.AddWithValue("@type_name", request.TypeName.Trim());
        command.Parameters.AddWithValue("@description", string.IsNullOrWhiteSpace(request.Description) ? DBNull.Value : request.Description.Trim());
        command.Parameters.AddWithValue("@user_id", userId);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    public async Task<bool> DeleteCategoryTypeAsync(int userId, int cateTypeId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            DELETE ct
            FROM category_type ct
            INNER JOIN category c ON ct.category_id = c.category_id
            WHERE ct.cate_type_id = @cate_type_id
              AND c.user_id = @user_id;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@cate_type_id", cateTypeId);
        command.Parameters.AddWithValue("@user_id", userId);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }
}