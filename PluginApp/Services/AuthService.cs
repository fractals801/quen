using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace PluginApp.Services;

public interface IAuthService
{
    Task<bool> SignInAsync(string username, string role);
    Task SignOutAsync();
    Task<string?> GetCurrentUsernameAsync(ClaimsPrincipal user);
    Task<string?> GetCurrentRoleAsync(ClaimsPrincipal user);
    Task<bool> IsUserInRoleAsync(ClaimsPrincipal user, string role);
}

public class AuthService : IAuthService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public AuthService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public async Task<bool> SignInAsync(string username, string role)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.Name, username),
            new Claim(ClaimTypes.Role, role),
            new Claim("UserId", username)
        };

        var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var authProperties = new AuthenticationProperties();

        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null)
            return false;

        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(claimsIdentity),
            authProperties);

        return true;
    }

    public async Task SignOutAsync()
    {
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null)
            return;

        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    public Task<string?> GetCurrentUsernameAsync(ClaimsPrincipal user)
    {
        return Task.FromResult(user.Identity?.Name);
    }

    public Task<string?> GetCurrentRoleAsync(ClaimsPrincipal user)
    {
        return Task.FromResult(user.FindFirst(ClaimTypes.Role)?.Value);
    }

    public Task<bool> IsUserInRoleAsync(ClaimsPrincipal user, string role)
    {
        return Task.FromResult(user.IsInRole(role));
    }
}
