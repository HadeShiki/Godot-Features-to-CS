using GdFeaturesToCs;
using Godot;

namespace GdFeaturesDemo;

/// <summary>
/// Shows a class that runs in the editor because it carries <see cref="ToolAttribute"/>.
/// </summary>
[Tool]
public partial class ToolDemo : Control
{
    [Export] public string Message { get; set; } = "This scene runs inside the editor too.";

    public override void _Ready()
    {
        this.InitializeGdFeatures();

        GetNode<Label>("Panel/Content/Output").Text =
            $"{(Engine.IsEditorHint() ? "Editor" : "Game")}: {Message}";

        GetNode<Button>("Panel/Content/Back").Pressed += () => GetTree().ChangeSceneToFile("res://Main.tscn");
    }
}
