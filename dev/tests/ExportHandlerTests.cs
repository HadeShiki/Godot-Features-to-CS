#nullable enable
using System;
using System.Collections.Generic;
using GdFeaturesToCs.Features.Export;
using Godot;

namespace GdFeaturesToCs.Tests;

public class ExportHandlerTests
{
    private readonly ExportHandler _handler = new ExportHandler();

    [Fact]
    public void AcceptsSupportedMembers()
    {
        FakeTarget target = new FakeTarget(new ExportSubject());

        _handler.Apply(target);

        Assert.Empty(target.Errors);
    }

    [Fact]
    public void ReportsStaticMember()
    {
        FakeTarget target = new FakeTarget(new StaticExportSubject());

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("static", target.Errors[0]);
    }

    [Fact]
    public void ReportsReadOnlyField()
    {
        FakeTarget target = new FakeTarget(new ReadOnlyExportSubject());

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("read-only", target.Errors[0]);
    }

    [Fact]
    public void ReportsUnsupportedType()
    {
        FakeTarget target = new FakeTarget(new UnsupportedExportSubject());

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains(nameof(DateTime), target.Errors[0]);
    }

    [Fact]
    public void ReportsPropertyWithoutGetter()
    {
        FakeTarget target = new FakeTarget(new SetterOnlyExportSubject());

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("getter", target.Errors[0]);
    }

    [Fact]
    public void SkipsTypesWithoutExports()
    {
        Assert.False(_handler.AppliesTo(ReflectionCache.GetPlan(typeof(PlainExportSubject))));
    }
}

internal sealed class ExportSubject
{
    [Export] public int Speed { get; set; } = 5;
    [Export] public List<Vector2> Points { get; } = new List<Vector2>();
    [Export] private string _name = string.Empty;
}

internal sealed class StaticExportSubject
{
    [Export] private static int _speed;
}

internal sealed class ReadOnlyExportSubject
{
    [Export] private readonly int _speed = 1;
}

internal sealed class UnsupportedExportSubject
{
    [Export] private DateTime _time;
}

internal sealed class SetterOnlyExportSubject
{
    [Export]
    private int Value
    {
        set { _value = value; }
    }

    private int _value;
}

internal sealed class PlainExportSubject
{
    private int _value;
}
