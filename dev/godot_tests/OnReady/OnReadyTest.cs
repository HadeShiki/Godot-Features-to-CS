#nullable enable
using GdFeaturesToCs;
using Godot;

namespace GdFeaturesGodotTests;

/// <summary>
/// Checks on a real engine that <see cref="OnReadyAttribute"/> writes the node at the path.
/// The scene of this script is <c>res://OnReady/OnReadyTest.tscn</c>.
/// </summary>
public partial class OnReadyTest : OnReadyTestBase
{
    [OnReady("Panel/Title")] private Label _title = null!;
    [OnReady("Panel/Body")] public Label Body { get; private set; } = null!;
    [OnReady("Missing/Node")] private Label _missing = null!;
    [OnReady("Other")] private Label _wrongType = null!;

    public override void _Ready()
    {
        this.InitializeGdFeatures();
        TestReport.Start("OnReady");

        Label title = GetNode<Label>("Panel/Title");
        Label body = GetNode<Label>("Panel/Body");

        TestReport.Check("private field points at Panel/Title", ReferenceEquals(_title, title));
        TestReport.Check("property points at Panel/Body", ReferenceEquals(Body, body));
        TestReport.Check("inherited private field is filled", ReferenceEquals(BaseTitle, title));
        TestReport.Check("the injected node keeps its scene text", title.Text == "Injected title", $"text was \"{title.Text}\"");
        TestReport.Check("missing path leaves the member null", _missing is null);
        TestReport.Check("wrong node type leaves the member null", _wrongType is null);

        TestReport.Finish(GetTree());
    }
}
