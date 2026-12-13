using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace GdFeaturesToCs.Analyzers;

/// <summary>
/// Reports <c>[OnReady]</c> members that the addon cannot fill at runtime.
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class OnReadyAnalyzer : DiagnosticAnalyzer
{
    private const string AttributeMetadataName = "GdFeaturesToCs.OnReadyAttribute";

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(
        DiagnosticDescriptors.OnReadyStatic,
        DiagnosticDescriptors.OnReadyReadOnly,
        DiagnosticDescriptors.OnReadyInitOnly,
        DiagnosticDescriptors.OnReadyValueType,
        DiagnosticDescriptors.OnReadyPath);

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.EnableConcurrentExecution();

        context.RegisterCompilationStartAction(start =>
        {
            INamedTypeSymbol? attributeType = start.Compilation.GetTypeByMetadataName(AttributeMetadataName);
            if (attributeType is null)
            {
                return;
            }

            start.RegisterSymbolAction(
                symbolContext => Analyze(symbolContext, attributeType),
                SymbolKind.Field,
                SymbolKind.Property);
        });
    }

    private static void Analyze(SymbolAnalysisContext context, INamedTypeSymbol attributeType)
    {
        ISymbol member = context.Symbol;
        AttributeData? attribute = member.GetAttributes()
            .FirstOrDefault(candidate => SymbolEqualityComparer.Default.Equals(candidate.AttributeClass, attributeType));
        if (attribute is null)
        {
            return;
        }

        ITypeSymbol? memberType = member switch
        {
            IFieldSymbol field => field.Type,
            IPropertySymbol property => property.Type,
            _ => null,
        };
        if (memberType is null)
        {
            return;
        }

        Location memberLocation = member.Locations.FirstOrDefault() ?? Location.None;

        if (member.IsStatic)
        {
            Report(context, DiagnosticDescriptors.OnReadyStatic, memberLocation, member.Name);
            return;
        }

        if (member is IFieldSymbol fieldSymbol && fieldSymbol.IsReadOnly)
        {
            Report(context, DiagnosticDescriptors.OnReadyReadOnly, memberLocation, member.Name);
            return;
        }

        if (member is IPropertySymbol propertySymbol && propertySymbol.SetMethod?.IsInitOnly == true)
        {
            Report(context, DiagnosticDescriptors.OnReadyInitOnly, memberLocation, member.Name);
            return;
        }

        if (memberType.IsValueType)
        {
            Report(context, DiagnosticDescriptors.OnReadyValueType, memberLocation, member.Name, memberType.Name);
            return;
        }

        string? path = attribute.ConstructorArguments.Length == 0
            ? null
            : attribute.ConstructorArguments[0].Value as string;
        if (path is null)
        {
            return;
        }

        string? error = PathRules.GetError(path);
        if (error is null)
        {
            return;
        }

        Location attributeLocation = attribute.ApplicationSyntaxReference?.GetSyntax(context.CancellationToken).GetLocation()
            ?? memberLocation;
        Report(context, DiagnosticDescriptors.OnReadyPath, attributeLocation, member.Name, path, error);
    }

    private static void Report(SymbolAnalysisContext context, DiagnosticDescriptor descriptor, Location location, params object[] arguments)
    {
        context.ReportDiagnostic(Diagnostic.Create(descriptor, location, arguments));
    }
}
