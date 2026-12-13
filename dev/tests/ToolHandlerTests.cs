#nullable enable
using GdFeaturesToCs.Features.Tool;
using Godot;

namespace GdFeaturesToCs.Tests;

public class ToolHandlerTests
{
    private readonly ToolHandler _handler = new ToolHandler();

    [Fact]
    public void AcceptsToolNode()
    {
        FakeTarget target = new FakeTarget(typeof(ToolSubject));

        _handler.Apply(target);

        Assert.Empty(target.Errors);
        Assert.Empty(target.Warnings);
    }

    [Fact]
    public void ReportsToolOnNonGodotType()
    {
        FakeTarget target = new FakeTarget(typeof(PlainToolSubject));

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("does not derive from GodotObject", target.Errors[0]);
    }

    [Fact]
    public void WarnsAboutAbstractToolClass()
    {
        FakeTarget target = new FakeTarget(typeof(AbstractToolSubject));

        _handler.Apply(target);

        Assert.Empty(target.Errors);
        Assert.Single(target.Warnings);
        Assert.Contains("abstract", target.Warnings[0]);
    }

    [Fact]
    public void SkipsTypesWithoutToolAttribute()
    {
        Assert.False(_handler.AppliesTo(ReflectionCache.GetPlan(typeof(ToollessSubject))));
    }
}

[Tool]
internal partial class ToolSubject : Node
{
}

[Tool]
internal abstract partial class AbstractToolSubject : Node
{
}

[Tool]
internal sealed class PlainToolSubject
{
}

internal sealed class ToollessSubject
{
}
