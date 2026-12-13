#if TOOLS
#nullable enable
using Godot;
using LuToolkit.Core;
using System;
using System.Collections.Generic;

namespace LuToolkit.Modules;

public sealed class AutomationModule : ILuModule
{
    private const string CharacterName = "Character";
    private const string CollisionName = "CollisionShape3D";
    private const string MeshName = "MeshInstance3D";
    private const float CapsuleRadius = 0.4f;
    private const float CapsuleHeight = 1.8f;
    private const int NumberPadWidth = 2;

    private static readonly StringName ScriptProperty = new("script");

    private EditorPlugin? _plugin;
    private LineEdit? _scriptPathInput;
    private LineEdit? _prefixInput;
    private LineEdit? _suffixInput;
    private LineEdit? _typeInput;
    private LineEdit? _groupInput;
    private CheckBox? _numberingCheck;
    private SpinBox? _startNumber;
    private EditorFileDialog? _fileDialog;
    private Button? _createButton;
    private Button? _renameButton;
    private Button? _attachButton;
    private Button? _browseButton;
    private Button? _selectTypeButton;
    private Button? _selectGroupButton;
    private Button? _selectMissingButton;

    public string ModuleName => "Automation";

    public void Initialize(EditorPlugin plugin, Control dockContainer)
    {
        _plugin = plugin;

        var root = new VBoxContainer { Name = ModuleName };
        BuildScaffoldSection(root);
        root.AddChild(new HSeparator());
        BuildRenameSection(root);
        root.AddChild(new HSeparator());
        BuildScriptSection(root);
        root.AddChild(new HSeparator());
        BuildSelectionSection(root);
        dockContainer.AddChild(root);

        RegisterCommands();
    }

    public void Dispose()
    {
        if (_createButton is not null) _createButton.Pressed -= OnCreatePressed;
        if (_renameButton is not null) _renameButton.Pressed -= OnRenamePressed;
        if (_attachButton is not null) _attachButton.Pressed -= OnAttachPressed;
        if (_browseButton is not null) _browseButton.Pressed -= OnBrowsePressed;
        if (_selectTypeButton is not null) _selectTypeButton.Pressed -= OnSelectTypePressed;
        if (_selectGroupButton is not null) _selectGroupButton.Pressed -= OnSelectGroupPressed;
        if (_selectMissingButton is not null)
        {
            _selectMissingButton.Pressed -= OnSelectMissingPressed;
        }

        if (_fileDialog is not null && GodotObject.IsInstanceValid(_fileDialog))
        {
            _fileDialog.FileSelected -= OnScriptFileSelected;
        }

        _plugin = null;
        _scriptPathInput = null;
        _prefixInput = null;
        _suffixInput = null;
        _typeInput = null;
        _groupInput = null;
        _numberingCheck = null;
        _startNumber = null;
        _fileDialog = null;
        _createButton = null;
        _renameButton = null;
        _attachButton = null;
        _browseButton = null;
        _selectTypeButton = null;
        _selectGroupButton = null;
        _selectMissingButton = null;
    }

    private void BuildScaffoldSection(Control root)
    {
        root.AddChild(new Label { Text = "Create Entity" });
        root.AddChild(new Label
        {
            Text = "CharacterBody3D + CollisionShape3D + MeshInstance3D",
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        });

        _createButton = new Button { Text = "Create Character Entity" };
        _createButton.Pressed += OnCreatePressed;
        root.AddChild(_createButton);
    }

