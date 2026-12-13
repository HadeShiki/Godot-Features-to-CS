#nullable enable
using GdFeaturesToCs.Features.ExportRange;
using Godot;

namespace GdFeaturesToCs.Tests;

public class ExportRangeHandlerTests
{
    private readonly ExportRangeHandler _handler = new ExportRangeHandler();

    [Fact]
    public void AcceptsValueInsideRange()
    {
        FakeTarget target = new FakeTarget(new RangeSubject());

        _handler.Apply(target);

        Assert.Empty(target.Errors);
        Assert.Empty(target.Warnings);
    }

    [Fact]
    public void ClampsValueOutsideRange()
    {
        RangeClampSubject subject = new RangeClampSubject();
        FakeTarget target = new FakeTarget(subject);

        _handler.Apply(target);

        Assert.Equal(10, subject.Value);
        Assert.Single(target.Warnings);
        Assert.Contains("Clamped", target.Warnings[0]);
    }

    [Fact]
    public void WarnsWithoutClampingWhenClampIsFalse()
    {
        RangeNoClampSubject subject = new RangeNoClampSubject();
        FakeTarget target = new FakeTarget(subject);

        _handler.Apply(target);

        Assert.Equal(99, subject.Value);
        Assert.Single(target.Warnings);
        Assert.Contains("Clamp = false", target.Warnings[0]);
    }

    [Fact]
    public void AllowsValuesAboveMaxWhenOrGreaterIsSet()
    {
        RangeOrGreaterSubject subject = new RangeOrGreaterSubject();
        FakeTarget target = new FakeTarget(subject);

        _handler.Apply(target);

        Assert.Equal(500, subject.Value);
        Assert.Empty(target.Errors);
        Assert.Empty(target.Warnings);
    }

    [Fact]
    public void ReportsMissingExport()
    {
        FakeTarget target = new FakeTarget(new RangeWithoutExportSubject());

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("[Export]", target.Errors[0]);
    }

    [Fact]
    public void ReportsReversedBounds()
    {
        FakeTarget target = new FakeTarget(new RangeReversedSubject());

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("min greater than max", target.Errors[0]);
    }

    [Fact]
    public void ReportsNonNumericType()
    {
        FakeTarget target = new FakeTarget(new RangeTextSubject());

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("not numeric", target.Errors[0]);
    }

    [Fact]
    public void BuildsTheInspectorHintFromTheConstructor()
    {
        Assert.Equal("0,100,1", new ExportRangeAttribute(0, 100).GetRangeHint());
        Assert.Equal("0,1,0.01", new ExportRangeAttribute(0, 1, 0.01).GetRangeHint());
    }

    [Fact]
    public void SkipsTypesWithoutRanges()
    {
        Assert.False(_handler.AppliesTo(ReflectionCache.GetPlan(typeof(PlainRangeSubject))));
    }
}

internal sealed class RangeSubject
{
    [Export, ExportRange(0, 100)]
    public int Volume { get; set; } = 50;

    [Export(PropertyHint.Range, "0,1,0.01")]
    [ExportRange(0, 1, 0.01)]
    public float Speed { get; set; } = 0.5f;
}

internal sealed class RangeClampSubject
{
    [Export, ExportRange(0, 10)]
    public int Value { get; set; } = 99;
}

internal sealed class RangeNoClampSubject
{
    [Export, ExportRange(0, 10, Clamp = false)]
    public int Value { get; set; } = 99;
}

internal sealed class RangeOrGreaterSubject
{
    [Export, ExportRange(0, 100, OrGreater = true)]
    public int Value { get; set; } = 500;
}

internal sealed class RangeWithoutExportSubject
{
    [ExportRange(0, 1)]
    public float Value { get; set; } = 0.5f;
}

internal sealed class RangeReversedSubject
{
    [Export, ExportRange(10, 0)]
    public int Value { get; set; }
}

internal sealed class RangeTextSubject
{
    [Export, ExportRange(0, 1)]
    public string Text { get; set; } = string.Empty;
}

internal sealed class PlainRangeSubject
{
    public int Value { get; set; }
}
