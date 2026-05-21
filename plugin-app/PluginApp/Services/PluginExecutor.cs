using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using PluginApp.Models;
using System.Reflection;
using System.Text;

namespace PluginApp.Services;

public interface IPluginExecutor
{
    Task<PluginExecutionResult> ExecuteAsync(Plugin plugin);
}

public class RoslynPluginExecutor : IPluginExecutor
{
    public async Task<PluginExecutionResult> ExecuteAsync(Plugin plugin)
    {
        try
        {
            // Create a unique assembly name for each execution
            var assemblyName = $"Plugin_{plugin.Id}_{DateTime.Now:yyyyMMddHHmmss}";
            
            // Wrap the user code in a class that implements IPlugin
            var wrappedCode = $@"
using System;
using System.Collections.Generic;

namespace DynamicPlugins
{{
    public class DynamicPlugin_{plugin.Id}
    {{
        public string Execute()
        {{
            {plugin.Code}
        }}
    }}
}}";

            // Compile the code
            var syntaxTree = CSharpSyntaxTree.ParseText(wrappedCode);
            
            var references = new List<MetadataReference>
            {
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(Console).Assembly.Location),
                MetadataReference.CreateFromFile(typeof(List<>).Assembly.Location),
                MetadataReference.CreateFromFile(Assembly.Load("System.Runtime").Location),
                MetadataReference.CreateFromFile(Assembly.Load("System.Collections").Location),
                MetadataReference.CreateFromFile(Assembly.Load("netstandard").Location),
            };

            var compilation = CSharpCompilation.Create(assemblyName)
                .WithOptions(new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary))
                .AddReferences(references)
                .AddSyntaxTrees(syntaxTree);

            using var ms = new MemoryStream();
            var result = compilation.Emit(ms);

            if (!result.Success)
            {
                var errors = new StringBuilder();
                foreach (var diagnostic in result.Diagnostics)
                {
                    if (diagnostic.Severity == DiagnosticSeverity.Error)
                    {
                        errors.AppendLine(diagnostic.ToString());
                    }
                }
                
                return new PluginExecutionResult
                {
                    Success = false,
                    Message = "Compilation failed",
                    Output = errors.ToString()
                };
            }

            // Load and execute the assembly
            ms.Position = 0;
            var assembly = Assembly.Load(ms.ToArray());
            
            var type = assembly.GetType($"DynamicPlugins.DynamicPlugin_{plugin.Id}");
            if (type == null)
            {
                return new PluginExecutionResult
                {
                    Success = false,
                    Message = "Plugin class not found"
                };
            }

            var instance = Activator.CreateInstance(type);
            var method = type.GetMethod("Execute");
            
            if (method == null)
            {
                return new PluginExecutionResult
                {
                    Success = false,
                    Message = "Execute method not found"
                };
            }

            var output = method.Invoke(instance, null)?.ToString() ?? string.Empty;

            return new PluginExecutionResult
            {
                Success = true,
                Message = "Plugin executed successfully",
                Output = output
            };
        }
        catch (Exception ex)
        {
            return new PluginExecutionResult
            {
                Success = false,
                Message = $"Execution error: {ex.Message}",
                Output = ex.StackTrace ?? string.Empty
            };
        }
    }
}
