#if TOOLS
#nullable enable
using Godot;
using LuToolkit.Core;
using System.Collections.Generic;

namespace LuToolkit.Modules;

public sealed class SelectionCommandsModule : ILuModule
{
    private const string Group3DName = "Group3D";
    private const string Group2DName = "Group2D";
    private const string GroupName = "Group";
    private const string RenameActionName = "LuToolkit: Rename Nodes";
    private const string DuplicateActionName = "LuToolkit: Duplicate Nodes";
    private const string GroupActionName = "LuToolkit: Group Nodes";
    private const string DeleteActionName = "LuToolkit: Delete Nodes";
    private const int NamePadWidth = 2;
    private const int DialogWidth = 320;

    private EditorPlugin? _plugin;
    private Button? _renameButton;
    private Button? _duplicateButton;
    private Button? _groupButton;
    private Button? _deleteButton;
    private ConfirmationDialog? _renameDialog;
    private LineEdit? _renameInput;

    public string ModuleName => "Selection";

    public void Initialize(EditorPlugin plugin, Control dockContainer)
    {
        _plugin = plugin;

        var root = new VBoxContainer { Name = ModuleName };
        root.AddChild(new Label
        {
            Text = "Commands run on the current selection.",
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        });

        _renameButton = new Button { Text = "Rename Selected..." };
        _renameButton.Pressed += PromptRename;
        root.AddChild(_renameButton);

        _duplicateButton = new Button { Text = "Duplicate Selected" };
        _duplicateButton.Pressed += DuplicateSelected;
        root.AddChild(_duplicateButton);

        _groupButton = new Button { Text = "Group Selected" };
        _groupButton.Pressed += GroupSelected;
        root.AddChild(_groupButton);

        _deleteButton = new Button { Text = "Delete Selected" };
        _deleteButton.Pressed += DeleteSelected;
        root.AddChild(_deleteButton);

        BuildRenameDialog(root);
        dockContainer.AddChild(root);

        RegisterCommands();
    }

    public void Dispose()
    {
        if (_renameButton is not null) _renameButton.Pressed -= PromptRename;
        if (_duplicateButton is not null) _duplicateButton.Pressed -= DuplicateSelected;
        if (_groupButton is not null) _groupButton.Pressed -= GroupSelected;
        if (_deleteButton is not null) _deleteButton.Pressed -= DeleteSelected;

        if (_renameDialog is not null && GodotObject.IsInstanceValid(_renameDialog))
        {
            _renameDialog.Confirmed -= OnRenameConfirmed;
        }

        _plugin = null;
        _renameButton = null;
        _duplicateButton = null;
        _groupButton = null;
        _deleteButton = null;
        _renameDialog = null;
        _renameInput = null;
    }

    private void BuildRenameDialog(Control root)
    {
        _renameDialog = new ConfirmationDialog
        {
            Title = "Rename Selected Nodes",
            OkButtonText = "Rename"
        };

        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 8);
        margin.AddThemeConstantOverride("margin_right", 8);
        margin.AddThemeConstantOverride("margin_top", 8);
        margin.AddThemeConstantOverride("margin_bottom", 8);

