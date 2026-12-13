#nullable enable
using Godot;

namespace GdFeaturesToCs.Features.Tool;

/// <summary>
/// Validates classes that carry <see cref="ToolAttribute"/> and confirms that they can run in the editor.
/// </summary>
/// <remarks>
/// Godot itself runs <c>[Tool]</c> scripts in the editor. This handler adds the checks that Godot
/// reports late, or not at all, so the problem is visible when the node is ready.
/// </remarks>
public sealed class ToolHandler : FeatureHandler
{
    /// <inheritdoc />
    public override string FeatureName => nameof(ToolAttribute);

    /// <inheritdoc />
    public override bool AppliesTo(TypePlan plan)
    {
        return plan is not null && plan.GetTypeAttribute<ToolAttribute>() is not null;
    }

    /// <inheritdoc />
    protected override void OnApply(IFeatureTarget target)
    {
        TypePlan plan = target.Plan;
        if (plan.GetTypeAttribute<ToolAttribute>() is null)
        {
            return;
        }

        if (!typeof(GodotObject).IsAssignableFrom(plan.Type))
        {
            Error(target, $"{plan.Type.Name} has [Tool] but does not derive from GodotObject. Godot can run only node and resource scripts in the editor. Derive from Node or Resource, or remove [Tool].");
            return;
        }

        if (plan.Type.IsAbstract)
        {
            Warning(target, $"{plan.Type.Name} is abstract, so Godot never creates it. Remove [Tool] from the abstract base class.");
        }

        if (!typeof(Node).IsAssignableFrom(plan.Type) && !typeof(Resource).IsAssignableFrom(plan.Type))
        {
            Warning(target, $"{plan.Type.Name} has [Tool] but is not a Node or a Resource. Godot runs [Tool] only for node and resource scripts.");
        }
    }
}
