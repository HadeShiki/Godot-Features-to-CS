#if TOOLS
#nullable enable
using Godot;
using LuToolkit.Core;
using LuToolkit.Modules;
using System.Collections.Generic;

namespace LuToolkit;

[Tool]
public partial class LuToolkitPlugin : EditorPlugin
{
    private EditorDock? _mainDock;
    private TabContainer? _tabContainer;
    private LuInspectorPlugin? _inspectorPlugin;
    private readonly List<ILuModule> _modules = new();

    public override void _EnterTree()
    {
        _mainDock = new EditorDock
        {
            Name = "LuToolkitDock",
            Title = "LuToolkit",
            DefaultSlot = EditorDock.DockSlot.RightUl,
            AvailableLayouts = EditorDock.DockLayout.All
        };

        _tabContainer = new TabContainer
        {
            Name = "Tabs",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill
        };

        _mainDock.AddChild(_tabContainer);
        AddDock(_mainDock);

        _inspectorPlugin = new LuInspectorPlugin();
        AddInspectorPlugin(_inspectorPlugin);

        _modules.Add(new CommandPaletteModule());
        _modules.Add(new AutomationModule());
        _modules.Add(new SelectionCommandsModule());
        _modules.Add(new HierarchyBatchModule());

        foreach (ILuModule module in _modules)
        {
            module.Initialize(this, _tabContainer);
        }

        GD.Print("[LuToolkit] Loaded on Godot 4.8 (.NET 10)");
    }

    public override void _ExitTree()
    {
        foreach (ILuModule module in _modules)
        {
            module.Dispose();
        }

        _modules.Clear();

        if (_inspectorPlugin is not null)
        {
            RemoveInspectorPlugin(_inspectorPlugin);
            _inspectorPlugin.Dispose();
            _inspectorPlugin = null;
        }

        LuCommandRegistry.Clear();
        LuEventBus.Reset();

        if (_mainDock is not null)
        {
            RemoveDock(_mainDock);
            _mainDock.QueueFree();
        }

        _mainDock = null;
        _tabContainer = null;
    }
}
#endif
