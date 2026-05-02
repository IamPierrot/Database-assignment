using MySqlConnector;
using server.Model;

namespace server.Service;

public interface IGroupService
{
    Task<List<GroupModel>> GetMyGroupsAsync(int userId, CancellationToken cancellationToken = default);
    Task<GroupModel?> GetGroupByIdAsync(int userId, int groupId, CancellationToken cancellationToken = default);
    Task<int> CreateGroupAsync(int userId, CreateGroupRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateGroupAsync(int userId, int groupId, UpdateGroupRequest request, CancellationToken cancellationToken = default);
    Task<bool> DeleteGroupAsync(int userId, int groupId, CancellationToken cancellationToken = default);
    Task<bool> JoinGroupAsync(int userId, int groupId, CancellationToken cancellationToken = default);
    Task<bool> LeaveGroupAsync(int userId, int groupId, CancellationToken cancellationToken = default);
    Task<List<GroupMemberModel>> GetMembersAsync(int userId, int groupId, CancellationToken cancellationToken = default);
    Task<bool> AddMemberAsync(int userId, int groupId, string username, CancellationToken cancellationToken = default);
}

public class GroupService(IMySqlConnectionFactory connectionFactory) : IGroupService
{
    private readonly IMySqlConnectionFactory _connectionFactory = connectionFactory;

    public async Task<List<GroupModel>> GetMyGroupsAsync(int userId, CancellationToken cancellationToken = default)
    {
        var groups = new List<GroupModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT g.group_id, g.group_name, g.description
            FROM `group` g
            INNER JOIN user_group ug ON g.group_id = ug.group_id
            WHERE ug.user_id = @user_id
            ORDER BY g.group_name;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var descriptionOrdinal = reader.GetOrdinal("description");

        while (await reader.ReadAsync(cancellationToken))
        {
            groups.Add(new GroupModel
            {
                GroupId = reader.GetInt32("group_id"),
                GroupName = reader.GetString("group_name"),
                Description = reader.IsDBNull(descriptionOrdinal) ? null : reader.GetString(descriptionOrdinal)
            });
        }

        return groups;
    }

    public async Task<GroupModel?> GetGroupByIdAsync(int userId, int groupId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT g.group_id, g.group_name, g.description
            FROM `group` g
            INNER JOIN user_group ug ON g.group_id = ug.group_id
            WHERE ug.user_id = @user_id
              AND g.group_id = @group_id
            LIMIT 1;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@group_id", groupId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        var descriptionOrdinal = reader.GetOrdinal("description");
        return new GroupModel
        {
            GroupId = reader.GetInt32("group_id"),
            GroupName = reader.GetString("group_name"),
            Description = reader.IsDBNull(descriptionOrdinal) ? null : reader.GetString(descriptionOrdinal)
        };
    }

