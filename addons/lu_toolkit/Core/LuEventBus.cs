#if TOOLS
#nullable enable
using System;

namespace LuToolkit.Core;

public static class LuEventBus
{
    public static event Action? PaletteRequested;
    public static event Action? CommandRegistryChanged;
    public static event Action<string>? StatusPosted;
    public static void RequestPalette() => PaletteRequested?.Invoke();

    public static void NotifyCommandRegistryChanged() => CommandRegistryChanged?.Invoke();

    public static void PostStatus(string message) => StatusPosted?.Invoke(message);

    public static void Reset()
    {
        PaletteRequested = null;
        CommandRegistryChanged = null;
        StatusPosted = null;
    }
}
#endif
