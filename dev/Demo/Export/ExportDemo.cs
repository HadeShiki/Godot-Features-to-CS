using GdFeaturesToCs;
using Godot;

namespace GdFeaturesDemo;

/// <summary>
/// Shows members that <see cref="ExportAttribute"/> exposes to the inspector.
/// </summary>
public partial class ExportDemo : Control
{
    [Export] public int Damage { get; set; } = 10;
    [Export] public string PlayerName { get; set; } = "Hero";
    [Export] public Godot.Collections.Array<string> Tags { get; set; } = new Godot.Collections.Array<string> { "demo", "export" };

    public override void _Ready()
    {
        this.InitializeGdFeatures();

        GetNode<Label>("Panel/Content/Output").Text =
            $"Damage={Damage}, PlayerName={PlayerName}, Tags={string.Join(", ", Tags)}";

        GetNode<Button>("Panel/Content/Back").Pressed += () => GetTree().ChangeSceneToFile("res://Main.tscn");
    }
}
