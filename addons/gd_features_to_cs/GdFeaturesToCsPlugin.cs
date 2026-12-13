#if TOOLS
#nullable enable
using GdFeaturesToCs;
using Godot;

namespace GdFeaturesToCs.Editor;

/// <summary>
/// Registers the addon with the Godot editor.
/// </summary>
[Tool]
public partial class GdFeaturesToCsPlugin : EditorPlugin
{
    /// <inheritdoc />
    public override void _EnterTree()
    {
        GdFeatures.ResetDiagnostics();
    }
}
#endif
