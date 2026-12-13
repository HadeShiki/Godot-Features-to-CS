#if TOOLS
#nullable enable
using System;
using System.Collections.Generic;

namespace LuToolkit.Core;

public static class LuCommandRegistry
{
    private static readonly List<LuCommand> CommandsInternal = new();

    public static IReadOnlyList<LuCommand> Commands => CommandsInternal;

    public static void Register(LuCommand command)
    {
        ArgumentNullException.ThrowIfNull(command);
        CommandsInternal.Add(command);
        LuEventBus.NotifyCommandRegistryChanged();
    }

    public static void Clear()
    {
        if (CommandsInternal.Count == 0)
        {
            return;
        }

        CommandsInternal.Clear();
        LuEventBus.NotifyCommandRegistryChanged();
    }
}
#endif
