using System;
using System.Collections.Immutable;
using System.Globalization;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace GdFeaturesToCs.Analyzers;

/// <summary>
/// Reports <c>[ExportRange]</c> members that the addon cannot check at runtime.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class ExportRangeAnalyzer : DiagnosticAnalyzer
{
    private const string RangeMetadataName = "GdFeaturesToCs.ExportRangeAttribute";
    private const string ExportMetadataName = "Godot.ExportAttribute";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(
        DiagnosticDescriptors.ExportRangeWithoutExport,
        DiagnosticDescriptors.ExportRangeEmpty);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(start =>
        {
            INamedTypeSymbol? rangeType = start.Compilation.GetTypeByMetadataName(RangeMetadataName);
            if (rangeType is null)
            {
                return;
            }

            INamedTypeSymbol? exportType = start.Compilation.GetTypeByMetadataName(ExportMetadataName);
            start.RegisterSymbolAction(
                symbolContext => Analyze(symbolContext, rangeType, exportType),
                SymbolKind.Field,
                SymbolKind.Property);
        });
    }

    private static void Analyze(SymbolAnalysisContext context, INamedTypeSymbol rangeType, INamedTypeSymbol? exportType)
    {
        ISymbol member = context.Symbol;
        AttributeData? attribute = member.GetAttributes()
            .FirstOrDefault(candidate => SymbolEqualityComparer.Default.Equals(candidate.AttributeClass, rangeType));
        if (attribute is null)
        {
            return;
        }

        Location memberLocation = member.Locations.FirstOrDefault() ?? Location.None;
        Location location = attribute.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken).GetLocation()
            ?? memberLocation;

        bool hasExport = exportType is not null && member.GetAttributes()
            .Any(candidate => SymbolEqualityComparer.Default.Equals(candidate.AttributeClass, exportType));
        if (exportType is not null && !hasExport)
        {
            Report(context, DiagnosticDescriptors.ExportRangeWithoutExport, location, member.Name);
            return;
        }

        if (attribute.ConstructorArguments.Length < 2)
        {
            return;
        }

        if (!TryGetNumber(attribute.ConstructorArguments[0], out double min)
            || !TryGetNumber(attribute.ConstructorArguments[1], out double max))
        {
            return;
        }

        if (min <= max)
        {
            return;
        }

        Report(
            context,
            DiagnosticDescriptors.ExportRangeEmpty,
            location,
            member.Name,
            min.ToString(CultureInfo.InvariantCulture),
            max.ToString(CultureInfo.InvariantCulture));
    }

    private static bool TryGetNumber(TypedConstant constant, out double value)
    {
        value = default;
        object? raw = constant.Value;
        if (raw is null)
        {
            return false;
        }

        try
        {
            value = Convert.ToDouble(raw, CultureInfo.InvariantCulture);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static void Report(SymbolAnalysisContext context, DiagnosticDescriptor descriptor, Location location, params object[] arguments)
    {
        context.ReportDiagnostic(Diagnostic.Create(descriptor, location, arguments));
    }
}
