using Microsoft.AspNetCore.Mvc;
using PluginApp.Models;
using PluginApp.Services;

namespace PluginApp.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IDatabaseService _databaseService;
    private readonly IAuthService _authService;

    public AuthController(IDatabaseService databaseService, IAuthService authService)
    {
        _databaseService = databaseService;
        _authService = authService;
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var user = await _databaseService.AuthenticateUserAsync(request.Username, request.Password);
        
        if (user == null)
        {
            return Unauthorized(new { message = "Usuario o contraseña inválidos" });
        }

        await _authService.SignInAsync(user.Username, user.Role);
        
        return Ok(new 
        { 
            success = true,
            user = new { user.Username, user.Role },
            message = "Login exitoso"
        });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await _authService.SignOutAsync();
        return Ok(new { success = true, message = "Sesión cerrada" });
    }

    [HttpGet("current")]
    public async Task<IActionResult> GetCurrent()
    {
        if (!User.Identity?.IsAuthenticated ?? true)
        {
            return Unauthorized(new { authenticated = false });
        }

        var username = await _authService.GetCurrentUsernameAsync(User);
        var role = await _authService.GetCurrentRoleAsync(User);

        return Ok(new 
        { 
            authenticated = true,
            user = new { Username = username, Role = role }
        });
    }
}

public class LoginRequest
{
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
