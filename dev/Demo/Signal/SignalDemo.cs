using GdFeaturesToCs;
using Godot;

namespace GdFeaturesDemo;

/// <summary>
/// Shows a signal that <see cref="SignalAttribute"/> declares and the addon validates.
/// </summary>
public partial class SignalDemo : Control
{
    [Signal]
    public delegate void CountedEventHandler(int value);

    private int _count;
    private Label _output = null!;

    public override void _Ready()
    {
        this.InitializeGdFeatures();

        _output = GetNode<Label>("Panel/Content/Output");
        _output.Text = "Press Add to emit Counted.";

        Counted += OnCounted;
        GetNode<Button>("Panel/Content/Add").Pressed += OnAdd;
        GetNode<Button>("Panel/Content/Back").Pressed += () => GetTree().ChangeSceneToFile("res://Main.tscn");
    }

    private void OnAdd()
    {
        _count++;
        EmitSignal(SignalName.Counted, _count);
    }

    private void OnCounted(int value)
    {
        _output.Text = $"Counted fired {value} time(s).";
    }
}
