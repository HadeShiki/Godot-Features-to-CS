#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace GdFeaturesToCs.Features.ExportRange;

/// <summary>
/// Validates and optionally clamps members that carry <see cref="ExportRangeAttribute"/>.
/// </summary>
public sealed class ExportRangeHandler : FeatureHandler
{
    /// <inheritdoc />
    public override string FeatureName => nameof(ExportRangeAttribute);

    /// <inheritdoc />
    public override bool AppliesTo(TypePlan plan)
    {
        return plan is not null && plan.GetMembers<ExportRangeAttribute>().Count > 0;
    }

    /// <inheritdoc />
    protected override void OnApply(IFeatureTarget target)
    {
        TypePlan plan = target.Plan;
        IReadOnlyList<MemberPlan> members = plan.GetMembers<ExportRangeAttribute>();
        foreach (MemberPlan member in members)
        {
            Validate(target, plan, member, member.GetAttribute<ExportRangeAttribute>()!);
        }
    }

    private void Validate(IFeatureTarget target, TypePlan plan, MemberPlan member, ExportRangeAttribute attribute)
    {
        if (member.GetAttribute<ExportAttribute>() is null)
        {
            Error(target, $"{Describe(plan, member)} has [ExportRange] but no [Export]. Add [Export] to expose the value, or remove [ExportRange].");
            return;
        }

        if (attribute.Min > attribute.Max)
        {
            Error(target, $"{Describe(plan, member)} has [ExportRange({attribute.Min}, {attribute.Max})] with min greater than max. Swap the values.");
            return;
        }

        if (!IsNumeric(member.MemberType))
        {
            Error(target, $"{Describe(plan, member)} has type {member.MemberType.Name}, which is not numeric. [ExportRange] supports int, long, float, and double members.");
            return;
        }

        if (!member.CanRead)
        {
            return;
        }

        double value;
        try
        {
            object? current = member.GetValue(target.Instance);
            if (current is null)
            {
                return;
            }

            value = Convert.ToDouble(current, CultureInfo.InvariantCulture);
        }
        catch (Exception exception)
        {
            Error(target, $"Could not read {Describe(plan, member)} to check its range. {exception.Message}");
            return;
        }

        double lower = attribute.OrLess ? double.NegativeInfinity : attribute.Min;
        double upper = attribute.OrGreater ? double.PositiveInfinity : attribute.Max;

        if (value >= lower && value <= upper)
        {
            return;
        }

        if (!attribute.Clamp)
        {
            Warning(target, $"{Describe(plan, member)} has value {value}, outside [{attribute.Min}, {attribute.Max}]. Set Clamp = false only when this is intended.");
            return;
        }

        double clamped = Math.Clamp(value, lower, upper);
        try
        {
            object converted = Convert.ChangeType(clamped, member.MemberType, CultureInfo.InvariantCulture);
            member.SetValue(target.Instance, converted);
            Warning(target, $"Clamped {Describe(plan, member)} from {value} to {clamped} to stay inside [{attribute.Min}, {attribute.Max}].");
        }
        catch (Exception exception)
        {
            Error(target, $"Could not clamp {Describe(plan, member)} to [{attribute.Min}, {attribute.Max}]. {exception.Message}");
        }
    }

    private static bool IsNumeric(Type type)
    {
        return type == typeof(int)
            || type == typeof(uint)
            || type == typeof(long)
            || type == typeof(ulong)
            || type == typeof(short)
            || type == typeof(ushort)
            || type == typeof(byte)
            || type == typeof(sbyte)
            || type == typeof(float)
            || type == typeof(double);
    }
}
