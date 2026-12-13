using System;
using Godot;

namespace GdFeaturesDemo;

/// <summary>
/// Builds the menu that opens one demo scene per attribute.
/// </summary>
public partial class Main : Control
{
    private static readonly (string Title, string ScenePath)[] Demos =
    {
        ("[OnReady] inject a node into a member", "res://OnReady/OnReadyDemo.tscn"),
        ("[Export] show a value in the inspector", "res://Export/ExportDemo.tscn"),
        ("[ExportRange] limit and clamp a number", "res://ExportRange/ExportRangeDemo.tscn"),
        ("[Tool] run in the editor", "res://Tool/ToolDemo.tscn"),
        ("[Signal] declare and emit a signal", "res://Signal/SignalDemo.tscn"),
    };

    public override void _Ready()
    {
        VBoxContainer menu = GetNode<VBoxContainer>("Content/Menu");

        foreach ((string title, string scenePath) in Demos)
        {
            Button button = new Button { Text = title };
            string target = scenePath;
            button.Pressed += () => GetTree().ChangeSceneToFile(target);
            menu.AddChild(button);
        }
    }
}
