#nullable enable
#if TOOLS
using Godot;

namespace GdFeaturesGodotTests;

/// <summary>
/// Runs the <see cref="ToolAttribute"/> checks when the editor starts. A <c>[Tool]</c> script runs
/// only in editor context, so a normal game run cannot test it.
/// </summary>
[Tool]
public partial class ToolEditorTestPlugin : EditorPlugin
{
    public override void _EnterTree()
    {
        CallDeferred(nameof(RunChecks));
    }

    private void RunChecks()
    {
        TestReport.Start("Tool (editor)");
        TestReport.Check("Engine.IsEditorHint() is true", Engine.IsEditorHint());

        PackedScene? scene = GD.Load<PackedScene>("res://Tool/ToolScene.tscn");
        TestReport.Check("tool scene loads", scene is not null);
        if (scene is null)
        {
            TestReport.Finish(GetTree());
            return;
        }

        ToolProbe probe = scene.Instantiate<ToolProbe>();
        GetTree().Root.AddChild(probe);

        TestReport.Check("tool _Ready ran in the editor", probe.ReadyCount == 1, $"ReadyCount was {probe.ReadyCount}");
        TestReport.Check("tool saw editor context", probe.SawEditor);
        TestReport.Check("tool [OnReady] injected Panel/Title", ReferenceEquals(probe.Title, probe.GetNodeOrNull<Label>("Panel/Title")));
        TestReport.Check("tool node reports the editor hint", probe.IsNodeReady() && Engine.IsEditorHint());

        probe.QueueFree();
        TestReport.Finish(GetTree());
    }
}
#endif
