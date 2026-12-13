#nullable enable
using GdFeaturesToCs;
using Godot;

namespace GdFeaturesGodotTests;

/// <summary>
/// A <see cref="ToolAttribute"/> script. The editor test plugin instantiates its scene and reads
/// the fields to prove that the script ran inside the editor.
/// </summary>
[Tool]
public partial class ToolProbe : Control
{
    [OnReady("Panel/Title")] public Label Title { get; private set; } = null!;

    public int ReadyCount { get; private set; }

    public bool SawEditor { get; private set; }

    public override void _Ready()
    {
        ReadyCount++;
        SawEditor = Engine.IsEditorHint();
        this.InitializeGdFeatures();
    }
}