        _renameInput = new LineEdit { CustomMinimumSize = new Vector2(DialogWidth, 0) };
        margin.AddChild(_renameInput);
        _renameDialog.AddChild(margin);
        _renameDialog.Confirmed += OnRenameConfirmed;
        root.AddChild(_renameDialog);
    }

    private void RegisterCommands()
    {
        LuCommandRegistry.Register(new LuCommand(
            "Rename Selected Nodes...",
            "Selection",
            PromptRename,
            "rename node name"));

        LuCommandRegistry.Register(new LuCommand(
            "Duplicate Selected Nodes",
            "Selection",
            DuplicateSelected,
            "duplicate copy clone"));

        LuCommandRegistry.Register(new LuCommand(
            "Group Selected Nodes",
            "Selection",
            GroupSelected,
            "group parent organise organize"));

        LuCommandRegistry.Register(new LuCommand(
            "Delete Selected Nodes",
            "Selection",
            DeleteSelected,
            "delete remove"));
    }

    private void PromptRename()
    {
        if (_renameDialog is null || _renameInput is null ||
            !GodotObject.IsInstanceValid(_renameDialog))
        {
            return;
        }

        Godot.Collections.Array<Node> selected = GetSelectedNodes();
        if (selected.Count == 0)
        {
            GD.PushWarning("LuToolkit: select a node before renaming");
            return;
        }

        _renameInput.Text = selected[0].Name.ToString();
        _renameDialog.PopupCentered(new Vector2I(DialogWidth, 0));
        _renameInput.GrabFocus();
        _renameInput.SelectAll();
    }

    private void OnRenameConfirmed()
    {
        if (_plugin is null || _renameInput is null)
        {
            return;
        }

        string baseName = _renameInput.Text.Trim();
        if (baseName.Length == 0)
        {
            GD.PushWarning("LuToolkit: the new name is empty");
            return;
        }

        Godot.Collections.Array<Node> selected = GetSelectedNodes();
        if (selected.Count == 0)
        {
            return;
        }

        EditorUndoRedoManager undoRedo = _plugin.GetUndoRedo();
        undoRedo.CreateAction(RenameActionName);

        for (int index = 0; index < selected.Count; index++)
        {
            Node node = selected[index];
            if (!GodotObject.IsInstanceValid(node))
            {
                continue;
            }

            string newName = selected.Count == 1
                ? baseName
                : baseName + "_" + (index + 1).ToString($"D{NamePadWidth}");

            undoRedo.AddDoProperty(node, Node.PropertyName.Name, newName);
            undoRedo.AddUndoProperty(node, Node.PropertyName.Name, node.Name);
        }

        undoRedo.CommitAction();
    }

    private void DuplicateSelected()
    {
        if (_plugin is null)
        {
            return;
        }

        Node? sceneRoot = EditorInterface.Singleton.GetEditedSceneRoot();
        if (sceneRoot is null)
        {
            GD.PushWarning("LuToolkit: open a scene first");
            return;
        }

        Godot.Collections.Array<Node> selected = GetSelectedNodes();
        var nodes = GetTopLevelNodes(selected, sceneRoot);
        if (nodes.Count == 0)
        {
            GD.PushWarning("LuToolkit: select nodes before duplicating");
            return;
        }

        var copies = new List<Node>();
        EditorUndoRedoManager undoRedo = _plugin.GetUndoRedo();
        undoRedo.CreateAction(DuplicateActionName);

        foreach (Node node in nodes)
        {
            Node? parent = node.GetParent();
            if (parent is null)
            {
                continue;
            }

            Node copy = node.Duplicate();
            copy.Name = node.Name + " copy";

            undoRedo.AddDoMethod(parent, Node.MethodName.AddChild, copy);
            undoRedo.AddDoProperty(copy, Node.PropertyName.Owner, sceneRoot);
            undoRedo.AddDoReference(copy);
            undoRedo.AddUndoMethod(parent, Node.MethodName.RemoveChild, copy);
            undoRedo.AddUndoReference(copy);
            copies.Add(copy);
        }

        undoRedo.CommitAction();

        EditorSelection selection = EditorInterface.Singleton.GetSelection();
        selection.Clear();

        foreach (Node copy in copies)
        {
            if (GodotObject.IsInstanceValid(copy))
            {
                selection.AddNode(copy);
            }
        }
    }

    private void GroupSelected()
    {
        if (_plugin is null)
        {
            return;
        }

        Node? sceneRoot = EditorInterface.Singleton.GetEditedSceneRoot();
        if (sceneRoot is null)
        {
            GD.PushWarning("LuToolkit: open a scene first");
            return;
        }

        Godot.Collections.Array<Node> selected = GetSelectedNodes();
        var nodes = GetTopLevelNodes(selected, sceneRoot);
        if (nodes.Count == 0)
        {
            GD.PushWarning("LuToolkit: select nodes before grouping");
            return;
        }

        Node parent = FindCommonParent(nodes, sceneRoot);
        Node group = CreateGroupNode(nodes);

        EditorUndoRedoManager undoRedo = _plugin.GetUndoRedo();
        undoRedo.CreateAction(GroupActionName);
        undoRedo.AddDoMethod(parent, Node.MethodName.AddChild, group);
        undoRedo.AddDoProperty(group, Node.PropertyName.Owner, sceneRoot);
        undoRedo.AddDoReference(group);
        undoRedo.AddUndoMethod(parent, Node.MethodName.RemoveChild, group);
        undoRedo.AddUndoReference(group);

        foreach (Node node in nodes)
        {
            Node? originalParent = node.GetParent();
            if (originalParent is null || node == group || node.IsAncestorOf(group))
            {
                continue;
            }

            undoRedo.AddDoMethod(node, Node.MethodName.Reparent, group, Variant.From(false));
            undoRedo.AddUndoMethod(
                node, Node.MethodName.Reparent, originalParent, Variant.From(false));
        }

        undoRedo.CommitAction();
    }

    private void DeleteSelected()
    {
        if (_plugin is null)
        {
            return;
        }

        Node? sceneRoot = EditorInterface.Singleton.GetEditedSceneRoot();
        if (sceneRoot is null)
        {
            GD.PushWarning("LuToolkit: open a scene first");
            return;
        }

        Godot.Collections.Array<Node> selected = GetSelectedNodes();
        var nodes = GetTopLevelNodes(selected, sceneRoot);
        if (nodes.Count == 0)
        {
            GD.PushWarning("LuToolkit: select nodes before deleting");
            return;
        }

        EditorUndoRedoManager undoRedo = _plugin.GetUndoRedo();
        undoRedo.CreateAction(DeleteActionName);

        foreach (Node node in nodes)
        {
            Node? parent = node.GetParent();
            if (parent is null)
            {
                continue;
            }

            undoRedo.AddDoMethod(parent, Node.MethodName.RemoveChild, node);
            undoRedo.AddDoReference(node);
            undoRedo.AddUndoMethod(parent, Node.MethodName.AddChild, node);
            undoRedo.AddUndoReference(node);
        }

        undoRedo.CommitAction();
        EditorInterface.Singleton.GetSelection().Clear();
    }

    private static Godot.Collections.Array<Node> GetSelectedNodes()
    {
        EditorSelection selection = EditorInterface.Singleton.GetSelection();
        return selection.GetSelectedNodes();
    }

    private static List<Node> GetTopLevelNodes(
        Godot.Collections.Array<Node> selected,
        Node sceneRoot)
    {
        var selectedIds = new HashSet<ulong>();

        foreach (Node node in selected)
        {
            if (GodotObject.IsInstanceValid(node))
            {
                selectedIds.Add(node.GetInstanceId());
            }
        }

        var result = new List<Node>();

        foreach (Node node in selected)
        {
            if (!GodotObject.IsInstanceValid(node) || node == sceneRoot)
            {
                continue;
            }

            bool ancestorSelected = false;
            Node? parent = node.GetParent();

            while (parent is not null && parent != sceneRoot)
            {
                if (selectedIds.Contains(parent.GetInstanceId()))
                {
                    ancestorSelected = true;
                    break;
                }

                parent = parent.GetParent();
            }

            if (!ancestorSelected)
            {
                result.Add(node);
            }
        }

        return result;
    }

    private static Node FindCommonParent(List<Node> nodes, Node sceneRoot)
    {
        Node? candidate = nodes[0].GetParent();

        while (candidate is not null && candidate != sceneRoot)
        {
            bool containsAll = true;

            foreach (Node node in nodes)
            {
                if (node != candidate && !candidate.IsAncestorOf(node))
                {
                    containsAll = false;
                    break;
                }
            }

            if (containsAll)
            {
                return candidate;
            }

            candidate = candidate.GetParent();
        }

        return sceneRoot;
    }

    private static Node CreateGroupNode(List<Node> nodes)
    {
        bool all3D = true;
        bool all2D = true;

        foreach (Node node in nodes)
        {
            all3D &= node is Node3D;
            all2D &= node is Node2D;
        }

        if (all3D)
        {
            return new Node3D { Name = Group3DName };
        }

        if (all2D)
        {
            return new Node2D { Name = Group2DName };
        }

        return new Node { Name = GroupName };
    }
}
#endif
