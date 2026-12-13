using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace GdFeaturesToCs.Analyzers.Tests;

public class ExportRangeAnalyzerTests
{
    private static Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string member)
    {
        return AnalyzerTestHarness.RunAsync("public class Settings { " + member + " }");
    }

    [Fact]
    public async Task Reports_member_without_export()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "[GdFeaturesToCs.ExportRange(0, 100)] public int Volume { get; set; } = 50;");

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "GDF006");
    }

    [Fact]
    public async Task Reports_min_greater_than_max()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "[Godot.Export, GdFeaturesToCs.ExportRange(100, 0)] public int Volume { get; set; } = 50;");

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "GDF007");
    }

    [Fact]
    public async Task Reports_min_greater_than_max_on_a_field()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "[Godot.Export, GdFeaturesToCs.ExportRange(2.5, 1.5)] public float Speed = 1f;");

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "GDF007");
    }

    [Fact]
    public async Task Ignores_valid_range()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "[Godot.Export, GdFeaturesToCs.ExportRange(0, 100)] public int Volume { get; set; } = 50;");

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Ignores_equal_min_and_max()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "[Godot.Export, GdFeaturesToCs.ExportRange(5, 5)] public int Volume { get; set; } = 5;");

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Ignores_types_without_the_attribute()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzerTestHarness.RunAsync(
            "public class Settings { [Godot.Export] public int Volume { get; set; } }");

        Assert.Empty(diagnostics);
    }
}
