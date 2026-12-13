#if TOOLS
#nullable enable
using Godot;
using LuToolkit.Core;
using System.Collections.Generic;
using System.Linq;

namespace LuToolkit.Modules;

public sealed partial class HierarchyBatchModule : GodotObject, ILuModule
{
	public string ModuleName => "Batch Tools";

	private EditorPlugin? _plugin;
	private LineEdit? _prefixInput;
	private Button? _renameBtn;
	private Button? _groupBtn;

	private Node? _pendingParent;
	private Node? _pendingGroupNode;
	private Node? _pendingSceneRoot;
	private Node[] _pendingNodes = System.Array.Empty<Node>();

	public void Initialize(EditorPlugin plugin, Control dockContainer)
	{
		_plugin = plugin;

		var root = new VBoxContainer { Name = ModuleName };
		var row = new HBoxContainer();

		_prefixInput = new LineEdit
		{
			PlaceholderText = "Prefix (e.g. Prop_)",
			SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
		};
		_renameBtn = new Button { Text = "Batch Rename" };
		_groupBtn = new Button { Text = "Group Selected" };

		_renameBtn.Pressed += OnBatchRenamePressed;
		_groupBtn.Pressed += OnGroupSelectedPressed;

		row.AddChild(_prefixInput);
		row.AddChild(_renameBtn);
		root.AddChild(row);
		root.AddChild(_groupBtn);
		dockContainer.AddChild(root);
	}

	private void OnBatchRenamePressed()
	{
		if (_plugin is null || _prefixInput is null) return;
		string prefix = string.IsNullOrWhiteSpace(_prefixInput.Text) ? "Node_" : _prefixInput.Text.Trim();

		var selected = EditorInterface.Singleton.GetSelection().GetSelectedNodes();
		if (selected.Count == 0) return;

		EditorUndoRedoManager undoRedo = _plugin.GetUndoRedo();
		undoRedo.CreateAction("LuToolkit: Batch Rename");

		for (int i = 0; i < selected.Count; i++)
		{
			Node node = selected[i];
			StringName oldName = node.Name;
			StringName newName = $"{prefix}{i + 1:D2}";

			undoRedo.AddDoProperty(node, Node.PropertyName.Name, newName);
			undoRedo.AddUndoProperty(node, Node.PropertyName.Name, oldName);
		}

		undoRedo.CommitAction();
	}

	private void OnGroupSelectedPressed()
	{
		if (_plugin is null) return;

		Node[] selected = EditorInterface.Singleton.GetSelection().GetSelectedNodes()
			.Where(GodotObject.IsInstanceValid)
			.ToArray();
		if (selected.Length == 0) return;

		Node? firstParent = selected[0].GetParent();
		Node? sceneRoot = EditorInterface.Singleton.GetEditedSceneRoot();
		if (firstParent is null || sceneRoot is null) return;

		_pendingParent = firstParent;
		_pendingSceneRoot = sceneRoot;
		_pendingNodes = selected;
		_pendingGroupNode = CreateGroupNode(selected[0]);

		EditorUndoRedoManager undoRedo = _plugin.GetUndoRedo();
		undoRedo.CreateAction("LuToolkit: Group Nodes");
		undoRedo.AddDoMethod(this, MethodName.ApplyPendingGroup);
		undoRedo.AddUndoMethod(this, MethodName.RevertPendingGroup);
		undoRedo.AddDoReference(_pendingGroupNode);
		undoRedo.CommitAction();
	}

	private static Node CreateGroupNode(Node sampleNode) => sampleNode switch
	{
		Node3D => new Node3D { Name = "Group3D" },
		Node2D => new Node2D { Name = "Group2D" },
		_ => new Node { Name = "Group" }
	};

	private void ApplyPendingGroup()
	{
		if (_pendingParent is null || _pendingGroupNode is null || _pendingSceneRoot is null) return;
		if (!IsInstanceValid(_pendingParent) || !IsInstanceValid(_pendingSceneRoot)) return;

		if (_pendingGroupNode.GetParent() is null)
		{
			_pendingParent.AddChild(_pendingGroupNode);
		}
		_pendingGroupNode.Owner = _pendingSceneRoot;

		foreach (Node n in _pendingNodes)
		{
			if (!IsInstanceValid(n) || n == _pendingGroupNode || n.GetParent() != _pendingParent) continue;
			n.Reparent(_pendingGroupNode);
			n.Owner = _pendingSceneRoot;
		}
	}

	private void RevertPendingGroup()
	{
		if (_pendingParent is null || _pendingGroupNode is null || _pendingSceneRoot is null) return;
		if (!IsInstanceValid(_pendingParent) || !IsInstanceValid(_pendingSceneRoot)) return;

		if (IsInstanceValid(_pendingGroupNode))
		{
			foreach (Node n in _pendingNodes)
			{
				if (!IsInstanceValid(n) || n.GetParent() != _pendingGroupNode) continue;
				n.Reparent(_pendingParent);
				n.Owner = _pendingSceneRoot;
			}

			Node? groupParent = _pendingGroupNode.GetParent();
			if (groupParent is not null)
			{
				groupParent.RemoveChild(_pendingGroupNode);
			}
			_pendingGroupNode.QueueFree();
		}
	}

	public new void Dispose()
	{
		if (_renameBtn is not null) _renameBtn.Pressed -= OnBatchRenamePressed;
		if (_groupBtn is not null) _groupBtn.Pressed -= OnGroupSelectedPressed;
		base.Dispose();
	}
}
#endif
