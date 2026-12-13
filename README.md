# GdFeaturesToCs

GDScript-style features for Godot C#. One call in `_Ready()`, cached reflection, and clear errors.

- `[OnReady("Path")]` injects nodes like `@onready`
- `[ExportRange(min, max)]` limits numbers like `@export_range`
- Checks `[Export]`, `[Tool]`, and `[Signal]` with readable errors
- Optional Roslyn analyzer reports mistakes at build time
- Godot 4.2+ / .NET 6+, no NuGet dependency in the addon
- Zero work per node when no attribute is used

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

## Install

1. Copy `addons/gd_features_to_cs/` into your project.
2. Enable the plugin in **Project > Project Settings > Plugins**.
3. Add `using GdFeaturesToCs;` to one script.
4. Add the attributes, then call `this.InitializeGdFeatures();` at the start of `_Ready()`.

The release zip contains only `addons/gd_features_to_cs/`. Unzip it at the project root.

## Attributes

| GDScript | C# with this addon |
| --- | --- |
| `@onready var title = $UI/Title` | `[OnReady("UI/Title")] private Label _title = null!;` |
| `@export var speed = 5` | `[Export] public int Speed { get; set; } = 5;` |
| `@export_range(0, 100) var volume = 50` | `[Export, ExportRange(0, 100)] public int Volume { get; set; } = 50;` |
| `@tool` | `[Tool]` on the class |
| `signal counted(value)` | `[Signal] public delegate void CountedEventHandler(int value);` |

## Build-time checks

The optional Roslyn analyzer reports these mistakes while you build, not when the game runs:

`GDF001` `[OnReady]` on a static member, `GDF002` readonly field, `GDF003` `init`-only property, `GDF004` value-type member, `GDF005` bad node path, `GDF006` `[ExportRange]` without `[Export]`, `GDF007` `min` greater than `max`.

The analyzer source is in `dev/analyzers/`. See [build-time checks](addons/gd_features_to_cs/Docs/analyzers.md) for the rules and how to enable it in another project.

## Documentation

- [addons/gd_features_to_cs/README.md](addons/gd_features_to_cs/README.md) - full feature guide
- [Docs/getting-started.md](addons/gd_features_to_cs/Docs/getting-started.md)
- [Docs/attributes.md](addons/gd_features_to_cs/Docs/attributes.md)
- [Docs/cheatsheet.md](addons/gd_features_to_cs/Docs/cheatsheet.md)
- [Docs/analyzers.md](addons/gd_features_to_cs/Docs/analyzers.md)
- [Docs/architecture.md](addons/gd_features_to_cs/Docs/architecture.md)
- [Docs/extending.md](addons/gd_features_to_cs/Docs/extending.md)
- [Docs/troubleshooting.md](addons/gd_features_to_cs/Docs/troubleshooting.md)

## Repository layout

| Path | Content |
| --- | --- |
| `addons/gd_features_to_cs/` | The addon. This folder is the payload. |
| `dev/Demo/` | Godot project with one scene per attribute |
| `dev/tests/` | Unit tests for every handler |
| `dev/godot_tests/` | Headless Godot tests for `[OnReady]` and `[Tool]` |
| `dev/analyzers/` | Roslyn analyzer and its tests |
| `.github/workflows/ci.yml` | Build, tests, release zip |

The demo and the tests are not part of the addon payload.

## Tests

```bash
dotnet test dev/tests/GdFeaturesToCs.Tests.csproj
dotnet test dev/analyzers/GdFeaturesToCs.Analyzers.Tests/GdFeaturesToCs.Analyzers.Tests.csproj
```

Headless Godot tests:

```bash
cd dev
GODOT=/path/to/godot ./run-godot-tests.sh
```

## License

MIT. See [LICENSE.txt](LICENSE.txt).