    private void BuildRenameSection(Control root)
    {
        root.AddChild(new Label { Text = "Batch Rename" });

        var fields = new HBoxContainer();
        _prefixInput = new LineEdit
        {
            PlaceholderText = "Prefix",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        _suffixInput = new LineEdit
        {
            PlaceholderText = "Suffix",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        fields.AddChild(_prefixInput);
        fields.AddChild(_suffixInput);
        root.AddChild(fields);

        var numbering = new HBoxContainer();
        _numberingCheck = new CheckBox { Text = "Number", ButtonPressed = true };
        _startNumber = new SpinBox { MinValue = 0, MaxValue = 999, Step = 1, Value = 1 };
        numbering.AddChild(_numberingCheck);
        numbering.AddChild(_startNumber);
        root.AddChild(numbering);

        _renameButton = new Button { Text = "Rename Selected" };
        _renameButton.Pressed += OnRenamePressed;
        root.AddChild(_renameButton);
    }

    private void BuildScriptSection(Control root)
    {
        root.AddChild(new Label { Text = "Script" });

        var row = new HBoxContainer();
        _scriptPathInput = new LineEdit
        {
            PlaceholderText = "res://scripts/Entity.cs",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        _browseButton = new Button { Text = "..." };
        _browseButton.Pressed += OnBrowsePressed;
        row.AddChild(_scriptPathInput);
        row.AddChild(_browseButton);
        root.AddChild(row);

        _attachButton = new Button { Text = "Attach To Selected" };
        _attachButton.Pressed += OnAttachPressed;
        root.AddChild(_attachButton);

        _fileDialog = new EditorFileDialog
        {
            FileMode = EditorFileDialog.FileModeEnum.OpenFile,
            Access = EditorFileDialog.AccessEnum.Resources,
            Title = "Select C# script"
        };
        _fileDialog.AddFilter("*.cs", "C# Scripts");
        _fileDialog.FileSelected += OnScriptFileSelected;
        root.AddChild(_fileDialog);
    }

    private void BuildSelectionSection(Control root)
    {
        root.AddChild(new Label { Text = "Smart Select" });

        var typeRow = new HBoxContainer();
        _typeInput = new LineEdit
        {
            PlaceholderText = "Type (e.g. MeshInstance3D)",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        _selectTypeButton = new Button { Text = "By Type" };
        _selectTypeButton.Pressed += OnSelectTypePressed;
        typeRow.AddChild(_typeInput);
        typeRow.AddChild(_selectTypeButton);
        root.AddChild(typeRow);

        var groupRow = new HBoxContainer();
        _groupInput = new LineEdit
        {
            PlaceholderText = "Group name",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        _selectGroupButton = new Button { Text = "By Group" };
        _selectGroupButton.Pressed += OnSelectGroupPressed;
        groupRow.AddChild(_groupInput);
        groupRow.AddChild(_selectGroupButton);
        root.AddChild(groupRow);

        _selectMissingButton = new Button { Text = "Select Missing Scripts" };
        _selectMissingButton.Pressed += OnSelectMissingPressed;
        root.AddChild(_selectMissingButton);
    }

    private void RegisterCommands()
    {
        LuCommandRegistry.Register(new LuCommand(
            "Create Character Entity",
            "Automation",
            CreateCharacterEntity,
            "scaffold prefab body player 3d setup"));

        LuCommandRegistry.Register(new LuCommand(
            "Batch Rename Selected",
            "Automation",
            BatchRenameSelected,
            "rename prefix suffix number"));

        LuCommandRegistry.Register(new LuCommand(
            "Attach Script To Selected",
            "Automation",
            AttachScriptToSelected,
            "attach script component"));

        LuCommandRegistry.Register(new LuCommand(
            "Select Nodes By Type",
            "Automation",
            SelectNodesByType,
            "select type class"));

        LuCommandRegistry.Register(new LuCommand(
            "Select Nodes By Group",
            "Automation",
            SelectNodesByGroup,
            "select group"));

        LuCommandRegistry.Register(new LuCommand(
            "Select Missing Scripts",
            "Automation",
            SelectMissingScripts,
            "broken missing script select"));
    }

    private void OnCreatePressed() => CreateCharacterEntity();

    private void OnRenamePressed() => BatchRenameSelected();

    private void OnAttachPressed() => AttachScriptToSelected();

    private void OnSelectTypePressed() => SelectNodesByType();

    private void OnSelectGroupPressed() => SelectNodesByGroup();

    private void OnSelectMissingPressed() => SelectMissingScripts();

    private void OnBrowsePressed()
    {
        if (_fileDialog is null || !GodotObject.IsInstanceValid(_fileDialog))
        {
            return;
        }

        _fileDialog.PopupCenteredRatio(0.5f);
    }

    private void OnScriptFileSelected(string path)
    {
        if (_scriptPathInput is not null && GodotObject.IsInstanceValid(_scriptPathInput))
        {
            _scriptPathInput.Text = path;
        }
    }

    private void CreateCharacterEntity()
    {
        if (_plugin is null)
        {
            return;
        }

        Node? sceneRoot = EditorInterface.Singleton.GetEditedSceneRoot();
        if (sceneRoot is null)
        {
            GD.PushWarning("LuToolkit: open a scene before creating an entity");
            return;
        }

        Node parent = ResolveCreateParent(sceneRoot);
        Script? script = LoadScriptFromField();

        var body = new CharacterBody3D { Name = CharacterName };
        var collision = new CollisionShape3D
        {
            Name = CollisionName,
            Shape = new CapsuleShape3D { Radius = CapsuleRadius, Height = CapsuleHeight },
            Position = new Vector3(0.0f, CapsuleHeight * 0.5f, 0.0f)
        };
        var mesh = new MeshInstance3D
        {
            Name = MeshName,
            Mesh = new CapsuleMesh { Radius = CapsuleRadius, Height = CapsuleHeight },
            Position = new Vector3(0.0f, CapsuleHeight * 0.5f, 0.0f)
        };

        if (script is not null)
        {
            body.SetScript(script);
        }

        body.AddChild(collision);
        body.AddChild(mesh);

        EditorUndoRedoManager undoRedo = _plugin.GetUndoRedo();
        undoRedo.CreateAction("LuToolkit: Create Character");
        undoRedo.AddDoMethod(parent, Node.MethodName.AddChild, body);
        undoRedo.AddDoProperty(body, Node.PropertyName.Owner, sceneRoot);
        undoRedo.AddDoProperty(collision, Node.PropertyName.Owner, sceneRoot);
        undoRedo.AddDoProperty(mesh, Node.PropertyName.Owner, sceneRoot);
        undoRedo.AddDoReference(body);
        undoRedo.AddUndoMethod(parent, Node.MethodName.RemoveChild, body);
        undoRedo.AddUndoReference(body);
        undoRedo.CommitAction();

        EditorInterface.Singleton.GetSelection().AddNode(body);
    }

    private static Godot.Collections.Array<Node> GetSelectedNodes()
    {
        EditorSelection selection = EditorInterface.Singleton.GetSelection();
        return selection.GetSelectedNodes();
    }

    private static Node ResolveCreateParent(Node sceneRoot)
    {
        Godot.Collections.Array<Node> selected = GetSelectedNodes();
        if (selected.Count == 1 && selected[0] is Node3D selectedNode && selectedNode != sceneRoot)
        {
            return selectedNode;
        }

        return sceneRoot;
    }

    private void BatchRenameSelected()
    {
        if (_plugin is null)
        {
            return;
        }

        Godot.Collections.Array<Node> selected = GetSelectedNodes();
        if (selected.Count == 0)
        {
            GD.PushWarning("LuToolkit: select nodes before renaming");
            return;
        }

        string prefix = _prefixInput?.Text.Trim() ?? string.Empty;
        string suffix = _suffixInput?.Text.Trim() ?? string.Empty;
        bool numbering = _numberingCheck?.ButtonPressed ?? false;
        int start = (int)(_startNumber?.Value ?? 0.0);

        EditorUndoRedoManager undoRedo = _plugin.GetUndoRedo();
        undoRedo.CreateAction("LuToolkit: Batch Rename");

        for (int index = 0; index < selected.Count; index++)
        {
            Node node = selected[index];
            if (!GodotObject.IsInstanceValid(node))
            {
                continue;
            }

            string newName = prefix + node.Name + suffix;
            if (numbering)
            {
                newName += "_" + (start + index).ToString($"D{NumberPadWidth}");
            }

            if (newName.Length == 0)
            {
                newName = "Node";
            }

            undoRedo.AddDoProperty(node, Node.PropertyName.Name, newName);
            undoRedo.AddUndoProperty(node, Node.PropertyName.Name, node.Name);
        }

        undoRedo.CommitAction();
    }

    private void AttachScriptToSelected()
    {
        if (_plugin is null)
        {
            return;
        }

        Script? script = LoadScriptFromField();
        if (script is null)
        {
            GD.PushWarning("LuToolkit: set a valid script path first");
            return;
        }

        Godot.Collections.Array<Node> selected = GetSelectedNodes();
        if (selected.Count == 0)
        {
            GD.PushWarning("LuToolkit: select nodes before attaching a script");
            return;
        }

        EditorUndoRedoManager undoRedo = _plugin.GetUndoRedo();
        undoRedo.CreateAction("LuToolkit: Attach Script");
        undoRedo.AddDoReference(script);

        foreach (Node node in selected)
        {
            if (!GodotObject.IsInstanceValid(node))
            {
                continue;
            }

            undoRedo.AddDoProperty(node, ScriptProperty, Variant.From(script));
            undoRedo.AddUndoProperty(node, ScriptProperty, node.Get(ScriptProperty));
        }

        undoRedo.CommitAction();
    }

    private void SelectNodesByType()
    {
        string typeName = _typeInput?.Text.Trim() ?? string.Empty;
        if (typeName.Length == 0)
        {
            GD.PushWarning("LuToolkit: type a node type first, for example MeshInstance3D");
            return;
        }

        SelectMatching(node => MatchesType(node, typeName));
    }

    private void SelectNodesByGroup()
    {
        string groupName = _groupInput?.Text.Trim() ?? string.Empty;
        if (groupName.Length == 0)
        {
            GD.PushWarning("LuToolkit: type a group name first");
            return;
        }

        SelectMatching(node => node.IsInGroup(groupName));
    }

    private void SelectMissingScripts() => SelectMatching(HasMissingScript);

    private static void SelectMatching(Func<Node, bool> predicate)
    {
        Node? sceneRoot = EditorInterface.Singleton.GetEditedSceneRoot();
        if (sceneRoot is null)
        {
            GD.PushWarning("LuToolkit: open a scene first");
            return;
        }

        var matches = new List<Node>();
        CollectMatching(sceneRoot, predicate, matches);

        EditorSelection selection = EditorInterface.Singleton.GetSelection();
        selection.Clear();

        foreach (Node node in matches)
        {
            selection.AddNode(node);
        }

        GD.Print($"[LuToolkit] Selected {matches.Count} matching node(s)");
    }

    private static void CollectMatching(Node parent, Func<Node, bool> predicate, List<Node> matches)
    {
        foreach (Node child in parent.GetChildren())
        {
            if (predicate(child))
            {
                matches.Add(child);
            }

            CollectMatching(child, predicate, matches);
        }
    }

    private static bool MatchesType(Node node, string typeName)
    {
        if (node.IsClass(typeName))
        {
            return true;
        }

        Type type = node.GetType();
        return string.Equals(type.Name, typeName, StringComparison.OrdinalIgnoreCase);
    }

    private static bool HasMissingScript(Node node)
    {
        Variant scriptValue = node.Get(ScriptProperty);
        if (scriptValue.VariantType == Variant.Type.Nil)
        {
            return false;
        }

        Script? script = scriptValue.As<Script>();
        if (script is null)
        {
            return false;
        }

        string path = script.ResourcePath;
        return path.Length == 0 || !ResourceLoader.Exists(path);
    }

    private Script? LoadScriptFromField()
    {
        string path = _scriptPathInput?.Text.Trim() ?? string.Empty;
        if (path.Length == 0)
        {
            return null;
        }

        Script? script = ResourceLoader.Load<Script>(path);
        if (script is null)
        {
            GD.PushError($"LuToolkit: cannot load script at {path}");
        }

        return script;
    }
}
#endif
