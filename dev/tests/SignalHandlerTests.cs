#nullable enable
using System;
using GdFeaturesToCs.Features.Signal;
using Godot;

namespace GdFeaturesToCs.Tests;

public class SignalHandlerTests
{
    private readonly SignalHandler _handler = new SignalHandler();

    [Fact]
    public void AcceptsValidSignal()
    {
        FakeTarget target = new FakeTarget(typeof(SignalSubject));

        _handler.Apply(target);

        Assert.Empty(target.Errors);
    }

    [Fact]
    public void ReportsBadDelegateName()
    {
        FakeTarget target = new FakeTarget(typeof(BadNameSignalSubject));

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("EventHandler", target.Errors[0]);
    }

    [Fact]
    public void ReportsPrivateDelegate()
    {
        FakeTarget target = new FakeTarget(typeof(PrivateSignalSubject));

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("not public", target.Errors[0]);
    }

    [Fact]
    public void ReportsNonVoidReturnType()
    {
        FakeTarget target = new FakeTarget(typeof(ReturnSignalSubject));

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("void", target.Errors[0]);
    }

    [Fact]
    public void ReportsUnsupportedParameter()
    {
        FakeTarget target = new FakeTarget(typeof(ParameterSignalSubject));

        _handler.Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains(nameof(DateTime), target.Errors[0]);
    }

    [Fact]
    public void ReportsNonGodotDeclaringType()
    {
        FakeTarget target = new FakeTarget(typeof(PlainSignalSubject));

        _handler.Apply(target);

        Assert.Contains(target.Errors, error => error.Contains("GodotObject"));
    }

    [Fact]
    public void SkipsTypesWithoutSignals()
    {
        Assert.False(_handler.AppliesTo(ReflectionCache.GetPlan(typeof(NoSignalSubject))));
    }
}

internal partial class SignalSubject : GodotObject
{
    [Signal]
    public delegate void DamagedEventHandler(int amount);

    [Signal]
    public delegate void EmptyEventHandler();
}

internal partial class BadNameSignalSubject : GodotObject
{
    [Signal]
    public delegate void Damaged(int amount);
}

internal partial class PrivateSignalSubject : GodotObject
{
    [Signal]
    private delegate void HitEventHandler();
}

internal partial class ReturnSignalSubject : GodotObject
{
    [Signal]
    public delegate int HitEventHandler();
}

internal partial class ParameterSignalSubject : GodotObject
{
    [Signal]
    public delegate void HitEventHandler(DateTime time);
}

internal partial class PlainSignalSubject
{
    [Signal]
    public delegate void HitEventHandler();
}

internal sealed class NoSignalSubject
{
    private int _value = 1;
}
