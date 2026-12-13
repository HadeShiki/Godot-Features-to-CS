#nullable enable
using System;
using System.Collections.Generic;

namespace GdFeaturesToCs.Features.OnReady;

/// <summary>
/// Injects nodes into members that carry <see cref="OnReadyAttribute"/>.
/// </summary>
public sealed class OnReadyHandler : FeatureHandler
{
    /// <inheritdoc />
    public override string FeatureName => nameof(OnReadyAttribute);

    /// <inheritdoc />
    public override bool AppliesTo(TypePlan plan)
    {
        return plan is not null && plan.GetMembers<OnReadyAttribute>().Count > 0;
    }

    /// <inheritdoc />
    protected override void OnApply(IFeatureTarget target)
    {
        TypePlan plan = target.Plan;
        IReadOnlyList<MemberPlan> members = plan.GetMembers<OnReadyAttribute>();
        foreach (MemberPlan member in members)
        {
            Inject(target, plan, member, member.GetAttribute<OnReadyAttribute>()!);
        }
    }

    private void Inject(IFeatureTarget target, TypePlan plan, MemberPlan member, OnReadyAttribute attribute)
    {
        if (member.IsStatic)
        {
            Error(target, $"{Describe(plan, member)} is static. [OnReady] works only on instance members. Remove static, or assign the node in _Ready().");
            return;
        }

        if (member.IsReadOnlyField)
        {
            Error(target, $"{Describe(plan, member)} is read-only. [OnReady] needs a settable field. Remove readonly, or assign the node in _Ready().");
            return;
        }

        if (member.IsInitOnly)
        {
            Error(target, $"{Describe(plan, member)} is init-only. [OnReady] writes the member at runtime, so remove init and use a private set, or assign the node in _Ready().");
            return;
        }

        if (!member.CanWrite)
        {
            Error(target, $"{Describe(plan, member)} has no setter. [OnReady] needs a settable property. Add a private set, or assign the node in _Ready().");
            return;
        }

        if (member.MemberType.IsValueType)
        {
            Error(target, $"{Describe(plan, member)} is a value type ({member.MemberType.Name}). [OnReady] injects nodes, so use a reference type such as Node or Label.");
            return;
        }

        if (!NodePathValidator.TryValidate(attribute.Path, out string? pathError))
        {
            Error(target, $"{Describe(plan, member)} has an invalid path. {pathError}");
            return;
        }

        object? value = target.ResolveNode(attribute.Path);
        if (value is null)
        {
            Error(target, $"{Describe(plan, member)} found no node at \"{attribute.Path}\". Check the path from {plan.Type.Name} and that the node exists in the scene. Expected type: {member.MemberType.Name}.");
            return;
        }

        if (!member.MemberType.IsInstanceOfType(value))
        {
            Error(target, $"\"{attribute.Path}\" is a {value.GetType().Name}, but {Describe(plan, member)} expects {member.MemberType.Name}. Change the member type, or point the path to a matching node.");
            return;
        }

        try
        {
            member.SetValue(target.Instance, value);
        }
        catch (Exception exception)
        {
            Error(target, $"Could not assign \"{attribute.Path}\" to {Describe(plan, member)}. {exception.Message}");
        }
    }
}
