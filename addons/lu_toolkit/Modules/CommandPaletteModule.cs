#if TOOLS
#nullable enable
using Godot;
using LuToolkit.Core;
using System;
using System.Collections.Generic;

namespace LuToolkit.Modules;

public sealed class CommandPaletteModule : ILuModule
{
    private const string PaletteDockName = "LuToolkitCommandPalette";
    private const string PaletteTitle = "Command Palette";
    private const string RecentScenesSetting = "lu_toolkit/recent_scenes";
    private const string TriggerText = "Open Command Palette (Ctrl+Shift+P)";
    private const int MaxVisibleResults = 60;
    private const int MaxIndexedFiles = 8000;
    private const int MaxScanDepth = 24;
    private const int MaxRecentScenes = 8;
    private const int PaletteWidth = 640;
    private const int PaletteHeight = 420;
    private const int PrefixScore = 1000;
    private const int SubstringBaseScore = 600;
    private const int SubstringPenaltyCap = 200;
    private const int SubsequenceBaseScore = 300;
    private const int SubsequencePenaltyCap = 250;

    private static readonly Comparison<MatchEntry> MatchOrder = CompareMatches;

    private readonly List<PaletteEntry> _indexBuffer = new();
    private readonly List<PaletteEntry> _visible = new();
    private readonly List<MatchEntry> _matches = new();
    private readonly HashSet<string> _scenePaths = new(StringComparer.Ordinal);
    private readonly List<string> _recentScenes = new();

    private PaletteEntry[] _entries = Array.Empty<PaletteEntry>();
    private EditorPlugin? _plugin;
    private EditorDock? _dock;
    private Button? _openButton;
    private LineEdit? _searchInput;
    private ItemList? _resultList;
    private EditorFileSystem? _fileSystem;
    private int _selectedIndex;
    private bool _indexDirty = true;
    private bool _subscribed;

    public string ModuleName => "Command Palette";

    public void Initialize(EditorPlugin plugin, Control dockContainer)
    {
        _plugin = plugin;
        _fileSystem = EditorInterface.Singleton.GetResourceFilesystem();

        LoadRecentScenes();
        BuildTriggerTab(dockContainer);
        BuildPaletteDock();
        RegisterDefaultCommands();
        Subscribe();
    }

    public void Dispose()
    {
        if (_subscribed)
        {
            LuEventBus.PaletteRequested -= OnPaletteRequested;
            LuEventBus.CommandRegistryChanged -= OnCommandRegistryChanged;

            if (_fileSystem is not null && GodotObject.IsInstanceValid(_fileSystem))
            {
                _fileSystem.FilesystemChanged -= OnFileSystemChanged;
            }

            _subscribed = false;
        }

        if (_openButton is not null && GodotObject.IsInstanceValid(_openButton))
        {
            _openButton.Pressed -= OnOpenButtonPressed;
        }

        if (_searchInput is not null && GodotObject.IsInstanceValid(_searchInput))
        {
            _searchInput.TextChanged -= OnSearchTextChanged;
            _searchInput.GuiInput -= OnSearchGuiInput;
        }

        if (_resultList is not null && GodotObject.IsInstanceValid(_resultList))
        {
            _resultList.ItemSelected -= OnResultItemSelected;
            _resultList.ItemActivated -= OnResultItemActivated;
        }

        if (_dock is not null)
        {
            if (GodotObject.IsInstanceValid(_dock))
            {
                _dock.VisibilityChanged -= OnDockVisibilityChanged;
                _dock.Closed -= OnPaletteClosed;
                _plugin?.RemoveDock(_dock);
                _dock.QueueFree();
            }

            _dock = null;
        }

        _entries = Array.Empty<PaletteEntry>();
        _visible.Clear();
        _indexBuffer.Clear();
        _matches.Clear();
        _scenePaths.Clear();
        _recentScenes.Clear();
        _openButton = null;
        _searchInput = null;
        _resultList = null;
        _fileSystem = null;
        _plugin = null;
    }

