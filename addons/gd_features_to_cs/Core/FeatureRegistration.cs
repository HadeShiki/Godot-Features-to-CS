#nullable enable
using GdFeaturesToCs.Features.Export;
using GdFeaturesToCs.Features.ExportRange;
using GdFeaturesToCs.Features.OnReady;
using GdFeaturesToCs.Features.Signal;
using GdFeaturesToCs.Features.Tool;

namespace GdFeaturesToCs;

/// <summary>
/// Builds the default registry. This is the only file that knows the built-in handlers.
/// </summary>
internal static class FeatureRegistration
{
    internal static FeatureRegistry CreateDefault()
    {
        FeatureRegistry registry = new FeatureRegistry();
        registry.Register(new OnReadyHandler());
        registry.Register(new ExportHandler());
        registry.Register(new ExportRangeHandler());
        registry.Register(new ToolHandler());
        registry.Register(new SignalHandler());
        return registry;
    }
}
