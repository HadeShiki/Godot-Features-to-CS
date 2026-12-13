using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace GdFeaturesToCs.Analyzers.Tests;

public class OnReadyAnalyzerTests
{
    private static Task<ImmutableArray<Diagnostic>> AnalyzeAsync(string member)
    {
        return AnalyzerTestHarness.RunAsync("public class Hud { " + member + " }");
    }

    [Fact]
    public async Task Reports_static_member()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "[GdFeaturesToCs.OnReady(\"UI/Title\")] private static object? _title;");

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "GDF001");
    }

    [Fact]
    public async Task Reports_readonly_field()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "[GdFeaturesToCs.OnReady(\"UI/Title\")] private readonly object? _title = null;");

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "GDF002");
    }

    [Fact]
    public async Task Reports_init_only_property()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "[GdFeaturesToCs.OnReady(\"UI/Title\")] public object? Title { get; init; }");

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "GDF003");
    }

    [Fact]
    public async Task Reports_value_type_member()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "[GdFeaturesToCs.OnReady(\"Count\")] private int _count;");

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "GDF004");
    }

    [Theory]
    [InlineData("")]
    [InlineData("/root/Title")]
    [InlineData("../Title")]
    [InlineData("UI//Title")]
    [InlineData("res://Hud.tscn")]
    public async Task Reports_bad_path(string path)
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "[GdFeaturesToCs.OnReady(\"" + path + "\")] private object? _title;");

        Assert.Contains(diagnostics, diagnostic => diagnostic.Id == "GDF005");
    }

    [Fact]
    public async Task Ignores_valid_members()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzeAsync(
            "[GdFeaturesToCs.OnReady(\"UI/Title\")] private object? _title; " +
            "[GdFeaturesToCs.OnReady(\"%Health\")] public object? Health { get; private set; } " +
            "[GdFeaturesToCs.OnReady(\"UI/Title\")] protected object? Title;");

        Assert.Empty(diagnostics);
    }

    [Fact]
    public async Task Ignores_types_without_the_attribute()
    {
        ImmutableArray<Diagnostic> diagnostics = await AnalyzerTestHarness.RunAsync(
            "public class Hud { private static readonly object? Value = null; private int Count; }");

        Assert.Empty(diagnostics);
    }
}