    private void BuildTriggerTab(Control dockContainer)
    {
        var root = new VBoxContainer { Name = ModuleName };
        var description = new Label
        {
            Text = "Search commands, scenes and scripts. The palette opens as a floating panel.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };

        _openButton = new Button
        {
            Text = TriggerText,
            TooltipText = "Open the LuToolkit command palette"
        };
        _openButton.Pressed += OnOpenButtonPressed;

        root.AddChild(description);
        root.AddChild(_openButton);
        dockContainer.AddChild(root);
    }

    private void BuildPaletteDock()
    {
        if (_plugin is null)
        {
            return;
        }

        _dock = new EditorDock
        {
            Name = PaletteDockName,
            Title = PaletteTitle,
            IconName = "Search",
            DefaultSlot = EditorDock.DockSlot.None,
            AvailableLayouts = EditorDock.DockLayout.Floating,
            Closable = true,
            DockShortcut = CreatePaletteShortcut()
        };

        var root = new VBoxContainer
        {
            CustomMinimumSize = new Vector2(PaletteWidth, PaletteHeight)
        };

        _searchInput = new LineEdit
        {
            PlaceholderText = "Search commands, scenes and scripts...",
            ClearButtonEnabled = true
        };

        _resultList = new ItemList
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            AllowReselect = false
        };

        _searchInput.TextChanged += OnSearchTextChanged;
        _searchInput.GuiInput += OnSearchGuiInput;
        _resultList.ItemSelected += OnResultItemSelected;
        _resultList.ItemActivated += OnResultItemActivated;
        _dock.VisibilityChanged += OnDockVisibilityChanged;
        _dock.Closed += OnPaletteClosed;

        root.AddChild(_searchInput);
        root.AddChild(_resultList);
        _dock.AddChild(root);
        _plugin.AddDock(_dock);
        _dock.Close();
    }

    private static Shortcut CreatePaletteShortcut()
    {
        var keyEvent = new InputEventKey
        {
            Keycode = Key.P,
            CtrlPressed = true,
            ShiftPressed = true
        };

        var shortcut = new Shortcut();
        shortcut.Events.Add(keyEvent);
        return shortcut;
    }

    private void Subscribe()
    {
        LuEventBus.PaletteRequested += OnPaletteRequested;
        LuEventBus.CommandRegistryChanged += OnCommandRegistryChanged;

        if (_fileSystem is not null)
        {
            _fileSystem.FilesystemChanged += OnFileSystemChanged;
        }

        _subscribed = true;
    }

    private void OnOpenButtonPressed() => LuEventBus.RequestPalette();

    private void OnPaletteRequested() => ShowPalette();

    private void OnCommandRegistryChanged()
    {
        _indexDirty = true;

        if (_dock is not null && _dock.Visible)
        {
            EnsureIndex();
            RefreshResults(_searchInput?.Text ?? string.Empty);
        }
    }

    private void OnFileSystemChanged() => _indexDirty = true;

    private void OnDockVisibilityChanged()
    {
        if (_dock is null || !_dock.Visible)
        {
            return;
        }

        EnsureIndex();
        RefreshResults(_searchInput?.Text ?? string.Empty);
        _searchInput?.GrabFocus();
        _searchInput?.SelectAll();
    }

    private void OnPaletteClosed()
    {
        if (_searchInput is not null && GodotObject.IsInstanceValid(_searchInput))
        {
            _searchInput.Text = string.Empty;
        }
    }

    private void ShowPalette()
    {
        if (_dock is null || !GodotObject.IsInstanceValid(_dock))
        {
            return;
        }

        _dock.MakeVisible();
        EnsureIndex();
        RefreshResults(_searchInput?.Text ?? string.Empty);
        _searchInput?.GrabFocus();
        _searchInput?.SelectAll();
    }

    private void OnSearchTextChanged(string newText) => RefreshResults(newText);

