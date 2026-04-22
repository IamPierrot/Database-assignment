using MySqlConnector;

namespace server.Service;

public interface IMySqlConnectionFactory
{
    MySqlConnection CreateConnection();
}

public class MySqlConnectionFactory(IConfiguration configuration) : IMySqlConnectionFactory
{
    private readonly string _connectionString =
        configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

    public MySqlConnection CreateConnection()
    {
        return new MySqlConnection(_connectionString);
    }
}
