using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Servicefy.Package.ByConfiguration.Generators.Analysis;
using Servicefy.Package.Diagnostics;

namespace Servicefy.Package.ByConfiguration.Generators.Emit;

/// <summary>
/// Validates service and decorator attributes on class declarations.
/// </summary>
internal static class DiagnosticsByConfigurationEmitter
{
    internal static void Emit(
        SourceProductionContext spc,
        (Compilation Compilation, ImmutableArray<ClassDeclarationSyntax> Classes) source)
    {
        var (compilation, classes) = source;

        foreach (var classDecl in classes)
        {
            var model  = compilation.GetSemanticModel(classDecl.SyntaxTree);
            var symbol = model.GetDeclaredSymbol(classDecl) as INamedTypeSymbol;
            if (symbol is null) continue;

            foreach (var attr in symbol.GetAttributes())
                Validate(spc, attr, symbol, compilation);
        }
    }

    // -------------------------------------------------------------------------
    // Validation
    // -------------------------------------------------------------------------

    private static void Validate(
        SourceProductionContext spc,
        AttributeData attr,
        INamedTypeSymbol symbol,
        Compilation compilation)
    {
        var attrLocation  = attr.ApplicationSyntaxReference?.GetSyntax()?.GetLocation();

        if (AttributeParser.TryGetServiceRegistration(attr, out var lifetime, out var explicitType))
        {
            ValidateServiceRegistration(spc, attr, symbol, compilation, lifetime, explicitType, attrLocation);
            return;
        }

        if (AttributeParser.TryGetSelfServiceRegistration(attr, out var selfLifetime))
        {
            ValidateSelfRegistration(spc, symbol, selfLifetime, attrLocation);
            return;
        }

        if (AttributeParser.TryGetKeyedServiceRegistration(attr, out _, out _, out var keyedType))
        {
            ValidateKeyedRegistration(spc, attr, symbol, compilation, keyedType, attrLocation);
            return;
        }

        if (AttributeParser.TryGetDecoratorAttribute(attr))
            ValidateDecoratorAttribute(spc, symbol, attrLocation);
    }

    private static void ValidateDecoratorAttribute(
        SourceProductionContext spc,
        INamedTypeSymbol symbol,
        Location? attrLocation)
    {
        if (symbol.Interfaces.Length != 1)
            spc.ReportDiagnostic(new SVCFY014(attrLocation).CreateDiagnostic(symbol.Name, symbol.Interfaces.Length));
    }

    private static void ValidateServiceRegistration(
        SourceProductionContext spc,
        AttributeData attr,
        INamedTypeSymbol symbol,
        Compilation compilation,
        string? lifetime,
        INamedTypeSymbol? explicitType,
        Location? attrLocation)
    {
        if (lifetime is null)
        {
            spc.ReportDiagnostic(new SVCFY001(attrLocation).CreateDiagnostic(symbol.Name));
            return;
        }

        explicitType ??= AttributeParser.TryGetServiceTypeFromTypeofSyntax(attr, compilation);
        ValidateInterfaceResolution(spc, symbol, explicitType, attrLocation);
    }

    private static void ValidateSelfRegistration(
        SourceProductionContext spc,
        INamedTypeSymbol symbol,
        string? lifetime,
        Location? attrLocation)
    {
        if (lifetime is null)
        {
            spc.ReportDiagnostic(new SVCFY001(attrLocation).CreateDiagnostic(symbol.Name));
            return;
        }

        if (symbol.IsAbstract || symbol.IsStatic)
            spc.ReportDiagnostic(new SVCFY009(attrLocation).CreateDiagnostic(symbol.Name));
    }

    private static void ValidateKeyedRegistration(
        SourceProductionContext spc,
        AttributeData attr,
        INamedTypeSymbol symbol,
        Compilation compilation,
        INamedTypeSymbol? explicitType,
        Location? attrLocation)
    {
        explicitType ??= AttributeParser.TryGetKeyedServiceTypeFromArgs(attr, compilation);
        ValidateInterfaceResolution(spc, symbol, explicitType, attrLocation);
    }

    /// <summary>
    /// Validates that the resolved or inferred service type is consistent with the
    /// interfaces implemented by <paramref name="symbol"/>.
    /// Reports SVCFY002 or SVCFY003 as appropriate.
    /// </summary>
    private static void ValidateInterfaceResolution(
        SourceProductionContext spc,
        INamedTypeSymbol symbol,
        INamedTypeSymbol? explicitType,
        Location? attrLocation)
    {
        if (explicitType is not null)
        {
            if (!symbol.AllInterfaces.Contains(explicitType, SymbolEqualityComparer.Default))
                spc.ReportDiagnostic(new SVCFY002(attrLocation).CreateDiagnostic(symbol.Name, explicitType.Name));
            return;
        }

        if (symbol.Interfaces.Length == 0)
            spc.ReportDiagnostic(new SVCFY003(attrLocation).CreateDiagnostic(symbol.Name));
    }
}
