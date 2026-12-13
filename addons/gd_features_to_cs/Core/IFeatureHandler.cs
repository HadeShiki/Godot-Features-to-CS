#nullable enable
using Godot;

namespace GdFeaturesToCs;

/// <summary>
/// A self-contained unit of GDScript-like behaviour that runs when a node is ready.
/// </summary>
/// <remarks>
/// To add a feature:
/// <list type="number">
/// <item>Create a folder under <c>Features/</c>.</item>
/// <item>Implement this interface, usually by deriving from <see cref="FeatureHandler"/>.</item>
/// <item>Register the handler once in <c>Core/FeatureRegistration.cs</c>.</item>
/// </list>
/// No file under <c>Core/</c> needs to change for a new feature.
/// </remarks>
public interface IFeatureHandler
{
    /// <summary>
    /// Gets the unique name of the feature. <see cref="FeatureRegistry"/> uses this name
    /// to replace an existing handler with the same name.
    /// </summary>
    string FeatureName { get; }

    /// <summary>
    /// Runs the feature for one node. The implementation must report problems through
    /// <see cref="GD.PushError(string)"/> and must not throw.
    /// </summary>
    /// <param name="node">The node that called <see cref="GdFeatures.InitializeGdFeatures(Node)"/>.</param>
    void OnNodeReady(Node node);
}
