#nullable enable
using System.Collections.Generic;
using Godot;

namespace GdFeaturesToCs.Features.Export;

/// <summary>
/// Validates members that carry <see cref="ExportAttribute"/>.
/// </summary>
/// <remarks>
/// Godot declares the exported property, so this handler does not assign values.
/// It reports unsupported declarations before the engine shows a vague inspector error.
/// </remarks>
public sealed class ExportHandler : FeatureHandler
{
    /// <inheritdoc />
    public override string FeatureName => nameof(ExportAttribute);

    /// <inheritdoc />
    public override bool AppliesTo(TypePlan plan)
    {
        return plan is not null && plan.GetMembers<ExportAttribute>().Count > 0;
    }

    /// <inheritdoc />
    protected override void OnApply(IFeatureTarget target)
    {
        TypePlan plan = target.Plan;
        IReadOnlyList<MemberPlan> members = plan.GetMembers<ExportAttribute>();
        foreach (MemberPlan member in members)
        {
            Validate(target, plan, member);
        }
    }

    private void Validate(IFeatureTarget target, TypePlan plan, MemberPlan member)
    {
        if (member.IsStatic)
        {
            Error(target, $"{Describe(plan, member)} is static. Godot cannot export static members. Remove static, or remove [Export].");
            return;
        }

        if (member.IsReadOnlyField)
        {
            Error(target, $"{Describe(plan, member)} is read-only. Godot cannot write an exported readonly field. Remove readonly, or use a property with a setter.");
            return;
        }

        if (!member.CanRead)
        {
            Error(target, $"{Describe(plan, member)} has no getter. An exported property needs a get accessor.");
            return;
        }

        if (!VariantTypeValidator.IsSupported(member.MemberType))
        {
            Error(target, $"{Describe(plan, member)} has type {member.MemberType.Name}, which Godot cannot store in a Variant. Use a primitive, a Godot type, an enum, or an array or list of them.");
        }
    }
}
