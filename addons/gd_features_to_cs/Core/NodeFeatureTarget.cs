#nullable enable
using Godot;

namespace GdFeaturesToCs;

/// <summary>
/// Runtime <see cref="IFeatureTarget"/> that wraps a Godot node and sends diagnostics to the engine log.
/// </summary>
internal sealed class NodeFeatureTarget : IFeatureTarget
{
    private readonly Node _node;

    internal NodeFeatureTarget(Node node)
    {
        _node = node;
        Plan = ReflectionCache.GetPlan(node.GetType());
    }

    /// <inheritdoc />
    public TypePlan Plan { get; }

    /// <inheritdoc />
    public object Instance => _node;

    /// <inheritdoc />
    public bool IsEditor => Engine.IsEditorHint();

    /// <inheritdoc />
    public object? ResolveNode(string path)
    {
        return _node.GetNodeOrNull(new NodePath(path));
    }

    /// <inheritdoc />
    public void ReportError(string message)
    {
        Diagnostics.Error(message);
    }

    /// <inheritdoc />
    public void ReportWarning(string message)
    {
        Diagnostics.Warning(message);
    }
}