    private void OnSearchGuiInput(InputEvent @event)
    {
        if (@event is not InputEventKey keyEvent || !keyEvent.Pressed || keyEvent.Echo)
        {
            return;
        }

        switch (keyEvent.Keycode)
        {
            case Key.Up:
                MoveSelection(-1);
                _searchInput?.AcceptEvent();
                break;
            case Key.Down:
                MoveSelection(1);
                _searchInput?.AcceptEvent();
                break;
            case Key.Enter:
            case Key.KpEnter:
                ActivateIndex(_selectedIndex);
                _searchInput?.AcceptEvent();
                break;
            case Key.Escape:
                ClosePalette();
                _searchInput?.AcceptEvent();
                break;
        }
    }

    private void MoveSelection(int delta)
    {
        if (_resultList is null || _resultList.ItemCount == 0)
        {
            return;
        }

        _selectedIndex = Mathf.Clamp(_selectedIndex + delta, 0, _resultList.ItemCount - 1);
        _resultList.Select(_selectedIndex);
        _resultList.EnsureCurrentIsVisible();
    }

    private void OnResultItemSelected(long index) => _selectedIndex = (int)index;

    private void OnResultItemActivated(long index) => ActivateIndex((int)index);

    private void ActivateIndex(int index)
    {
        if (index < 0 || index >= _visible.Count)
        {
            return;
        }

        Activate(_visible[index]);
    }

    private void Activate(PaletteEntry entry)
    {
        try
        {
            switch (entry.Kind)
            {
                case PaletteEntryKind.Command:
                    entry.Action?.Invoke();
                    break;
                case PaletteEntryKind.Scene:
                    OpenScene(entry.Path);
                    break;
                case PaletteEntryKind.Script:
                    OpenScript(entry.Path);
                    break;
            }
        }
        catch (Exception exception)
        {
            GD.PushError(
                $"LuToolkit: palette action failed for '{entry.Path}': {exception.Message}");
            return;
        }

        ClosePalette();
    }

    private void ClosePalette()
    {
        if (_dock is not null && GodotObject.IsInstanceValid(_dock))
        {
            _dock.Close();
        }
    }

    private void OpenScene(string path)
    {
        PushRecentScene(path);
        SaveRecentScenes();
        EditorInterface.Singleton.OpenSceneFromPath(path);
    }

    private void PushRecentScene(string path)
    {
        _recentScenes.Remove(path);
        _recentScenes.Insert(0, path);

        if (_recentScenes.Count > MaxRecentScenes)
        {
            _recentScenes.RemoveRange(MaxRecentScenes, _recentScenes.Count - MaxRecentScenes);
        }
    }

    private void LoadRecentScenes()
    {
        _recentScenes.Clear();
        EditorSettings? settings = GetEditorSettings();
        if (settings is null)
        {
            return;
        }

        Variant stored = settings.GetSetting(RecentScenesSetting);
        if (stored.VariantType != Variant.Type.PackedStringArray)
        {
            return;
        }

        foreach (string path in stored.AsStringArray())
        {
            if (IsStaleScene(path) || _recentScenes.Contains(path))
            {
                continue;
            }

            _recentScenes.Add(path);
            if (_recentScenes.Count >= MaxRecentScenes)
            {
                break;
            }
        }
    }

    private void SaveRecentScenes()
    {
        EditorSettings? settings = GetEditorSettings();
        if (settings is null)
        {
            return;
        }

        _recentScenes.RemoveAll(IsStaleScene);

        if (_recentScenes.Count > MaxRecentScenes)
        {
            _recentScenes.RemoveRange(MaxRecentScenes, _recentScenes.Count - MaxRecentScenes);
        }

        settings.SetSetting(RecentScenesSetting, Variant.From(_recentScenes.ToArray()));
    }

    private static bool IsStaleScene(string path)
    {
        return !path.StartsWith("res://", StringComparison.Ordinal) || !FileAccess.FileExists(path);
    }

    private static EditorSettings? GetEditorSettings()
    {
        return EditorInterface.Singleton.GetEditorSettings();
    }

    private void OpenScript(string path)
    {
        Script? script = ResourceLoader.Load<Script>(path);
        if (script is null)
        {
            GD.PushError($"LuToolkit: script not found at {path}");
            return;
        }

        EditorInterface.Singleton.EditScript(script);
    }

