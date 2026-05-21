using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using System.Reflection;
using System.Runtime.Loader;

namespace PluginApp.Services;

public interface IPluginService
{
    Task<object?> ExecutePluginAsync(string pluginCode, string methodName, object[] parameters);
    Task<bool> ValidatePluginCodeAsync(string code);
    Task<Assembly?> LoadPluginAsync(string pluginCode);
}

public class PluginService : IPluginService
{
    private readonly AssemblyLoadContext _loadContext;
    private readonly Dictionary<string, Assembly> _loadedAssemblies = new();

    public PluginService()
    {
        _loadContext = new AssemblyLoadContext(isCollectible: true);
    }

    public async Task<bool> ValidatePluginCodeAsync(string code)
    {
        var syntaxTree = CSharpSyntaxTree.ParseText(code);
        var compilation = CreateCompilation(syntaxTree);
        
        var diagnostics = compilation.GetDiagnostics();
        var errors = diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
        
        return !errors.Any();
    }

    public async Task<Assembly?> LoadPluginAsync(string pluginCode)
    {
        try
        {
            var syntaxTree = CSharpSyntaxTree.ParseText(pluginCode);
            var compilation = CreateCompilation(syntaxTree);
            
            using var ms = new MemoryStream();
            var result = compilation.Emit(ms);
            
            if (!result.Success)
            {
                var errors = string.Join("\n", result.Diagnostics.Where(d => d.Severity == DiagnosticSeverity.Error));
                throw new Exception($"Compilation failed: {errors}");
            }

            ms.Position = 0;
            var assembly = _loadContext.LoadFromStream(ms);
            
            var guid = Guid.NewGuid().ToString();
            _loadedAssemblies[guid] = assembly;
            
            return assembly;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error loading plugin: {ex.Message}");
            return null;
        }
    }

    public async Task<object?> ExecutePluginAsync(string pluginCode, string methodName, object[] parameters)
    {
        try
        {
            var assembly = await LoadPluginAsync(pluginCode);
            if (assembly == null)
                return null;

            var types = assembly.GetTypes();
            var pluginType = types.FirstOrDefault(t => 
                t.Name.Equals("Plugin", StringComparison.OrdinalIgnoreCase) ||
                t.Name.Equals("RuntimePlugin", StringComparison.OrdinalIgnoreCase));

            if (pluginType == null)
                throw new Exception("No se encontró la clase Plugin en el código");

            var instance = Activator.CreateInstance(pluginType);
            var method = pluginType.GetMethod(methodName);

            if (method == null)
                throw new Exception($"No se encontró el método {methodName}");

            return method.Invoke(instance, parameters);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error executing plugin: {ex.Message}");
            throw;
        }
    }

    private CSharpCompilation CreateCompilation(SyntaxTree syntaxTree)
    {
        var references = new List<MetadataReference>
        {
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(Console).Assembly.Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.Collections").Location),
            MetadataReference.CreateFromFile(Assembly.Load("System.Linq").Location),
            MetadataReference.CreateFromFile(typeof(System.Data.DataTable).Assembly.Location),
        };

        // Agregar referencias de assemblies cargados dinámicamente
        var loadedAssemblies = AppDomain.CurrentDomain.GetAssemblies();
        foreach (var assembly in loadedAssemblies)
        {
            if (!assembly.IsDynamic && !string.IsNullOrEmpty(assembly.Location))
            {
                try
                {
                    references.Add(MetadataReference.CreateFromFile(assembly.Location));
                }
                catch
                {
                    // Ignorar assemblies que no se pueden cargar
                }
            }
        }

        return CSharpCompilation.Create(
            $"Plugin_{Guid.NewGuid():N}",
            new[] { syntaxTree },
            references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
    }
}

// Clase base para plugins
public abstract class IPlugin
{
    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract object? Execute(params object[] parameters);
}
