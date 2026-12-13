#if TOOLS
#nullable enable
using Godot;
using System;

namespace LuToolkit.Core;

public interface ILuModule : IDisposable
{
    string ModuleName { get; }

    void Initialize(EditorPlugin plugin, Control dockContainer);
}
#endif
