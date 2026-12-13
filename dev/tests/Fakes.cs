#nullable enable
using System;
using System.Collections.Generic;

namespace GdFeaturesToCs.Tests;

internal sealed class FakeTarget : IFeatureTarget
{
    private readonly Dictionary<string, object> _nodes = new Dictionary<string, object>(StringComparer.Ordinal);

    internal FakeTarget(object instance)
        : this(instance, instance.GetType())
    {
    }

    internal FakeTarget(Type nodeType)
        : this(new object(), nodeType)
    {
    }

    private FakeTarget(object instance, Type nodeType)
    {
        Instance = instance;
        Plan = ReflectionCache.GetPlan(nodeType);
    }

    public TypePlan Plan { get; }

    public object Instance { get; }

    public bool IsEditor { get; set; }

    public List<string> Errors { get; } = new List<string>();

    public List<string> Warnings { get; } = new List<string>();

    internal FakeTarget WithNode(string path, object node)
    {
        _nodes[path] = node;
        return this;
    }

    public object? ResolveNode(string path)
    {
        return _nodes.TryGetValue(path, out object? node) ? node : null;
    }

    public void ReportError(string message)
    {
        Errors.Add(message);
    }

    public void ReportWarning(string message)
    {
        Warnings.Add(message);
    }
}

internal sealed class StubNode : IStubNode
{
}

internal interface IStubNode
{
}


