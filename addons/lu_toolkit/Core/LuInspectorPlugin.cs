#if TOOLS
#nullable enable
using Godot;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace LuToolkit.Core;

public sealed partial class LuInspectorPlugin : EditorInspectorPlugin
{
    private const string ResetActionName = "LuToolkit: Reset Transform";
    private const string SnapActionName = "LuToolkit: Snap Position";
    private const float DefaultSnapStep = 1.0f;
    private const float DefaultSnapStep2D = 8.0f;
    private const int MaxLabelLength = 24;

    private readonly Dictionary<Type, LuButtonBinding[]> _bindingsByType = new();

    public override bool _CanHandle(GodotObject @object)
    {
        if (@object is Node3D or Node2D)
        {
            return true;
        }

        return @object is Node && GetBindings(@object).Length > 0;
    }

    public override void _ParseBegin(GodotObject @object)
    {
        switch (@object)
        {
            case Node3D node3D:
                AddCustomControl(CreateTransformRow(node3D, true));
                break;
            case Node2D node2D:
                AddCustomControl(CreateTransformRow(node2D, false));
                break;
        }
    }

    public override void _ParseEnd(GodotObject @object)
    {
        LuButtonBinding[] bindings = GetBindings(@object);
        if (bindings.Length == 0)
        {
            return;
        }

        var box = new VBoxContainer();
        box.AddChild(new Label { Text = "LuToolkit" });

        foreach (LuButtonBinding binding in bindings)
        {
            var button = new Button
            {
                Text = binding.Label,
                TooltipText = $"Call {binding.Method.DeclaringType?.Name}.{binding.Method.Name}()"
            };
            button.Pressed += () => InvokeButton(@object, binding);
            box.AddChild(button);
        }

        AddCustomControl(box);
    }

    private static Control CreateTransformRow(GodotObject target, bool isNode3D)
    {
        var row = new HBoxContainer();

        var resetButton = new Button
        {
            Text = "Reset Transform",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        resetButton.Pressed += () => ResetTransform(target, isNode3D);

        var snapButton = new Button
        {
            Text = "Snap Position",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill
        };
        snapButton.Pressed += () => SnapPosition(target, isNode3D);

        row.AddChild(resetButton);
        row.AddChild(snapButton);
        return row;
    }

    private LuButtonBinding[] GetBindings(GodotObject @object)
    {
        Type type = @object.GetType();
        if (_bindingsByType.TryGetValue(type, out LuButtonBinding[]? cached))
        {
            return cached;
        }

        LuButtonBinding[] bindings = DiscoverBindings(type);
        _bindingsByType[type] = bindings;
        return bindings;
    }

    private static LuButtonBinding[] DiscoverBindings(Type type)
    {
        MethodInfo[] methods = type.GetMethods(
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        List<LuButtonBinding>? bindings = null;

        foreach (MethodInfo method in methods)
        {
            LuButtonAttribute? attribute = method.GetCustomAttribute<LuButtonAttribute>();
            if (attribute is null)
            {
                continue;
            }

            if (method.GetParameters().Length != 0)
            {
                GD.PushWarning(
                    $"LuToolkit: {method.Name} has [LuButton] but needs no parameters");
                continue;
            }

            string label = attribute.Label.Length > 0 ? attribute.Label : method.Name;
            if (label.Length > MaxLabelLength)
            {
                label = label[..MaxLabelLength];
            }

            bindings ??= new List<LuButtonBinding>();
            bindings.Add(new LuButtonBinding(label, method));
        }

        return bindings is null ? Array.Empty<LuButtonBinding>() : bindings.ToArray();
    }

    private static void InvokeButton(GodotObject @object, LuButtonBinding binding)
    {
        if (!GodotObject.IsInstanceValid(@object))
        {
            GD.PushWarning(
                $"LuToolkit: target for {binding.Method.Name} is no longer valid");
            return;
        }

        try
        {
            binding.Method.Invoke(@object, null);
        }
        catch (TargetInvocationException exception)
        {
            GD.PushError(
                $"LuToolkit: {binding.Method.DeclaringType?.Name}.{binding.Method.Name} failed: " +
                $"{exception.InnerException?.Message}");
            return;
        }

        EditorInterface.Singleton.MarkSceneAsUnsaved();
    }

    private static void ResetTransform(GodotObject target, bool isNode3D)
    {
        if (isNode3D && target is Node3D node3D)
        {
            var properties = new[]
            {
                Node3D.PropertyName.Position,
                Node3D.PropertyName.Rotation,
                Node3D.PropertyName.Scale
            };
            var values = new[]
            {
                Variant.From(Vector3.Zero),
                Variant.From(Vector3.Zero),
                Variant.From(Vector3.One)
            };

            ApplyPropertyChanges(target, ResetActionName, properties, values);
            return;
        }

        if (target is Node2D node2D)
        {
            var properties = new[]
            {
                Node2D.PropertyName.Position,
                Node2D.PropertyName.Rotation,
                Node2D.PropertyName.Scale
            };
            var values = new[]
            {
                Variant.From(Vector2.Zero),
                Variant.From(0.0f),
                Variant.From(Vector2.One)
            };

            ApplyPropertyChanges(target, ResetActionName, properties, values);
        }
    }

    private static void SnapPosition(GodotObject target, bool isNode3D)
    {
        if (isNode3D && target is Node3D node3D)
        {
            float step = EditorInterface.Singleton.GetNode3DTranslateSnap();
            if (step <= 0.0f)
            {
                step = DefaultSnapStep;
            }

            Vector3 position = node3D.Position;
            var snapped = new Vector3(
                Mathf.Snapped(position.X, step),
                Mathf.Snapped(position.Y, step),
                Mathf.Snapped(position.Z, step));

            ApplyPropertyChanges(
                target,
                SnapActionName,
                new[] { Node3D.PropertyName.Position },
                new[] { Variant.From(snapped) });
            return;
        }

        if (target is Node2D node2D)
        {
            Vector2 position = node2D.Position;
            var snapped = new Vector2(
                Mathf.Snapped(position.X, DefaultSnapStep2D),
                Mathf.Snapped(position.Y, DefaultSnapStep2D));

            ApplyPropertyChanges(
                target,
                SnapActionName,
                new[] { Node2D.PropertyName.Position },
                new[] { Variant.From(snapped) });
        }
    }

    private static void ApplyPropertyChanges(
        GodotObject target,
        string actionName,
        StringName[] properties,
        Variant[] newValues)
    {
        EditorUndoRedoManager undoRedo = EditorInterface.Singleton.GetEditorUndoRedo();
        undoRedo.CreateAction(actionName);

        for (int index = 0; index < properties.Length; index++)
        {
            StringName property = properties[index];
            undoRedo.AddDoProperty(target, property, newValues[index]);
            undoRedo.AddUndoProperty(target, property, target.Get(property));
        }

        undoRedo.CommitAction();
    }

    private readonly struct LuButtonBinding
    {
        public string Label { get; }

        public MethodInfo Method { get; }

        public LuButtonBinding(string label, MethodInfo method)
        {
            Label = label;
            Method = method;
        }
    }
}
#endif
