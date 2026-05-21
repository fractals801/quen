using Dapper;
using MySqlConnector;
using PluginApp.Models;

namespace PluginApp.Data;

public class DatabaseContext
{
    private readonly string _connectionString;

    public DatabaseContext(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? throw new InvalidOperationException("Connection string not found");
    }

    public MySqlConnection GetConnection() => new(_connectionString);

    public async Task InitializeDatabaseAsync()
    {
        using var connection = GetConnection();
        await connection.OpenAsync();

        // Create Users table
        const string createUsersTable = @"
            CREATE TABLE IF NOT EXISTS Users (
                Id INT AUTO_INCREMENT PRIMARY KEY,
                Username VARCHAR(100) UNIQUE NOT NULL,
                PasswordHash VARCHAR(255) NOT NULL,
                Role VARCHAR(50) NOT NULL,
                CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP
            )";

        // Create Plugins table
        const string createPluginsTable = @"
            CREATE TABLE IF NOT EXISTS Plugins (
                Id INT AUTO_INCREMENT PRIMARY KEY,
                Name VARCHAR(200) NOT NULL,
                Description TEXT,
                Code LONGTEXT NOT NULL,
                IsActive BOOLEAN DEFAULT TRUE,
                CreatedBy VARCHAR(100) NOT NULL,
                CreatedAt DATETIME DEFAULT CURRENT_TIMESTAMP,
                LastExecuted DATETIME NULL
            )";

        await connection.ExecuteAsync(createUsersTable);
        await connection.ExecuteAsync(createPluginsTable);

        // Check if admin user exists, if not create default users
        var adminExists = await connection.ExecuteScalarAsync<int>(
            "SELECT COUNT(*) FROM Users WHERE Username = @Username",
            new { Username = "admin" });

        if (adminExists == 0)
        {
            // Create default users with BCrypt hashed passwords
            var passwordHasher = new PasswordHasher();
            
            // Admin user
            await connection.ExecuteAsync(@"
                INSERT INTO Users (Username, PasswordHash, Role) 
                VALUES (@Username, @PasswordHash, @Role)",
                new
                {
                    Username = "admin",
                    PasswordHash = passwordHasher.HashPassword("admin123"),
                    Role = "Admin"
                });

            // Developer user
            await connection.ExecuteAsync(@"
                INSERT INTO Users (Username, PasswordHash, Role) 
                VALUES (@Username, @PasswordHash, @Role)",
                new
                {
                    Username = "developer",
                    PasswordHash = passwordHasher.HashPassword("dev123"),
                    Role = "Developer"
                });

            // Regular user
            await connection.ExecuteAsync(@"
                INSERT INTO Users (Username, PasswordHash, Role) 
                VALUES (@Username, @PasswordHash, @Role)",
                new
                {
                    Username = "user",
                    PasswordHash = passwordHasher.HashPassword("user123"),
                    Role = "User"
                });
        }
    }

    // User operations
    public async Task<User?> GetUserByUsernameAsync(string username)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();
        
        return await connection.QueryFirstOrDefaultAsync<User>(
            "SELECT * FROM Users WHERE Username = @Username",
            new { Username = username });
    }

    public async Task<int> CreateUserAsync(User user)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();
        
        return await connection.ExecuteAsync(@"
            INSERT INTO Users (Username, PasswordHash, Role) 
            VALUES (@Username, @PasswordHash, @Role)",
            user);
    }

    // Plugin operations
    public async Task<IEnumerable<Plugin>> GetAllPluginsAsync()
    {
        using var connection = GetConnection();
        await connection.OpenAsync();
        
        return await connection.QueryAsync<Plugin>("SELECT * FROM Plugins ORDER BY CreatedAt DESC");
    }

    public async Task<Plugin?> GetPluginByIdAsync(int id)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();
        
        return await connection.QueryFirstOrDefaultAsync<Plugin>(
            "SELECT * FROM Plugins WHERE Id = @Id",
            new { Id = id });
    }

    public async Task<int> CreatePluginAsync(Plugin plugin)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();
        
        return await connection.ExecuteAsync(@"
            INSERT INTO Plugins (Name, Description, Code, IsActive, CreatedBy) 
            VALUES (@Name, @Description, @Code, @IsActive, @CreatedBy)",
            plugin);
    }

    public async Task<int> UpdatePluginAsync(Plugin plugin)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();
        
        return await connection.ExecuteAsync(@"
            UPDATE Plugins 
            SET Name = @Name, Description = @Description, Code = @Code, 
                IsActive = @IsActive, LastExecuted = @LastExecuted
            WHERE Id = @Id",
            plugin);
    }

    public async Task<int> DeletePluginAsync(int id)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();
        
        return await connection.ExecuteAsync(
            "DELETE FROM Plugins WHERE Id = @Id",
            new { Id = id });
    }

    public async Task<int> TogglePluginStatusAsync(int id, bool isActive)
    {
        using var connection = GetConnection();
        await connection.OpenAsync();
        
        return await connection.ExecuteAsync(@"
            UPDATE Plugins SET IsActive = @IsActive WHERE Id = @Id",
            new { IsActive = isActive, Id = id });
    }
}
