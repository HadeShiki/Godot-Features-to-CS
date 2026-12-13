# GdFeaturesToCs

[![CI](https://github.com/HadeShiki/Godot-Features-to-CS/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/HadeShiki/Godot-Features-to-CS/actions/workflows/ci.yml)
![Godot 4.2+](https://img.shields.io/badge/Godot-4.2%2B-478cbf)
![.NET 6+](https://img.shields.io/badge/.NET-6.0%2B-512bd4)

GDScript-style attributes for Godot C#. One call in `_Ready()`, cached reflection, and clear errors.

- `[OnReady("Path")]` injects nodes like `@onready`
- `[ExportRange(min, max)]` adds a slider and clamps the value like `@export_range`
- Checks `[Export]`, `[Tool]`, and `[Signal]` and reports mistakes with a readable message
- Optional Roslyn analyzer reports mistakes at build time
- Godot 4.2+ / .NET 6+, no NuGet dependency in the addon
- Zero work per node when no attribute is used

```csharp
[OnReady("UI/Title")] private Label _title = null!;
[Export, ExportRange(0, 100)] public int Volume { get; set; } = 50;

public override void _Ready()
{
    this.InitializeGdFeatures();
    _title.Text = $"Volume {Volume}";
}
```

## Install and use

See [addons/gd_features_to_cs/README.md](addons/gd_features_to_cs/README.md). It has the install steps, every attribute with examples, the diagnostics, and the tests.

The addon is the folder `addons/gd_features_to_cs/`. The release zip contains only that folder. Unzip it at the project root.

## This repository also holds

| Path | Content |
| --- | --- |
| `dev/Demo/` | Godot project with one scene per attribute |
| `dev/tests/` | Unit tests for every handler |
| `dev/godot_tests/` | Headless Godot tests for `[OnReady]` and `[Tool]` |
| `dev/analyzers/` | Roslyn analyzer `GDF001`-`GDF007` and its tests |
| `.github/workflows/ci.yml` | Build, tests, release zip on a `v*` tag |

None of these folders go into the addon payload.

## License

MIT. See [LICENSE.txt](LICENSE.txt).