    private void RefreshResults(string query)
    {
        if (_resultList is null || !GodotObject.IsInstanceValid(_resultList))
        {
            return;
        }

        _resultList.Clear();
        _visible.Clear();
        _selectedIndex = 0;

        string needle = query.Trim().ToLowerInvariant();
        if (needle.Length == 0)
        {
            AddRecentEntries();
            AddCommandEntries(_visible);
        }
        else
        {
            CollectMatches(needle);
        }

        if (_resultList.ItemCount > 0)
        {
            _resultList.Select(0);
        }
    }

    private void AddRecentEntries()
    {
        for (int index = 0; index < _recentScenes.Count; index++)
        {
            string path = _recentScenes[index];
            AddVisible(new PaletteEntry(
                $"Recent > {ToDisplayPath(path)}",
                path.ToLowerInvariant(),
                PaletteEntryKind.Scene,
                path,
                null));
        }
    }

    private void CollectMatches(string needle)
    {
        _matches.Clear();
        ReadOnlySpan<char> needleSpan = needle.AsSpan();

        for (int index = 0; index < _entries.Length; index++)
        {
            PaletteEntry entry = _entries[index];
            int score = Score(entry.SearchText, needleSpan);
            if (score < 0)
            {
                continue;
            }

            _matches.Add(new MatchEntry(score, index));
        }

        _matches.Sort(MatchOrder);

        int take = Math.Min(MaxVisibleResults, _matches.Count);
        for (int index = 0; index < take; index++)
        {
            AddVisible(_entries[_matches[index].Index]);
        }
    }

    private void AddVisible(PaletteEntry entry)
    {
        _visible.Add(entry);
        _resultList?.AddItem(entry.Display);
    }

    private void AddCommandEntries(List<PaletteEntry> target)
    {
        IReadOnlyList<LuCommand> commands = LuCommandRegistry.Commands;

        for (int index = 0; index < commands.Count; index++)
        {
            LuCommand command = commands[index];
            string searchText = $"{command.DisplayName} {command.Keywords}".ToLowerInvariant();

            target.Add(new PaletteEntry(
                command.DisplayName,
                searchText,
                PaletteEntryKind.Command,
                command.DisplayName,
                command.Execute));
        }
    }

    private void EnsureIndex()
    {
        if (!_indexDirty && _entries.Length > 0)
        {
            return;
        }

        _indexBuffer.Clear();
        _scenePaths.Clear();
        AddCommandEntries(_indexBuffer);

        if (_fileSystem is null || !GodotObject.IsInstanceValid(_fileSystem))
        {
            _fileSystem = EditorInterface.Singleton.GetResourceFilesystem();
        }

        if (_fileSystem is not null && !_fileSystem.IsScanning())
        {
            CollectFiles(_fileSystem.GetFilesystem(), 0);
            _indexDirty = false;
        }

        _entries = _indexBuffer.ToArray();
    }

    private void CollectFiles(EditorFileSystemDirectory? directory, int depth)
    {
        if (directory is null || depth > MaxScanDepth || _indexBuffer.Count >= MaxIndexedFiles)
        {
            return;
        }

        int fileCount = directory.GetFileCount();
        for (int index = 0; index < fileCount; index++)
        {
            if (_indexBuffer.Count >= MaxIndexedFiles)
            {
                return;
            }

            string path = directory.GetFilePath(index);

            if (path.EndsWith(".tscn", StringComparison.Ordinal) ||
                path.EndsWith(".scn", StringComparison.Ordinal))
            {
                if (_scenePaths.Add(path))
                {
                    _indexBuffer.Add(new PaletteEntry(
                        $"Scene > {ToDisplayPath(path)}",
                        path.ToLowerInvariant(),
                        PaletteEntryKind.Scene,
                        path,
                        null));
                }

                continue;
            }

            if (path.EndsWith(".cs", StringComparison.Ordinal))
            {
                _indexBuffer.Add(new PaletteEntry(
                    $"Script > {ToDisplayPath(path)}",
                    path.ToLowerInvariant(),
                    PaletteEntryKind.Script,
                    path,
                    null));
            }
        }

        int subdirCount = directory.GetSubdirCount();
        for (int index = 0; index < subdirCount; index++)
        {
            CollectFiles(directory.GetSubdir(index), depth + 1);
        }
    }

