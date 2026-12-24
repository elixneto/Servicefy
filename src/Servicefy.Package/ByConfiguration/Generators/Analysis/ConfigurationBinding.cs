using Microsoft.CodeAnalysis;
using Servicefy.Package.ByConfiguration.Models;
using Servicefy.Package.Diagnostics;

namespace Servicefy.Package.ByConfiguration.Generators.Analysis;

internal static class ConfigurationBinding
{
    internal static IReadOnlyList<ConfigurationProperty>? Analyze(
        SourceProductionContext spc, INamedTypeSymbol type, Location? location)
    {
        if (type.TypeKind != TypeKind.Class || type.IsAbstract || type.IsGenericType)
            return Unsupported("the type must be a concrete non-generic class");

        for (var owner = type; owner is not null; owner = owner.ContainingType)
        {
            if (owner.IsFileLocal || owner.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal))
                return Unsupported("the type is inaccessible from generated code");
        }

        if (!type.InstanceConstructors.Any(c => c.DeclaredAccessibility == Accessibility.Public && c.Parameters.Length == 0))
        {
            spc.ReportDiagnostic(new SVCFY006(location).CreateDiagnostic(type.Name));
            return null;
        }

        var properties = new List<ConfigurationProperty>();
        var names = new HashSet<string>(StringComparer.Ordinal);
        for (var current = type; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
        {
            foreach (var member in current.GetMembers())
            {
                if (member.IsStatic || member.DeclaredAccessibility != Accessibility.Public) continue;
                if (member is IFieldSymbol)
                    return Unsupported($"'{member.Name}' is a field, not a property");
                if (member is not IPropertySymbol property || !names.Add(property.Name)) continue;
                if (property.IsIndexer || property.IsRequired || property.GetMethod?.DeclaredAccessibility != Accessibility.Public ||
                    property.SetMethod is not { DeclaredAccessibility: Accessibility.Public, IsInitOnly: false })
                    return Unsupported($"'{property.Name}' must have public get and set accessors and cannot be required or indexed");

                var scalar = property.Type;
                var nullable = scalar.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T;
                if (nullable) scalar = ((INamedTypeSymbol)scalar).TypeArguments[0];

                var name = scalar.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);
                if (scalar.TypeKind != TypeKind.Enum && !IsScalar(scalar, name))
                    return Unsupported($"property '{property.Name}' has unsupported type '{name}'");

                var key = property.GetAttributes()
                    .FirstOrDefault(a => a.AttributeClass?.ToDisplayString() == "Microsoft.Extensions.Configuration.ConfigurationKeyNameAttribute")
                    ?.ConstructorArguments.FirstOrDefault().Value as string;
                properties.Add(new ConfigurationProperty(property.Name, key ?? property.Name, name, nullable, scalar.TypeKind == TypeKind.Enum));
            }
        }

        return properties;

        IReadOnlyList<ConfigurationProperty>? Unsupported(string reason)
        {
            spc.ReportDiagnostic(new SVCFY018(location).CreateDiagnostic(type.Name, reason));
            return null;
        }
    }

    private static bool IsScalar(ITypeSymbol type, string name) =>
        type.SpecialType is SpecialType.System_String or SpecialType.System_Boolean or SpecialType.System_Char
            or SpecialType.System_Byte or SpecialType.System_SByte or SpecialType.System_Int16 or SpecialType.System_UInt16
            or SpecialType.System_Int32 or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64
            or SpecialType.System_Single or SpecialType.System_Double or SpecialType.System_Decimal or SpecialType.System_DateTime
        || name is "global::System.DateTimeOffset" or "global::System.DateOnly" or "global::System.TimeOnly"
            or "global::System.TimeSpan" or "global::System.Guid";
}
