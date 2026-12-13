# GdFeaturesToCs

GDScript attributes for Godot C#. One call in `_Ready()`, cached reflection, and clear errors.

- Godot 4.2+ / .NET 6+
- No NuGet dependencies
- Works in the editor (`[Tool]`) and at runtime
- Zero work per node when no attribute is used

## Start in 5 minutes

1. Copy `addons/gd_features_to_cs/` into your project.
2. Enable the plugin in **Project > Project Settings > Plugins**.
3. Add `using GdFeaturesToCs;` to one script.
4. Add `[OnReady]`, `[ExportRange]`, or the Godot attributes.
5. Call `this.InitializeGdFeatures();` at the start of `_Ready()`.
6. Build and run.

```csharp
using GdFeaturesToCs;
using Godot;

public partial class Hud : Node
{
    [OnReady("UI/Title")] private Label _title = null!;
    [Export, ExportRange(0, 100)] public int Volume { get; set; } = 50;

    public override void _Ready()
    {
        this.InitializeGdFeatures();
        _title.Text = $"Volume {Volume}";
    }
}
```

## Documentation

Full guides and examples live in [Docs/](Docs/README.md):

- [Getting started](Docs/getting-started.md)
- [Attributes](Docs/attributes.md)
- [Cheatsheet](Docs/cheatsheet.md)
- [Build-time checks](Docs/analyzers.md)
- [Architecture](Docs/architecture.md)
- [Extending](Docs/extending.md)
- [Troubleshooting](Docs/troubleshooting.md)

## GDScript and C# side by side

| GDScript | C# with this addon | Status |
| --- | --- | --- |
| `@onready var title = $UI/Title` | `[OnReady("UI/Title")] private Label _title = null!;` | Provided by this addon |
| `@export var speed = 5` | `[Export] public int Speed { get; set; } = 5;` | Godot C# attribute, validated by this addon |
| `@export_range(0, 100) var volume = 50` | `[Export, ExportRange(0, 100)] public int Volume { get; set; } = 50;` | Provided by this addon |
| `@tool` | `[Tool]` on the class | Godot C# attribute, validated by this addon |
| `signal counted(value)` | `[Signal] public delegate void CountedEventHandler(int value);` | Godot C# attribute, validated by this addon |
| `func _ready():` | `public override void _Ready()` | Same |
| — | `this.InitializeGdFeatures();` at the start of `_Ready()` | Starts all handlers |

Godot C# already ships `[Export]`, `[Tool]`, and `[Signal]`. This addon does not copy them. It adds the missing `[OnReady]` and `[ExportRange]`, and it checks the built-in attributes so mistakes show a clear error instead of a vague inspector problem.

## Install

1. Copy the folder `addons/gd_features_to_cs/` into your Godot project.
2. Enable the plugin in **Project > Project Settings > Plugins**, or add it to `project.godot`:

   ```ini
   [editor_plugins]

   enabled=PackedStringArray("res://addons/gd_features_to_cs/plugin.cfg")
   ```

3. Add one using to the script that declares attributes:

   ```csharp
   using GdFeaturesToCs;
   ```

   That is the only using you need. Handlers live in `GdFeaturesToCs.Features.*` and are never imported by user code.

4. Build the project. The addon source compiles into your game assembly, like any other Godot C# script.

The addon folder contains no demo and no test project. Copy it as one unit and the build works with no `.csproj` change.

## Attributes

### `[OnReady("Path")]`

The C# equivalent of `@onready var x = $Path`. The path is relative to the node that calls `InitializeGdFeatures()`.

```csharp
[OnReady("UI/Title")] private Label _title = null!;                          // private field
[OnReady("UI/Body")] protected Label Body = null!;                           // protected field
[OnReady("%HealthBar")] public ProgressBar Health { get; private set; } = null!;  // unique name
[OnReady("UI/Title")] public Label Title { get; private set; } = null!;      // property
```

Rules:

- The member must be an instance member that can be written at runtime. `static`, `readonly`, `init`-only members, and value types are reported as errors.
- A missing node, a wrong path, or a wrong type reports an error that names the member, the path, and the expected type.
- The member is not changed when the node is missing or has the wrong type.

### `[Export]`

Godot's own attribute. Use it on fields and properties that the inspector should show.

```csharp
[Export] public int Damage { get; set; } = 10;
[Export] public string PlayerName { get; set; } = "Hero";
[Export] public Godot.Collections.Array<string> Tags { get; set; } = new();
```

This addon reports an error when the member is static, read-only, has no getter, or has a type that Godot cannot store in a Variant.