    private static int Score(string text, ReadOnlySpan<char> needle)
    {
        ReadOnlySpan<char> haystack = text.AsSpan();
        int direct = haystack.IndexOf(needle, StringComparison.Ordinal);

        if (direct == 0)
        {
            return PrefixScore;
        }

        if (direct > 0)
        {
            return SubstringBaseScore - Math.Min(direct, SubstringPenaltyCap);
        }

        int position = 0;
        int gaps = 0;

        for (int index = 0; index < needle.Length; index++)
        {
            int found = haystack[position..].IndexOf(needle[index]);
            if (found < 0)
            {
                return -1;
            }

            gaps += found;
            position += found + 1;
        }

        return SubsequenceBaseScore - Math.Min(gaps, SubsequencePenaltyCap);
    }

    private static int CompareMatches(MatchEntry left, MatchEntry right)
    {
        if (left.Score != right.Score)
        {
            return right.Score.CompareTo(left.Score);
        }

        return left.Index.CompareTo(right.Index);
    }

    private static string ToDisplayPath(string path)
    {
        const string Prefix = "res://";
        return path.StartsWith(Prefix, StringComparison.Ordinal) ? path[Prefix.Length..] : path;
    }

    private static void RegisterDefaultCommands()
    {
        LuCommandRegistry.Register(new LuCommand(
            "Save All Scenes",
            "Scene",
            () => EditorInterface.Singleton.SaveAllScenes(),
            "save write persist"));

        LuCommandRegistry.Register(new LuCommand(
            "Reload Current Scene",
            "Scene",
            ReloadCurrentScene,
            "reload refresh reopen"));

        LuCommandRegistry.Register(new LuCommand(
            "Copy Selected Node Path",
            "Node",
            CopySelectedNodePath,
            "clipboard path copy"));

        LuCommandRegistry.Register(new LuCommand(
            "Print Selected Node Info",
            "Node",
            PrintSelectedNodeInfo,
            "log debug info"));
    }

    private static void ReloadCurrentScene()
    {
        Node? root = EditorInterface.Singleton.GetEditedSceneRoot();
        if (root is null || string.IsNullOrEmpty(root.SceneFilePath))
        {
            GD.PushWarning("LuToolkit: there is no edited scene to reload");
            return;
        }

        EditorInterface.Singleton.ReloadSceneFromPath(root.SceneFilePath);
    }

    private static void CopySelectedNodePath()
    {
                EditorSelection selection = EditorInterface.Singleton.GetSelection();
        Godot.Collections.Array<Node> selected = selection.GetSelectedNodes();
        if (selected.Count == 0)
        {
            GD.PushWarning("LuToolkit: select a node first");
            return;
        }

        string nodePath = selected[0].GetPath().ToString();
        DisplayServer.ClipboardSet(nodePath);
        GD.Print($"[LuToolkit] Copied node path: {nodePath}");
    }

    private static void PrintSelectedNodeInfo()
    {
                EditorSelection selection = EditorInterface.Singleton.GetSelection();
        Godot.Collections.Array<Node> selected = selection.GetSelectedNodes();

        foreach (Node node in selected)
        {
            GD.Print($"[LuToolkit] {node.Name} ({node.GetType().Name}) -> {node.GetPath()}");
        }
    }

    private enum PaletteEntryKind
    {
        Command,
        Scene,
        Script
    }

    private readonly struct PaletteEntry
    {
        public string Display { get; }

        public string SearchText { get; }

        public PaletteEntryKind Kind { get; }

        public string Path { get; }

        public Action? Action { get; }

        public PaletteEntry(
            string display,
            string searchText,
            PaletteEntryKind kind,
            string path,
            Action? action)
        {
            Display = display;
            SearchText = searchText;
            Kind = kind;
            Path = path;
            Action = action;
        }
    }

    private readonly struct MatchEntry
    {
        public int Score { get; }

        public int Index { get; }

        public MatchEntry(int score, int index)
        {
            Score = score;
            Index = index;
        }
    }
}
#endif
