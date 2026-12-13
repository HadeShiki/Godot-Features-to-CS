#nullable enable

namespace GdFeaturesToCs;

/// <summary>
/// Everything a feature handler needs from the node that is initializing.
/// </summary>
/// <remarks>
/// The interface keeps handlers independent from the Godot runtime, so they can be tested
/// without an engine instance. <see cref="NodeFeatureTarget"/> is the runtime implementation.
/// </remarks>
public interface IFeatureTarget
{
    /// <summary>Gets the cached reflection plan of the node type.</summary>
    TypePlan Plan { get; }

    /// <summary>Gets the object whose members are injected, usually the node itself.</summary>
    object Instance { get; }

    /// <summary>Gets a value that is <see langword="true"/> when the code runs inside the editor.</summary>
    bool IsEditor { get; }

    /// <summary>
    /// Resolves a node path that is relative to the target node.
    /// </summary>
    /// <param name="path">A relative node path, for example <c>UI/Title</c> or <c>%HealthBar</c>.</param>
    /// <returns>The node, or <see langword="null"/> when no node exists at the path.</returns>
    object? ResolveNode(string path);

    /// <summary>Reports an error that blocks the feature. The runtime sends it to <see cref="Godot.GD.PushError(string)"/>.</summary>
    /// <param name="message">An actionable message that names the member, the path and the expected type.</param>
    void ReportError(string message);

    /// <summary>Reports a problem that does not block the feature.</summary>
    /// <param name="message">An actionable message.</param>
    void ReportWarning(string message);
}
