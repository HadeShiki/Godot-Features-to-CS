#nullable enable
using System;
using Godot;

namespace GdFeaturesToCs;

/// <summary>
/// Base class for feature handlers. It adapts a Godot <see cref="Node"/> to an
/// <see cref="IFeatureTarget"/> and adds diagnostics helpers.
/// </summary>
/// <remarks>
/// A handler implements <see cref="OnApply"/> only. Argument checks and the node adapter are
/// handled here, so feature code stays short.
/// </remarks>
public abstract class FeatureHandler : IFeatureHandler
{
    /// <inheritdoc />
    public abstract string FeatureName { get; }

    /// <summary>Gets a value that is <see langword="true"/> when the plan contains work for this handler.</summary>
    /// <param name="plan">The reflection plan of the node type.</param>
    /// <returns><see langword="true"/> when <see cref="Apply"/> can do work.</returns>
    public virtual bool AppliesTo(TypePlan plan)
    {
        return plan is not null && plan.HasFeatures;
    }

    /// <summary>Applies the feature to a target. Problems are reported, never thrown.</summary>
    /// <param name="target">The node wrapper to work on.</param>
    /// <exception cref="ArgumentNullException"><paramref name="target"/> is <see langword="null"/>.</exception>
    public void Apply(IFeatureTarget target)
    {
        if (target is null)
        {
            throw new ArgumentNullException(nameof(target));
        }

        OnApply(target);
    }

    /// <inheritdoc />
    public void OnNodeReady(Node node)
    {
        if (node is null)
        {
            throw new ArgumentNullException(nameof(node));
        }

        Apply(new NodeFeatureTarget(node));
    }

    /// <summary>Applies the feature. This is the only method a handler must implement.</summary>
    /// <param name="target">The node wrapper to work on.</param>
    protected abstract void OnApply(IFeatureTarget target);

    /// <summary>Formats a member reference as <c>Type.Member</c> for diagnostics.</summary>
    /// <param name="plan">The plan that owns the member.</param>
    /// <param name="member">The member to describe.</param>
    /// <returns>A short, searchable member name.</returns>
    protected static string Describe(TypePlan plan, MemberPlan member)
    {
        return $"{plan.Type.Name}.{member.Name}";
    }

    /// <summary>Sends an error with the feature prefix.</summary>
    /// <param name="target">The target that collects diagnostics.</param>
    /// <param name="message">The message to send.</param>
    protected void Error(IFeatureTarget target, string message)
    {
        target.ReportError($"[{FeatureName}] {message}");
    }

    /// <summary>Sends a warning with the feature prefix.</summary>
    /// <param name="target">The target that collects diagnostics.</param>
    /// <param name="message">The message to send.</param>
    protected void Warning(IFeatureTarget target, string message)
    {
        target.ReportWarning($"[{FeatureName}] {message}");
    }
}
