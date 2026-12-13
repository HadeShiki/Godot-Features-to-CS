using GdFeaturesToCs;
using Godot;

namespace GdFeaturesDemo;

/// <summary>
/// Shows that <see cref="OnReadyAttribute"/> fills private fields, protected fields, and properties.
/// </summary>
public partial class OnReadyDemo : Control
{
    [OnReady("Panel/Content/Title")] private Label _title = null!;
    [OnReady("Panel/Content/Output")] protected Label Output = null!;

    [OnReady("Panel/Content/Body")]
    public Label Body { get; private set; } = null!;

    public override void _Ready()
    {
        this.InitializeGdFeatures();

        _title.Text = "[OnReady]";
        Body.Text = "A private field, a protected field, and a public property were injected.";
        Output.Text = "This label is the protected field Output.";

        GetNode<Button>("Panel/Content/Back").Pressed += () => GetTree().ChangeSceneToFile("res://Main.tscn");
    }
}
