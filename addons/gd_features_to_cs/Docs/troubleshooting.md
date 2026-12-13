# Troubleshooting

The addon writes to the Godot **Output** panel. Every line starts with `[GdFeaturesToCs]`.

## Find the message

1. Run the scene.
2. Open the **Output** panel at the bottom of the editor.
3. Read the member name and the path in the message. They tell you what to change.

A correct setup prints nothing.

## Message table

| Message part | Cause | Fix |
| --- | --- | --- |
| `found no node at "UI/Title"` | The path is wrong for this node, or the node is not in the scene | Check the path from this node. Use `%Name` for a unique name |
| `"UI/Title" is a Button, but X expects Label` | The node type does not match the member type | Change the member type, or point the path to the right node |
| `is static` | `[OnReady]` or `[Export]` sits on a static member | Remove `static`, or remove the attribute |
| `is read-only` | The member is `readonly` or `const` | Remove `readonly`, or use a property with a setter |
| `has no setter` | The property has no `set` accessor | Add `private set`, or assign the node in `_Ready()` |
| `is init-only` | The property has an `init` accessor, and `[OnReady]` writes it at runtime | Replace `init` with `private set`, or assign the node in `_Ready()` |
| `has no getter` | The property has only a setter | Add a `get` accessor |
| `is a value type (Int32)` | `[OnReady]` sits on an `int`, `float`, or another struct | Use a reference type such as `Node` or `Label` |
| `has an invalid path` | The path is empty, absolute, or contains `..` | Use a relative path below this node |
| `has [ExportRange] but no [Export]` | The range is declared alone | Add `[Export]`, or remove `[ExportRange]` |
| `min greater than max` | `[ExportRange(10, 0)]` | Swap the numbers |
| `is not numeric` | `[ExportRange]` sits on a `string` or another non-number | Put it on `int`, `long`, `float`, or `double` |
| `Clamped X from 120 to 100` | The value was outside the range | Expected. Set the value inside the range, or set `Clamp = false` |
| `cannot store in a Variant` | `[Export]` uses a type that Godot cannot save | Use a primitive, a Godot type, an enum, or an array or list of them |
| `does not derive from GodotObject` | `[Tool]` or `[Signal]` sits in a plain C# class | Derive from `Node` or `Resource` |
| `must end with "EventHandler"` | The signal delegate has a short name | Rename `Damaged` to `DamagedEventHandler` |
| `is not public` | The signal delegate is private | Make the delegate `public` |
| `returns Int32` | The signal delegate returns a value | Change the return type to `void` |
| `has parameter type DateTime` | A signal parameter is not Variant-compatible | Use a primitive, a Godot type, an enum, or an array or list of them |

## The message appears only once

The addon logs each unique message once per session. One bad path on 100 enemies prints one line, not 100.

After you fix the script, restart the editor or call:

```csharp
GdFeatures.ResetDiagnostics();
```

The editor plugin also clears the cache when the editor starts.

## Nothing happens at all

Check these items in order:

1. The script has `using GdFeaturesToCs;`.
2. `_Ready()` calls `this.InitializeGdFeatures();` before it reads the member.
3. The node runs the script. A `[Tool]` script runs in the editor; a normal script runs only in the game.
4. The path is relative to the node, not to the scene root.

## Build errors in my game project

The addon payload is only `addons/gd_features_to_cs/`. The demo and the tests live in `dev/` at the repository root and are never part of it.

If you copy `dev/` into a game project too, exclude it from the game assembly:

```xml
<ItemGroup>
  <Compile Remove="dev/**/*.cs" />
</ItemGroup>
```

## No slider in the inspector

Godot's `ExportAttribute` is sealed. `[ExportRange]` cannot add the hint by itself. Add the hint on the export line and keep the numbers equal:

```csharp
[Export(PropertyHint.Range, "0,100,1"), ExportRange(0, 100)]
public int Volume { get; set; } = 50;
```

## A message repeats after a hot reload

Call `GdFeatures.ResetDiagnostics()` in your own editor tooling. The addon cannot know when your script changed.

## Related

- [Attributes](attributes.md)
- [Getting started](getting-started.md)
