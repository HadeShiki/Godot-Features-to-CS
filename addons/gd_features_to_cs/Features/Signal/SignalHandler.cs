#nullable enable
using System;
using System.Collections.Generic;
using Godot;

namespace GdFeaturesToCs.Features.Signal;

/// <summary>
/// Validates signal delegates that carry <see cref="SignalAttribute"/>.
/// </summary>
/// <remarks>
/// A signal is a nested delegate. Godot accepts it only when the delegate is public, returns
/// <see langword="void"/>, ends with <c>EventHandler</c>, and takes Variant-compatible arguments.
/// </remarks>
public sealed class SignalHandler : FeatureHandler
{
    private const string RequiredSuffix = "EventHandler";

    /// <inheritdoc />
    public override string FeatureName => nameof(SignalAttribute);

    /// <inheritdoc />
    public override bool AppliesTo(TypePlan plan)
    {
        return plan is not null && plan.GetSignals<SignalAttribute>().Count > 0;
    }

    /// <inheritdoc />
    protected override void OnApply(IFeatureTarget target)
    {
        TypePlan plan = target.Plan;
        IReadOnlyList<SignalPlan> signals = plan.GetSignals<SignalAttribute>();
        foreach (SignalPlan signal in signals)
        {
            Validate(target, plan, signal);
        }
    }

    private void Validate(IFeatureTarget target, TypePlan plan, SignalPlan signal)
    {
        if (!typeof(GodotObject).IsAssignableFrom(plan.Type))
        {
            Error(target, $"{plan.Type.Name} declares the signal {signal.Name} but does not derive from GodotObject. Move the signal into a Node or Resource class.");
        }

        if (!signal.IsPublic)
        {
            Error(target, $"{plan.Type.Name}.{signal.Name} is not public. Godot signals must be declared as a public delegate.");
        }

        if (!signal.Name.EndsWith(RequiredSuffix, StringComparison.Ordinal))
        {
            Error(target, $"{plan.Type.Name}.{signal.Name} must end with \"{RequiredSuffix}\". Rename it to {signal.Name}{RequiredSuffix}.");
        }

        if (signal.ReturnType != typeof(void))
        {
            Error(target, $"{plan.Type.Name}.{signal.Name} returns {signal.ReturnType.Name}. A signal delegate must return void.");
        }

        foreach (Type parameterType in signal.ParameterTypes)
        {
            if (!VariantTypeValidator.IsSupported(parameterType))
            {
                Error(target, $"{plan.Type.Name}.{signal.Name} has parameter type {parameterType.Name}, which Godot cannot send through a signal. Use a primitive, a Godot type, an enum, or an array or list of them.");
            }
        }
    }
}
