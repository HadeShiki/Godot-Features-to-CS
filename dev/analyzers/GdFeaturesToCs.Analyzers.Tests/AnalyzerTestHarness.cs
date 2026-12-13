using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace GdFeaturesToCs.Analyzers.Tests;

/// <summary>
/// Compiles one snippet together with small attribute stubs, then runs both analyzers.
/// </summary>
internal static class AnalyzerTestHarness
{
    private const string Stubs = """
        namespace GdFeaturesToCs
        {
            [System.AttributeUsage(System.AttributeTargets.Field | System.AttributeTargets.Property)]
            public sealed class OnReadyAttribute : System.Attribute
            {
                public OnReadyAttribute(string path) { Path = path; }
                public string Path { get; }
            }

            [System.AttributeUsage(System.AttributeTargets.Field | System.AttributeTargets.Property)]
            public sealed class ExportRangeAttribute : System.Attribute
            {
                public ExportRangeAttribute(double min, double max) { Min = min; Max = max; }
                public double Min { get; }
                public double Max { get; }
                public bool OrGreater { get; set; }
                public bool OrLess { get; set; }
                public bool Clamp { get; set; } = true;
            }
        }

        namespace Godot
        {
            [System.AttributeUsage(System.AttributeTargets.Field | System.AttributeTargets.Property)]
            public sealed class ExportAttribute : System.Attribute
            {
            }
        }
        """;

    private static readonly ImmutableArray<MetadataReference> References = CreateReferences();

    internal static async Task<ImmutableArray<Diagnostic>> RunAsync(string source)
    {
        CSharpCompilation compilation = CSharpCompilation.Create(
            "AnalyzerTestAssembly",
            new[] { CSharpSyntaxTree.ParseText(Stubs + source) },
            References,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        Diagnostic[] compileErrors = compilation.GetDiagnostics()
            .Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error)
            .ToArray();
        Assert.Empty(compileErrors);

        ImmutableArray<DiagnosticAnalyzer> analyzers = ImmutableArray.Create<DiagnosticAnalyzer>(
            new OnReadyAnalyzer(),
            new ExportRangeAnalyzer());

        return await compilation.WithAnalyzers(analyzers).GetAnalyzerDiagnosticsAsync();
    }

    private static ImmutableArray<MetadataReference> CreateReferences()
    {
        string trustedAssemblies = (string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!;
        ImmutableArray<MetadataReference>.Builder builder = ImmutableArray.CreateBuilder<MetadataReference>();
        foreach (string path in trustedAssemblies.Split(Path.PathSeparator))
        {
            builder.Add(MetadataReference.CreateFromFile(path));
        }

        return builder.ToImmutable();
    }
}
