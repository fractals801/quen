using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PluginApp.Models;
using PluginApp.Services;

namespace PluginApp.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PluginsController : ControllerBase
{
    private readonly IDatabaseService _databaseService;
    private readonly IPluginService _pluginService;
    private readonly IAuthService _authService;

    public PluginsController(
        IDatabaseService databaseService, 
        IPluginService pluginService,
        IAuthService authService)
    {
        _databaseService = databaseService;
        _pluginService = pluginService;
        _authService = authService;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var plugins = await _databaseService.GetAllPluginsAsync();
        return Ok(plugins);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var plugin = await _databaseService.GetPluginByIdAsync(id);
        if (plugin == null)
            return NotFound();
        
        return Ok(plugin);
    }

    [HttpPost]
    [Authorize(Roles = "Admin,Developer")]
    public async Task<IActionResult> Create([FromBody] CreatePluginRequest request)
    {
        // Validar el código del plugin
        var isValid = await _pluginService.ValidatePluginCodeAsync(request.Code);
        if (!isValid)
        {
            return BadRequest(new { message = "El código del plugin tiene errores de sintaxis" });
        }

        var username = await _authService.GetCurrentUsernameAsync(User);
        
        var plugin = new Plugin
        {
            Name = request.Name,
            Description = request.Description,
            Code = request.Code,
            IsActive = true,
            CreatedBy = username
        };

        await _databaseService.CreatePluginAsync(plugin);
        return CreatedAtAction(nameof(GetById), new { id = plugin.Id }, plugin);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin,Developer")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdatePluginRequest request)
    {
        var plugin = await _databaseService.GetPluginByIdAsync(id);
        if (plugin == null)
            return NotFound();

        // Validar el código del plugin si se está actualizando
        if (!string.IsNullOrEmpty(request.Code))
        {
            var isValid = await _pluginService.ValidatePluginCodeAsync(request.Code);
            if (!isValid)
            {
                return BadRequest(new { message = "El código del plugin tiene errores de sintaxis" });
            }
        }

        plugin.Name = request.Name ?? plugin.Name;
        plugin.Description = request.Description ?? plugin.Description;
        plugin.Code = request.Code ?? plugin.Code;
        plugin.IsActive = request.IsActive ?? plugin.IsActive;

        await _databaseService.UpdatePluginAsync(plugin);
        return Ok(plugin);
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var plugin = await _databaseService.GetPluginByIdAsync(id);
        if (plugin == null)
            return NotFound();

        await _databaseService.DeletePluginAsync(id);
        return NoContent();
    }

    [HttpPost("{id}/execute")]
    public async Task<IActionResult> Execute(int id, [FromBody] ExecutePluginRequest request)
    {
        var plugin = await _databaseService.GetPluginByIdAsync(id);
        if (plugin == null)
            return NotFound();

        if (!plugin.IsActive)
            return BadRequest(new { message = "El plugin no está activo" });

        try
        {
            var result = await _pluginService.ExecutePluginAsync(
                plugin.Code, 
                request.MethodName ?? "Execute", 
                request.Parameters ?? Array.Empty<object>());

            return Ok(new { success = true, result });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = $"Error ejecutando plugin: {ex.Message}" });
        }
    }
}

public class CreatePluginRequest
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
}

public class UpdatePluginRequest
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Code { get; set; }
    public bool? IsActive { get; set; }
}

public class ExecutePluginRequest
{
    public string? MethodName { get; set; }
    public object[]? Parameters { get; set; }
}
