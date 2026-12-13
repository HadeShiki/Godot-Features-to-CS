# Getting started

This guide takes a new project from zero to a working attribute.

## Requirements

- Godot 4.2 or newer, .NET edition.
- .NET 6 SDK or newer.
- No NuGet package.

## Install

1. Copy the folder `addons/gd_features_to_cs/` into your Godot project. The result is `res://addons/gd_features_to_cs/`.
2. In Godot, open **Project > Project Settings > Plugins** and enable **GDFeaturesToCS**.
   To do it by hand, add this to `project.godot`:

   ```ini
   [editor_plugins]

   enabled=PackedStringArray("res://addons/gd_features_to_cs/plugin.cfg")
   ```

3. Build the C# project once. The addon source compiles into your game assembly, the same way a normal C# script does.

The addon has no editor UI. The plugin exists to reset the message cache after a script reload.

The addon folder contains no demo and no test project. Copy it as one unit and the build works with no `.csproj` change.

## First script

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

Three rules:

1. Add `using GdFeaturesToCs;` to the file that declares an attribute. This is the only using you need.
2. Call `this.InitializeGdFeatures();` at the start of `_Ready()`. Call it once.
3. Use paths relative to this node, such as `UI/Title` or `%HealthBar`.

## Check that it works

Run the scene. If a member is wrong, the Output panel shows one line that names the member, the path, and the expected type:

```text
[GdFeaturesToCs] [OnReadyAttribute] Hud._title found no node at "UI/Title". Check the path from Hud and that the node exists in the scene. Expected type: Label.
```

A correct setup prints nothing. No error stops the scene.

## Editor scripts

Put `[Tool]` on the class to run the same code in the editor:

```csharp
[Tool]
public partial class Marker : Node2D
{
    [Export] public float Radius { get; set; } = 64f;

    public override void _Ready()
    {
        this.InitializeGdFeatures();
        DrawCircle(Vector2.Zero, Radius, Colors.Orange);
    }
}
```

## Repository layout

The addon payload is `addons/gd_features_to_cs/`. The demo and the tests live in `dev/` at the repository root, outside the payload. The demo is a separate Godot project; the tests are a separate xUnit project. Both link the addon source with relative paths, so you do not copy the addon twice.

## Run the demo

1. Open `dev/Demo/project.godot` in Godot.
2. Press F5.
3. Open one scene per attribute from the menu.

If your game project contains `dev/`, exclude it from the game assembly:

```xml
<ItemGroup>
  <Compile Remove="dev/**/*.cs" />
</ItemGroup>
```

## Next

- Read [attributes.md](attributes.md) for every rule.
- Use [cheatsheet.md](cheatsheet.md) to translate a GDScript file.
- Check [troubleshooting.md](troubleshooting.md) when a message appears.