### `[ExportRange(min, max)]`

Godot C# has no range attribute. This addon adds one. It validates the range and clamps the value at ready time.

```csharp
[Export, ExportRange(0, 100)]
public int Volume { get; set; } = 50;

[Export(PropertyHint.Range, "0,1,0.01")]
[ExportRange(0, 1, 0.01)]
public float Speed { get; set; } = 1f;

[Export, ExportRange(0, 100, OrGreater = true)]
public int Score { get; set; } = 0;
```

Properties:

| Member | Default | Meaning |
| --- | --- | --- |
| `Min` | — | Smallest allowed value |
| `Max` | — | Largest allowed value |
| `Step` | `1` | Slider step, set by the third constructor argument |
| `OrGreater` | `false` | Allow values above `Max` |
| `OrLess` | `false` | Allow values below `Min` |
| `Clamp` | `true` | Clamp an out-of-range value at ready time |

Godot's `ExportAttribute` is sealed, so the slider hint is a separate attribute. Keep the two number lists equal:

```csharp
ExportRangeAttribute range = new ExportRangeAttribute(0, 1, 0.01);
GD.Print(range.GetRangeHint()); // 0,1,0.01
```

### `[Tool]`

Godot's own attribute. Put it on a `partial` class that derives from `Node` or `Resource`.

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

This addon reports an error when `[Tool]` is used on a class that is not a `GodotObject`, and a warning for abstract classes.

### `[Signal]`

Godot's own attribute. The addon checks the rules that Godot expects:

```csharp
[Signal]
public delegate void CountedEventHandler(int value);
```

- The delegate is public.
- The name ends with `EventHandler`.
- The return type is `void`.
- Every parameter type is Variant-compatible.
- The declaring class derives from `GodotObject`.

## Architecture

```text
Node._Ready()
  └── this.InitializeGdFeatures()        Core/GdFeatures.cs
        ├── ReflectionCache.GetPlan(type)          Core/ReflectionCache.cs
        │     └── TypePlan { attributed members, signals, type attributes }
        │           built once per type, filtered per attribute on demand
        ├── plan.HasFeatures ? continue : return        (zero work when unused)
        └── FeatureRegistry.Default.Handlers            Core/FeatureRegistry.cs
              ├── OnReadyHandler      Features/OnReady/
              ├── ExportHandler       Features/Export/
              ├── ExportRangeHandler  Features/ExportRange/
              ├── ToolHandler         Features/Tool/
              └── SignalHandler       Features/Signal/
                    └── IFeatureTarget.Apply()
                          ├── fake target in tests
                          └── NodeFeatureTarget -> Diagnostics -> GD.PushError / GD.PushWarning
```

Source tree:

```text
addons/gd_features_to_cs/
├── GdFeaturesToCsPlugin.cs     Editor plugin entry point
├── plugin.cfg                  Plugin metadata
├── Core/                       Engine, registry, cache, diagnostics, validators
├── Features/                   One folder per feature
│   ├── OnReady/
│   ├── Export/
│   ├── ExportRange/
│   ├── Tool/
│   └── Signal/
├── Docs/                       Guides, cheatsheet, architecture, extending
├── README.md
├── LICENSE.md
└── CHANGELOG.md
```

The demo and the tests live in `dev/` at the repository root. They are not part of the addon payload.

## Add a feature

1. Create `Features/MyFeature/`.
2. Add the attribute and a handler that derives from `FeatureHandler`:

   ```csharp
   public sealed class MyFeatureHandler : FeatureHandler
   {
       public override string FeatureName => nameof(MyFeatureAttribute);

       public override bool AppliesTo(TypePlan plan)
       {
           return plan is not null && plan.GetMembers<MyFeatureAttribute>().Count > 0;
       }

       protected override void OnApply(IFeatureTarget target)
       {
           foreach (MemberPlan member in target.Plan.GetMembers<MyFeatureAttribute>())
           {
               // Report problems with Error(target, "...") or Warning(target, "...")
           }
       }
   }
   ```

3. Add one line in `Core/FeatureRegistration.cs`:

   ```csharp
   registry.Register(new MyFeatureHandler());
   ```

`TypePlan` caches the answer per attribute type, so `Core/ReflectionCache.cs`, `Core/TypePlan.cs`, and every other handler stay untouched.

## Diagnostics

Errors go to the Godot log and start with `[GdFeaturesToCs] [FeatureName]`:

```text
[GdFeaturesToCs] [OnReadyAttribute] Hud._title found no node at "UI/Title". Check the path from Hud and that the node exists in the scene. Expected type: Label.
[GdFeaturesToCs] [OnReadyAttribute] "UI/Title" is a Button, but Hud._title expects Label. Change the member type, or point the path to a matching node.
[GdFeaturesToCs] [ExportAttribute] Hud._speed is read-only. Godot cannot write an exported readonly field. Remove readonly, or use a property with a setter.
```

- No error throws an exception. The scene keeps running.
- Each message is logged once per session, so 100 enemies with the same bad path print one error.
- After a fix, call `GdFeatures.ResetDiagnostics()` and reload the editor.

## Troubleshooting

| Problem | Fix |
| --- | --- |
| Nothing is injected | Call `this.InitializeGdFeatures();` at the start of `_Ready()` |
| `[OnReady]` reports "found no node" | Check the path from this node. Use `%Name` for a unique name |
| The member is `null` after the call | Read the error in the Output panel; wrong type and missing node are reported there |
| No slider in the inspector | Add the range hint: `[Export(PropertyHint.Range, "0,100,1")]` |
| Build fails in the game project | Exclude `Demo/` and `tests/` with the `Compile Remove` lines above |

## Performance

- One `ConditionalWeakTable` lookup per type. The plan is built once, then reused by every node of that type.
- When a type has no attribute, `InitializeGdFeatures()` returns after that lookup. No handler runs.
- Registry reads are lock-free: handlers are published as a copy-on-write array.
- Plans hold `FieldInfo` and `PropertyInfo` objects, so no attribute scanning happens per node.
- Each feature filters the plan once per type with `GetMembers<TAttribute>()`; the result is cached in a `ConcurrentDictionary`.

## Demo

1. Open `dev/Demo/project.godot` in Godot.
2. Press F5.
3. Open one scene per attribute from the menu.

The demo `.csproj` links `../../addons/gd_features_to_cs/Core` and `../../addons/gd_features_to_cs/Features`, so the demo needs no copy of the addon.

## Build-time checks

A Roslyn analyzer reports the same mistakes during the build: `[OnReady]` on a static, readonly, `init`-only, or value-type member, an invalid node path, and `[ExportRange]` without `[Export]` or with `min` greater than `max`.

The analyzer is optional and is not part of `addons/gd_features_to_cs/`, because the addon must build with no extra dependency. Its source is in `dev/analyzers/`. `free.csproj` and the demo already use it.

```bash
dotnet build dev/analyzers/GdFeaturesToCs.Analyzers/GdFeaturesToCs.Analyzers.csproj -c Release
```

```xml
<ItemGroup>
  <Analyzer Include="path/to/GdFeaturesToCs.Analyzers.dll" />
</ItemGroup>
```

See [Docs/analyzers.md](Docs/analyzers.md) for the seven rules, their ids, and how to turn them into errors.

## Tests

Unit tests run without an engine:

```bash
cd dev/tests
dotnet test
```

Handlers are tested through `IFeatureTarget`, a small interface with a fake target, so success and error paths are both covered.

Engine tests run on Godot, headless:

```bash
cd dev
./run-godot-tests.sh
```

`dev/godot_tests/` is a small Godot project. The script builds it, then runs two phases:

| Phase | Mode | Checks |
| --- | --- | --- |
| `[OnReady]` | game, headless | A private field, a property, and an inherited private field hold the exact node at the path. A missing path and a wrong node type leave the member `null` and print an error. |
| `[Tool]` | editor, headless | The `[Tool]` script runs `_Ready()` with `Engine.IsEditorHint() == true`, and `[OnReady]` injects inside it. |

Each phase prints `[GodotTests] PASS`, `FAIL`, and `RESULT` lines. The script exits with code 1 when a check fails. The two error lines in the `[OnReady]` phase are expected: they come from the negative checks.

Set `GODOT` when the engine is not in `PATH`:

```bash
GODOT=/path/to/godot ./run-godot-tests.sh
```

The analyzer has its own tests:

```bash
dotnet test dev/analyzers/GdFeaturesToCs.Analyzers.Tests/GdFeaturesToCs.Analyzers.Tests.csproj
```

## Compatibility

- Godot 4.2 or newer with C# / .NET 6 or newer.
- `[OnReady]` and `[ExportRange]` are plain attributes; they need no engine version beyond the one above.
- The demo and the tests use the Godot 4.8 SDK and `net10.0` because that is the installed engine. Change the version in `Demo/GdFeaturesDemo.csproj` to match your engine.

## License

MIT. See [LICENSE.md](LICENSE.md).
