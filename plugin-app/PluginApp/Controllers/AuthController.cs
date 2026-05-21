using Microsoft.AspNetCore.Mvc;
using PluginApp.Data;
using PluginApp.Models;
using PluginApp.Services;

namespace PluginApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly DatabaseContext _dbContext;
    private readonly JwtService _jwtService;
    private readonly PasswordHasher _passwordHasher;

    public AuthController(DatabaseContext dbContext, JwtService jwtService, PasswordHasher passwordHasher)
    {
        _dbContext = dbContext;
        _jwtService = jwtService;
        _passwordHasher = passwordHasher;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _dbContext.GetUserByUsernameAsync(request.Username);
        
        if (user == null || !_passwordHasher.VerifyPassword(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "Invalid username or password" });
        }

        var token = _jwtService.GenerateToken(user.Username, user.Role);
        
        return Ok(new LoginResponse
        {
            Token = token,
            Username = user.Username,
            Role = user.Role
        });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        // Only admins can create new users
        var currentUserRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        if (currentUserRole != "Admin")
        {
            return Forbid();
        }

        var existingUser = await _dbContext.GetUserByUsernameAsync(request.Username);
        if (existingUser != null)
        {
            return BadRequest(new { message = "Username already exists" });
        }

        var user = new User
        {
            Username = request.Username,
            PasswordHash = _passwordHasher.HashPassword(request.Password),
            Role = request.Role,
            CreatedAt = DateTime.Now
        };

        await _dbContext.CreateUserAsync(user);
        
        return Ok(new { message = "User created successfully" });
    }

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers()
    {
        var currentUserRole = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;
        if (currentUserRole != "Admin")
        {
            return Forbid();
        }

        // This would need a GetAllUsers method in DatabaseContext
        return Ok(new { message = "Use database query directly or add method" });
    }
}
