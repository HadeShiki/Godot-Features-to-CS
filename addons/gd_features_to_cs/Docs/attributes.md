# Attributes

This page describes every attribute that the addon provides or checks.

| Attribute | Owner | Purpose |
| --- | --- | --- |
| `[OnReady("Path")]` | This addon | Inject a node into a member |
| `[Export]` | Godot | Show a member in the inspector |
| `[ExportRange(min, max)]` | This addon | Limit an exported number |
| `[Tool]` | Godot | Run a script in the editor |
| `[Signal]` | Godot | Declare a signal |

All attributes need one call in `_Ready()`:

```csharp
public override void _Ready()
{
    this.InitializeGdFeatures();
}
```

`InitializeGdFeatures()` is an extension method on `Node`. It reads the type once, caches the work, and runs the features that the type uses.

## OnReady

`[OnReady("Path")]` is the C# equivalent of `@onready var label = $Path`.

```csharp
[OnReady("UI/Title")] private Label _title = null!;
[OnReady("UI/Body")] protected Label Body = null!;
[OnReady("%HealthBar")] public ProgressBar Health { get; private set; } = null!;
```

### Rules

| Rule | Result when broken |
| --- | --- |
| The member is an instance member | Error: `is static` |
| The member can be written | Error: `is read-only` or `has no setter` |
| The member is not an `init`-only property | Error: `is init-only` |
| The member type is a reference type | Error: `is a value type` |
| The path is relative and has no `..` | Error: `has an invalid path` |
| A node exists at the path | Error: `found no node at` |
| The node matches the member type | Error: `is a Button, but ... expects Label` |

`init` is a construction-time setter. The addon writes nodes at runtime, so it rejects `init`-only properties. Use `private set` instead.

When a check fails, the member keeps its current value. The scene keeps running.

### Path forms

| Path | Meaning |
| --- | --- |
| `UI/Title` | Child `UI`, then its child `Title` |
| `Title` | Direct child |
| `%HealthBar` | Node with the unique name `HealthBar` |

Absolute paths (`/root/...`, `res://...`) and `..` segments are rejected. They make the script depend on where the node sits in the scene tree.

### Inheritance

The addon reads inherited members. A private `[OnReady]` field in a base class is filled for a derived type too.

## Export

`[Export]` is Godot's attribute. The addon does not copy it; it checks it.

```csharp
[Export] public int Damage { get; set; } = 10;
[Export] public string PlayerName { get; set; } = "Hero";
[Export] public Godot.Collections.Array<string> Tags { get; set; } = new();
```

### Rules

| Rule | Result when broken |
| --- | --- |
| The member is not static | Error: `is static` |
| The member is not a readonly field | Error: `is read-only` |
| A property has a getter | Error: `has no getter` |
| The type can travel in a Variant | Error: `cannot store in a Variant` |

Supported types are the C# primitives, `string`, `StringName`, `NodePath`, the Godot math types, `Callable`, `Signal`, `Rid`, `Variant`, any `GodotObject` (nodes and resources), enums, and arrays, lists, and dictionaries of these.

## ExportRange

Godot C# has no range attribute. This addon adds `[ExportRange(min, max)]`.

```csharp
[Export, ExportRange(0, 100)]
public int Volume { get; set; } = 50;

[Export(PropertyHint.Range, "0,1,0.01")]
[ExportRange(0, 1, 0.01)]
public float Speed { get; set; } = 1f;

[Export, ExportRange(0, 100, OrGreater = true)]
public int Score { get; set; } = 0;
```

### Rules

| Rule | Result when broken |
| --- | --- |
| The member also has `[Export]` | Error: `has [ExportRange] but no [Export]` |
| `min` is not greater than `max` | Error: `min greater than max` |
| The member type is numeric | Error: `is not numeric` |
| The current value is inside the range | Warning: `Clamped ...` |

### The inspector slider

Godot's `ExportAttribute` is sealed, so `[ExportRange]` cannot change the inspector hint. Add the hint on the export line when you need a slider. Keep the numbers equal:

```csharp
[Export(PropertyHint.Range, "0,100,1"), ExportRange(0, 100)]
public int Volume { get; set; } = 50;
```

Build the hint text from the attribute when you need it in code:

```csharp
ExportRangeAttribute range = new ExportRangeAttribute(0, 1, 0.01);
GD.Print(range.GetRangeHint()); // 0,1,0.01
```

| Property | Default | Meaning |
| --- | --- | --- |
| `Min` | — | Smallest allowed value |
| `Max` | — | Largest allowed value |
| `Step` | `1` | Slider step, from the third constructor argument |
| `OrGreater` | `false` | Allow values above `Max` |
| `OrLess` | `false` | Allow values below `Min` |
| `Clamp` | `true` | Write the clamped value at ready time |

With `Clamp = false` the addon only reports the value. It does not write it.

## Tool

`[Tool]` is Godot's attribute. Put it on a `partial` class that derives from `Node` or `Resource`.

```csharp
[Tool]
public partial class LevelMarker : Node2D
{
    [Export] public float Radius { get; set; } = 64f;

    public override void _Ready()
    {
        this.InitializeGdFeatures();
    }
}
```

### Rules

| Rule | Result when broken |
| --- | --- |
| The class derives from `GodotObject` | Error: `does not derive from GodotObject` |
| The class is not abstract | Warning: `is abstract, so Godot never creates it` |
| The class is a `Node` or a `Resource` | Warning: `is not a Node or a Resource` |

## Signal

`[Signal]` is Godot's attribute. A signal is a nested delegate.

```csharp
public partial class Health : Node
{
    [Signal]
    public delegate void DamagedEventHandler(int amount);

    private void Hit(int amount)
    {
        EmitSignal(SignalName.Damaged, amount);
    }
}
```

### Rules

| Rule | Result when broken |
| --- | --- |
| The delegate is public | Error: `is not public` |
| The name ends with `EventHandler` | Error: `must end with "EventHandler"` |
| The return type is `void` | Error: `returns Int32` |
| Every parameter is Variant-compatible | Error: `has parameter type DateTime` |
| The declaring class derives from `GodotObject` | Error: `does not derive from GodotObject` |

## Member order

Handlers run in registration order: OnReady, Export, ExportRange, Tool, Signal. A member can carry more than one attribute; each handler reads its own attribute.

## Related

- [Cheatsheet](cheatsheet.md)
- [Troubleshooting](troubleshooting.md)
- [Architecture](architecture.md)