    public async Task<int> CreateGroupAsync(int userId, CreateGroupRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        try
        {
            const string insertGroupSql = @"
                INSERT INTO `group` (group_name, description)
                VALUES (@group_name, @description);";

            await using (var command = new MySqlCommand(insertGroupSql, connection, transaction))
            {
                command.Parameters.AddWithValue("@group_name", request.GroupName.Trim());
                command.Parameters.AddWithValue("@description", string.IsNullOrWhiteSpace(request.Description) ? DBNull.Value : request.Description.Trim());
                await command.ExecuteNonQueryAsync(cancellationToken);

                var groupId = Convert.ToInt32(command.LastInsertedId);

                const string insertMembershipSql = @"
                    INSERT INTO user_group (user_id, group_id)
                    VALUES (@user_id, @group_id);";

                await using (var memberCommand = new MySqlCommand(insertMembershipSql, connection, transaction))
                {
                    memberCommand.Parameters.AddWithValue("@user_id", userId);
                    memberCommand.Parameters.AddWithValue("@group_id", groupId);
                    await memberCommand.ExecuteNonQueryAsync(cancellationToken);
                }

                await transaction.CommitAsync(cancellationToken);
                return groupId;
            }
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<bool> UpdateGroupAsync(int userId, int groupId, UpdateGroupRequest request, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            UPDATE `group` g
            INNER JOIN user_group ug ON g.group_id = ug.group_id
            SET g.group_name = @group_name,
                g.description = @description
            WHERE ug.user_id = @user_id
              AND g.group_id = @group_id;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@group_id", groupId);
        command.Parameters.AddWithValue("@group_name", request.GroupName.Trim());
        command.Parameters.AddWithValue("@description", string.IsNullOrWhiteSpace(request.Description) ? DBNull.Value : request.Description.Trim());

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    public async Task<bool> DeleteGroupAsync(int userId, int groupId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            DELETE g
            FROM `group` g
            INNER JOIN user_group ug ON g.group_id = ug.group_id
            WHERE ug.user_id = @user_id
              AND g.group_id = @group_id;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@group_id", groupId);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    public async Task<bool> JoinGroupAsync(int userId, int groupId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string existsSql = @"
            SELECT 1
            FROM user_group
            WHERE user_id = @user_id AND group_id = @group_id
            LIMIT 1;";

        await using (var existsCommand = new MySqlCommand(existsSql, connection))
        {
            existsCommand.Parameters.AddWithValue("@user_id", userId);
            existsCommand.Parameters.AddWithValue("@group_id", groupId);
            var exists = await existsCommand.ExecuteScalarAsync(cancellationToken);
            if (exists is not null)
            {
                return true;
            }
        }

        const string insertSql = @"
            INSERT INTO user_group (user_id, group_id)
            VALUES (@user_id, @group_id);";

        await using var command = new MySqlCommand(insertSql, connection);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@group_id", groupId);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    public async Task<bool> LeaveGroupAsync(int userId, int groupId, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            DELETE FROM user_group
            WHERE user_id = @user_id
              AND group_id = @group_id;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@group_id", groupId);

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }

    public async Task<List<GroupMemberModel>> GetMembersAsync(int userId, int groupId, CancellationToken cancellationToken = default)
    {
        var members = new List<GroupMemberModel>();

        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT ug.user_id, ug.group_id, ug.joined_at, u.username, u.email
            FROM user_group ug
            INNER JOIN `user` u ON ug.user_id = u.user_id
            WHERE ug.group_id = @group_id
              AND EXISTS (
                  SELECT 1
                  FROM user_group me
                  WHERE me.user_id = @user_id AND me.group_id = @group_id
              )
            ORDER BY u.username;";

        await using var command = new MySqlCommand(sql, connection);
        command.Parameters.AddWithValue("@user_id", userId);
        command.Parameters.AddWithValue("@group_id", groupId);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var joinedAtOrdinal = reader.GetOrdinal("joined_at");

        while (await reader.ReadAsync(cancellationToken))
        {
            members.Add(new GroupMemberModel
            {
                UserId = reader.GetInt32("user_id"),
                GroupId = reader.GetInt32("group_id"),
                JoinedAt = reader.GetDateTime(joinedAtOrdinal),
                Username = reader.GetString("username"),
                Email = reader.GetString("email")
            });
        }

        return members;
    }

    public async Task<bool> AddMemberAsync(int userId, int groupId, string username, CancellationToken cancellationToken = default)
    {
        await using var connection = _connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string canManageSql = @"
            SELECT 1
            FROM user_group
            WHERE user_id = @user_id
              AND group_id = @group_id
            LIMIT 1;";

        await using (var canManageCommand = new MySqlCommand(canManageSql, connection))
        {
            canManageCommand.Parameters.AddWithValue("@user_id", userId);
            canManageCommand.Parameters.AddWithValue("@group_id", groupId);
            var canManage = await canManageCommand.ExecuteScalarAsync(cancellationToken);
            if (canManage is null)
            {
                return false;
            }
        }

        const string lookupSql = @"
            SELECT user_id
            FROM `user`
            WHERE LOWER(username) = LOWER(@username)
            LIMIT 1;";

        int targetUserId;
        await using (var lookupCommand = new MySqlCommand(lookupSql, connection))
        {
            lookupCommand.Parameters.AddWithValue("@username", username.Trim());
            var lookupResult = await lookupCommand.ExecuteScalarAsync(cancellationToken);
            if (lookupResult is null || lookupResult is DBNull)
            {
                return false;
            }

            targetUserId = Convert.ToInt32(lookupResult);
        }

        const string existsSql = @"
            SELECT 1
            FROM user_group
            WHERE user_id = @target_user_id
              AND group_id = @group_id
            LIMIT 1;";

        await using (var existsCommand = new MySqlCommand(existsSql, connection))
        {
            existsCommand.Parameters.AddWithValue("@target_user_id", targetUserId);
            existsCommand.Parameters.AddWithValue("@group_id", groupId);
            var exists = await existsCommand.ExecuteScalarAsync(cancellationToken);
            if (exists is not null)
            {
                return true;
            }
        }

        const string insertSql = @"
            INSERT INTO user_group (user_id, group_id)
            VALUES (@target_user_id, @group_id);";

        await using var insertCommand = new MySqlCommand(insertSql, connection);
        insertCommand.Parameters.AddWithValue("@target_user_id", targetUserId);
        insertCommand.Parameters.AddWithValue("@group_id", groupId);

        var affectedRows = await insertCommand.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows > 0;
    }
}