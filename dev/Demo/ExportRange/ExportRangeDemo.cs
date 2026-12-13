using GdFeaturesToCs;
using Godot;

namespace GdFeaturesDemo;

/// <summary>
/// Shows an exported number that <see cref="ExportRangeAttribute"/> limits to 0..100.
/// </summary>
public partial class ExportRangeDemo : Control
{
    [Export(PropertyHint.Range, "0,100,1"), ExportRange(0, 100)]
    public int Volume { get; set; } = 120;

    public override void _Ready()
    {
        this.InitializeGdFeatures();

        GetNode<Label>("Panel/Content/Output").Text =
            $"Volume is {Volume}. The scene starts at 120, so the addon clamped it and logged a warning.";

        GetNode<Button>("Panel/Content/Back").Pressed += () => GetTree().ChangeSceneToFile("res://Main.tscn");
    }
}
