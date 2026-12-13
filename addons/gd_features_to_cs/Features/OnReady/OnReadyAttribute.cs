#nullable enable
using System;

namespace GdFeaturesToCs;

/// <summary>
/// Injects a child node into a field or property when feature initialization runs.
/// This is the C# equivalent of GDScript <c>@onready var label = $UI/Title</c>.
/// </summary>
/// <remarks>
/// The path is relative to the node that calls <see cref="GdFeatures.InitializeGdFeatures(Godot.Node)"/>.
/// Works on private, protected, and public instance members of reference type.
/// </remarks>
/// <example>
/// <code>
/// public partial class Hud : Node
/// {
///     [OnReady("UI/Title")] private Label _title = null!;
///     [OnReady("%HealthBar")] protected ProgressBar HealthBar { get; private set; } = null!;
///
///     public override void _Ready()
///     {
///         this.InitializeGdFeatures();
///         _title.Text = "Ready";
///     }
/// }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class OnReadyAttribute : Attribute
{
    /// <summary>Initializes a new instance of the <see cref="OnReadyAttribute"/> class.</summary>
    /// <param name="path">A node path relative to the declaring node, such as <c>UI/Title</c> or <c>%HealthBar</c>.</param>
    public OnReadyAttribute(string path)
    {
        Path = path;
    }

    /// <summary>Gets the node path, relative to the node that declares the member.</summary>
    public string Path { get; }
}
