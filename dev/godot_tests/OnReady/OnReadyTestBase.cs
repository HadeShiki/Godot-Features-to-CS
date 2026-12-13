#nullable enable
using GdFeaturesToCs;
using Godot;

namespace GdFeaturesGodotTests;

/// <summary>
/// Base class with a private <see cref="OnReadyAttribute"/> field. The docs say the addon fills it
/// for a derived type too.
/// </summary>
public partial class OnReadyTestBase : Control
{
    [OnReady("Panel/Title")] private Label _baseTitle = null!;

    protected Label? BaseTitle => _baseTitle;
}
