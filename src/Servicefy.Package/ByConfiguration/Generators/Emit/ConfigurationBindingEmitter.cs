using System.Text;
using Microsoft.CodeAnalysis.CSharp;
using Servicefy.Package.ByConfiguration.Generators.Analysis;
using Servicefy.Package.ByConfiguration.Models;

namespace Servicefy.Package.ByConfiguration.Generators.Emit;

internal static class ConfigurationBindingEmitter
{
    internal static void Emit(StringBuilder sb, ConfigurationRegistration registration)
    {
        var type = registration.Impl;
        var section = SymbolDisplay.FormatLiteral(registration.Section, quote: true);
        var singleton = registration.Lifetime == AttributeParser.SingletonLifetime;

        if (singleton)
            sb.AppendLine($"            services.AddSingleton<{type}>(_ =>");
        else
        {
            // Register the reload token separately: Configure<T>(IConfiguration) invokes the reflection binder.
            sb.AppendLine($"            services.AddSingleton<IOptionsChangeTokenSource<{type}>>(");
            sb.AppendLine($"                new ConfigurationChangeTokenSource<{type}>(configuration.GetSection({section})));");
            sb.AppendLine($"            services.Configure<{type}>(options =>");
        }

        sb.AppendLine("            {");
        sb.AppendLine($"                var section = configuration.GetSection({section});");
        if (singleton)
        {
            sb.AppendLine("                if (!section.Exists())");
            sb.AppendLine("                    throw new InvalidOperationException($\"Unable to bind missing section '{section.Path}'.\");");
            sb.AppendLine($"                var options = new {type}();");
        }

        for (var i = 0; i < registration.Properties.Count; i++)
            EmitProperty(sb, registration.Properties[i], i);

        if (singleton) sb.AppendLine("                return options;");
        sb.AppendLine("            });");
        if (!singleton)
            sb.AppendLine($"            services.Add{registration.Lifetime}(sp => sp.GetRequiredService<IOptionsMonitor<{type}>>().CurrentValue);");
    }

    private static void EmitProperty(StringBuilder sb, ConfigurationProperty property, int index)
    {
        var key = SymbolDisplay.FormatLiteral(property.Key, quote: true);
        var value = $"value{index}";
        var target = $"options.@{property.Name}";
        sb.AppendLine($"                if (section[{key}] is string {value})");
        if (property.Type == "string")
        {
            sb.AppendLine($"                    {target} = {value};");
            return;
        }

        var parse = property.Type switch
        {
            _ when property.IsEnum => $"global::System.Enum.TryParse<{property.Type}>({value}, true, out var parsed)",
            "bool" or "char" or "global::System.Guid" => $"{property.Type}.TryParse({value}, out var parsed)",
            _ => $"{property.Type}.TryParse({value}, global::System.Globalization.CultureInfo.InvariantCulture, out var parsed)"
        };
        sb.AppendLine("                {");
        if (property.IsNullable)
            sb.AppendLine($"                    if ({value}.Length == 0) {target} = null;");
        var prefix = property.IsNullable ? "else " : "";
        sb.AppendLine($"                    {prefix}if ({parse}) {target} = parsed;");
        sb.AppendLine($"                    else throw new InvalidOperationException(\"Invalid configuration value for \" + section.GetSection({key}).Path);");
        sb.AppendLine("                }");
    }
}
