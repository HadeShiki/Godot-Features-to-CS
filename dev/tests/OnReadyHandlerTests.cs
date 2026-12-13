#nullable enable
using GdFeaturesToCs.Features.OnReady;

namespace GdFeaturesToCs.Tests;

public class OnReadyHandlerTests
{
    private readonly OnReadyHandler _handler = new OnReadyHandler();

    [Fact]
    public void InjectsPrivateProtectedAndPublicMembers()
    {
        OnReadySubject subject = new OnReadySubject();
        StubNode node = new StubNode();
        FakeTarget target = new FakeTarget(subject)
            .WithNode("UI/Title", node)
            .WithNode("%Health", node)
            .WithNode("Panel", node);

        _handler.Apply(target);

        Assert.Empty(target.Errors);
        Assert.Same(node, subject.Title);
        Assert.Same(node, subject.HealthNode);
        Assert.Same(node, subject.Panel);
    }

    [Fact]
    public void ReportsMissingNodeWithPathAndType()
    {
        FakeTarget target = new FakeTarget(new OnReadySubject());

        _handler.Apply(target);

        Assert.Equal(3, target.Errors.Count);
        Assert.Contains("UI/Title", target.Errors[0]);
        Assert.Contains("IStubNode", target.Errors[0]);
    }

    [Fact]
    public void ReportsTypeMismatch()
    {
        TypeMismatchSubject subject = new TypeMismatchSubject();
        FakeTarget target = new FakeTarget(subject).WithNode("UI/Title", new object());

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("IStubNode", target.Errors[0]);
        Assert.Contains("Object", target.Errors[0]);
        Assert.Null(subject.Title);
    }

    [Fact]
    public void ReportsInvalidPath()
    {
        FakeTarget target = new FakeTarget(new InvalidPathSubject());

        _handler.Apply(target);

        Assert.Equal(2, target.Errors.Count);
        Assert.All(target.Errors, error => Assert.Contains("invalid path", error));
    }

    [Fact]
    public void ReportsStaticMember()
    {
        FakeTarget target = new FakeTarget(new StaticSubject());

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("static", target.Errors[0]);
    }

    [Fact]
    public void ReportsReadOnlyField()
    {
        FakeTarget target = new FakeTarget(new ReadOnlySubject());

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("read-only", target.Errors[0]);
    }

    [Fact]
    public void ReportsInitOnlyProperty()
    {
        InitOnlySubject subject = new InitOnlySubject();
        FakeTarget target = new FakeTarget(subject).WithNode("UI/Title", new StubNode());

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("init-only", target.Errors[0]);
        Assert.Null(subject.Value);
    }

    [Fact]
    public void ReportsValueType()
    {
        FakeTarget target = new FakeTarget(new ValueTypeSubject());

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("value type", target.Errors[0]);
    }

    [Fact]
    public void SkipsTypesWithoutOnReadyMembers()
    {
        TypePlan plan = ReflectionCache.GetPlan(typeof(PlainSubject));

        Assert.False(_handler.AppliesTo(plan));
    }
}

internal class OnReadySubject
{
    [OnReady("UI/Title")] private IStubNode _title = null!;
    [OnReady("%Health")] protected IStubNode Health = null!;
    [OnReady("Panel")] private IStubNode? _panel;

    internal IStubNode Title => _title;

    internal IStubNode Panel => _panel!;

    internal IStubNode HealthNode => Health;
}

internal sealed class TypeMismatchSubject
{
    [OnReady("UI/Title")] private IStubNode? _title;

    internal IStubNode? Title => _title;
}

internal sealed class InvalidPathSubject
{
    [OnReady("../Outside")] private IStubNode? _outside;
    [OnReady("res://Scenes/Hud.tscn")] private IStubNode? _absolute;
}

internal sealed class StaticSubject
{
    [OnReady("UI/Title")] private static IStubNode? _title;
}

internal sealed class InitOnlySubject
{
    [OnReady("UI/Title")]
    private IStubNode? Title { get; init; }

    internal IStubNode? Value => Title;
}

internal sealed class ReadOnlySubject
{
    [OnReady("UI/Title")] private readonly IStubNode? _title = null;
}

internal sealed class ValueTypeSubject
{
    [OnReady("Count")] private int _count;
}

internal sealed class PlainSubject
{
    private int _value;
}
