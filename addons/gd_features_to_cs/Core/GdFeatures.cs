#nullable enable
using System;
using System.Collections.Generic;
using Godot;

namespace GdFeaturesToCs;

/// <summary>
/// Entry point of the addon. Call <see cref="InitializeGdFeatures(Node)"/> once in <c>_Ready()</c>.
/// </summary>
public static class GdFeatures
{
    /// <summary>
    /// Runs every registered feature for this node. Call it at the start of <c>_Ready()</c>.
    /// </summary>
    /// <param name="node">The node that declares the attribute members.</param>
    /// <exception cref="ArgumentNullException"><paramref name="node"/> is <see langword="null"/>.</exception>
    /// <example>
    /// <code>
    /// public override void _Ready()
    /// {
    ///     this.InitializeGdFeatures();
    /// }
    /// </code>
    /// </example>
    public static void InitializeGdFeatures(this Node node)
    {
        InitializeGdFeatures(node, FeatureRegistry.Default);
    }

    /// <summary>
    /// Runs every feature of a custom registry for this node.
    /// </summary>
    /// <param name="node">The node that declares the attribute members.</param>
    /// <param name="registry">The registry to read handlers from.</param>
    /// <exception cref="ArgumentNullException">An argument is <see langword="null"/>.</exception>
    public static void InitializeGdFeatures(this Node node, FeatureRegistry registry)
    {
        if (node is null)
        {
            throw new ArgumentNullException(nameof(node));
        }

        if (registry is null)
        {
            throw new ArgumentNullException(nameof(registry));
        }

        TypePlan plan = ReflectionCache.GetPlan(node.GetType());
        if (!plan.HasFeatures)
        {
            return;
        }

        IReadOnlyList<IFeatureHandler> handlers = registry.Handlers;
        if (handlers.Count == 0)
        {
            return;
        }

        NodeFeatureTarget target = new NodeFeatureTarget(node);
        for (int index = 0; index < handlers.Count; index++)
        {
            IFeatureHandler handler = handlers[index];
            if (handler is FeatureHandler featureHandler && !featureHandler.AppliesTo(plan))
            {
                continue;
            }

            handler.OnNodeReady(node);
        }
    }

    /// <summary>
    /// Clears the list of messages that were already reported. The same message is logged once per
    /// session; call this after you fix a script and reload the editor.
    /// </summary>
    public static void ResetDiagnostics()
    {
        Diagnostics.Reset();
    }
}
