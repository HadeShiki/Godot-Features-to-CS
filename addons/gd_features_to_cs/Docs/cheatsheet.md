# Cheatsheet

A short translation table and four ready-to-copy scripts.

## GDScript to C#

| GDScript | C# with this addon |
| --- | --- |
| `@onready var title = $UI/Title` | `[OnReady("UI/Title")] private Label _title = null!;` |
| `@onready var bar = %HealthBar` | `[OnReady("%HealthBar")] private ProgressBar _bar = null!;` |
| `@export var speed = 5` | `[Export] public int Speed { get; set; } = 5;` |
| `@export_range(0, 100) var volume = 50` | `[Export(PropertyHint.Range, "0,100,1"), ExportRange(0, 100)] public int Volume { get; set; } = 50;` |
| `@export_range(0, 1, 0.01) var zoom = 1.0` | `[Export(PropertyHint.Range, "0,1,0.01")] [ExportRange(0, 1, 0.01)] public float Zoom { get; set; } = 1f;` |
| `@export var target: Node2D` | `[Export] public Node2D Target { get; set; } = null!;` |
| `@tool` | `[Tool]` on the class, class must be `partial` |
| `signal counted(value)` | `[Signal] public delegate void CountedEventHandler(int value);` |
| `counted.emit(3)` | `EmitSignal(SignalName.Counted, 3);` |
| `counted.connect(_on_counted)` | `Counted += OnCounted;` |
| `func _ready():` | `public override void _Ready()` |
| `is_instance_valid(x)` | `GodotObject.IsInstanceValid(x)` |

## Recipe: HUD with injected nodes

```csharp
using GdFeaturesToCs;
using Godot;

public partial class Hud : CanvasLayer
{
    [OnReady("Root/Title")] private Label _title = null!;
    [OnReady("%HealthBar")] private ProgressBar _bar = null!;

    public override void _Ready()
    {
        this.InitializeGdFeatures();
        _title.Text = "Level 1";
        _bar.Value = 100;
    }
}
```

## Recipe: settings with a slider

```csharp
using GdFeaturesToCs;
using Godot;

public partial class Settings : Node
{
    [Export(PropertyHint.Range, "0,100,1"), ExportRange(0, 100)]
    public int Volume { get; set; } = 50;

    [Export(PropertyHint.Range, "0,2,0.05"), ExportRange(0, 2, 0.05)]
    public float MouseSensitivity { get; set; } = 1f;

    public override void _Ready()
    {
        this.InitializeGdFeatures();
    }
}
```

## Recipe: editor marker

```csharp
using Godot;

[Tool]
public partial class SpawnMarker : Node2D
{
    [Export] public float Radius { get; set; } = 32f;
    [Export] public Color Tint { get; set; } = Colors.Orange;

    public override void _Ready()
    {
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, Radius, Tint);
    }
}
```

## Recipe: typed signal

```csharp
using GdFeaturesToCs;
using Godot;

public partial class Coins : Node
{
    [Signal]
    public delegate void CollectedEventHandler(int total);

    private int _total;

    public override void _Ready()
    {
        this.InitializeGdFeatures();
        Collected += OnCollected;
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_accept"))
        {
            _total += 1;
            EmitSignal(SignalName.Collected, _total);
        }
    }

    private void OnCollected(int total)
    {
        GD.Print($"Coins: {total}");
    }
}
```

## Where things live

| Need | Namespace or path |
| --- | --- |
| Attributes and the entry point | `GdFeaturesToCs` |
| Feature handlers | `GdFeaturesToCs.Features.*` (you do not import them) |
| Built-in registry | `FeatureRegistry.Default` |
| Reflection plan | `ReflectionCache.GetPlan(type)` |
