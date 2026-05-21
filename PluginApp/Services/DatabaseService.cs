using MySqlConnector;
using PluginApp.Models;
using System.Data;

namespace PluginApp.Services;

public interface IDatabaseService
{
    Task InitializeDatabaseAsync();
    Task<User?> AuthenticateUserAsync(string username, string password);
    Task<User?> GetUserByUsernameAsync(string username);
    Task CreateUserAsync(User user);
    Task<List<User>> GetAllUsersAsync();
    
    Task<List<Plugin>> GetAllPluginsAsync();
    Task<Plugin?> GetPluginByIdAsync(int id);
    Task CreatePluginAsync(Plugin plugin);
    Task UpdatePluginAsync(Plugin plugin);
    Task DeletePluginAsync(int id);
}

public class DatabaseService : IDatabaseService
{
    private readonly string _connectionString;

    public DatabaseService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? "Server=localhost;Database=pluginapp;User=root;Password=;";
    }

    private MySqlConnection GetConnection() => new(_connectionString);

    public async Task InitializeDatabaseAsync()
    {
        await using var conn = GetConnection();
        await conn.OpenAsync();

        var createUsersTable = @"
            CREATE TABLE IF NOT EXISTS Users (
                Id INT AUTO_INCREMENT PRIMARY KEY,
                Username VARCHAR(50) UNIQUE NOT NULL,
                PasswordHash VARCHAR(255) NOT NULL,
                Role VARCHAR(20) NOT NULL DEFAULT 'User',
                CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
            );";

        var createPluginsTable = @"
            CREATE TABLE IF NOT EXISTS Plugins (
                Id INT AUTO_INCREMENT PRIMARY KEY,
                Name VARCHAR(100) NOT NULL,
                Description TEXT,
                Code LONGTEXT NOT NULL,
                IsActive BOOLEAN DEFAULT TRUE,
                CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
                CreatedBy VARCHAR(50)
            );";

        await using var cmd1 = new MySqlCommand(createUsersTable, conn);
        await cmd1.ExecuteNonQueryAsync();

        await using var cmd2 = new MySqlCommand(createPluginsTable, conn);
        await cmd2.ExecuteNonQueryAsync();

        // Crear usuario admin por defecto si no existe
        var checkAdmin = "SELECT COUNT(*) FROM Users WHERE Username = @username";
        await using var cmdCheck = new MySqlCommand(checkAdmin, conn);
        cmdCheck.Parameters.AddWithValue("@username", "admin");
        var count = Convert.ToInt32(await cmdCheck.ExecuteScalarAsync());
        
        if (count == 0)
        {
            var insertAdmin = @"
                INSERT INTO Users (Username, PasswordHash, Role) 
                VALUES (@username, @password, @role)";
            
            await using var cmdInsert = new MySqlCommand(insertAdmin, conn);
            cmdInsert.Parameters.AddWithValue("@username", "admin");
            cmdInsert.Parameters.AddWithValue("@password", BCrypt.Net.BCrypt.HashPassword("admin123"));
            cmdInsert.Parameters.AddWithValue("@role", "Admin");
            await cmdInsert.ExecuteNonQueryAsync();
        }
    }

    public async Task<User?> AuthenticateUserAsync(string username, string password)
    {
        await using var conn = GetConnection();
        await conn.OpenAsync();

        var sql = "SELECT * FROM Users WHERE Username = @username";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@username", username);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            var passwordHash = reader.GetString("PasswordHash");
            if (BCrypt.Net.BCrypt.Verify(password, passwordHash))
            {
                return new User
                {
                    Id = reader.GetInt32("Id"),
                    Username = reader.GetString("Username"),
                    PasswordHash = passwordHash,
                    Role = reader.GetString("Role"),
                    CreatedAt = reader.GetDateTime("CreatedAt")
                };
            }
        }
        return null;
    }

    public async Task<User?> GetUserByUsernameAsync(string username)
    {
        await using var conn = GetConnection();
        await conn.OpenAsync();

        var sql = "SELECT * FROM Users WHERE Username = @username";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@username", username);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new User
            {
                Id = reader.GetInt32("Id"),
                Username = reader.GetString("Username"),
                PasswordHash = reader.GetString("PasswordHash"),
                Role = reader.GetString("Role"),
                CreatedAt = reader.GetDateTime("CreatedAt")
            };
        }
        return null;
    }

    public async Task CreateUserAsync(User user)
    {
        await using var conn = GetConnection();
        await conn.OpenAsync();

        var sql = @"
            INSERT INTO Users (Username, PasswordHash, Role) 
            VALUES (@username, @password, @role)";
        
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@username", user.Username);
        cmd.Parameters.AddWithValue("@password", user.PasswordHash);
        cmd.Parameters.AddWithValue("@role", user.Role);
        
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<User>> GetAllUsersAsync()
    {
        var users = new List<User>();
        await using var conn = GetConnection();
        await conn.OpenAsync();

        var sql = "SELECT * FROM Users ORDER BY CreatedAt DESC";
        await using var cmd = new MySqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        
        while (await reader.ReadAsync())
        {
            users.Add(new User
            {
                Id = reader.GetInt32("Id"),
                Username = reader.GetString("Username"),
                PasswordHash = reader.GetString("PasswordHash"),
                Role = reader.GetString("Role"),
                CreatedAt = reader.GetDateTime("CreatedAt")
            });
        }
        return users;
    }

    public async Task<List<Plugin>> GetAllPluginsAsync()
    {
        var plugins = new List<Plugin>();
        await using var conn = GetConnection();
        await conn.OpenAsync();

        var sql = "SELECT * FROM Plugins ORDER BY CreatedAt DESC";
        await using var cmd = new MySqlCommand(sql, conn);
        await using var reader = await cmd.ExecuteReaderAsync();
        
        while (await reader.ReadAsync())
        {
            plugins.Add(new Plugin
            {
                Id = reader.GetInt32("Id"),
                Name = reader.GetString("Name"),
                Description = reader.IsDBNull(reader.GetOrdinal("Description")) 
                    ? string.Empty 
                    : reader.GetString("Description"),
                Code = reader.GetString("Code"),
                IsActive = reader.GetBoolean("IsActive"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
                CreatedBy = reader.IsDBNull(reader.GetOrdinal("CreatedBy")) 
                    ? null 
                    : reader.GetString("CreatedBy")
            });
        }
        return plugins;
    }

    public async Task<Plugin?> GetPluginByIdAsync(int id)
    {
        await using var conn = GetConnection();
        await conn.OpenAsync();

        var sql = "SELECT * FROM Plugins WHERE Id = @id";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);

        await using var reader = await cmd.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            return new Plugin
            {
                Id = reader.GetInt32("Id"),
                Name = reader.GetString("Name"),
                Description = reader.IsDBNull(reader.GetOrdinal("Description")) 
                    ? string.Empty 
                    : reader.GetString("Description"),
                Code = reader.GetString("Code"),
                IsActive = reader.GetBoolean("IsActive"),
                CreatedAt = reader.GetDateTime("CreatedAt"),
                CreatedBy = reader.IsDBNull(reader.GetOrdinal("CreatedBy")) 
                    ? null 
                    : reader.GetString("CreatedBy")
            };
        }
        return null;
    }

    public async Task CreatePluginAsync(Plugin plugin)
    {
        await using var conn = GetConnection();
        await conn.OpenAsync();

        var sql = @"
            INSERT INTO Plugins (Name, Description, Code, IsActive, CreatedBy) 
            VALUES (@name, @description, @code, @isActive, @createdBy)";
        
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@name", plugin.Name);
        cmd.Parameters.AddWithValue("@description", (object?)plugin.Description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@code", plugin.Code);
        cmd.Parameters.AddWithValue("@isActive", plugin.IsActive);
        cmd.Parameters.AddWithValue("@createdBy", (object?)plugin.CreatedBy ?? DBNull.Value);
        
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task UpdatePluginAsync(Plugin plugin)
    {
        await using var conn = GetConnection();
        await conn.OpenAsync();

        var sql = @"
            UPDATE Plugins 
            SET Name = @name, Description = @description, Code = @code, IsActive = @isActive 
            WHERE Id = @id";
        
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", plugin.Id);
        cmd.Parameters.AddWithValue("@name", plugin.Name);
        cmd.Parameters.AddWithValue("@description", (object?)plugin.Description ?? DBNull.Value);
        cmd.Parameters.AddWithValue("@code", plugin.Code);
        cmd.Parameters.AddWithValue("@isActive", plugin.IsActive);
        
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task DeletePluginAsync(int id)
    {
        await using var conn = GetConnection();
        await conn.OpenAsync();

        var sql = "DELETE FROM Plugins WHERE Id = @id";
        await using var cmd = new MySqlCommand(sql, conn);
        cmd.Parameters.AddWithValue("@id", id);
        
        await cmd.ExecuteNonQueryAsync();
    }
}
