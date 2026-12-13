# Build-time checks

The addon checks members when the node is ready. A Roslyn analyzer can check them while you build, before you start the game.

The analyzer is optional. It is not part of `addons/gd_features_to_cs/`, because the addon must build with no extra dependency. The source lives in `dev/analyzers/GdFeaturesToCs.Analyzers/` in this repository.

## Rules

Every rule has severity `Warning` by default.

| ID | Reports |
| --- | --- |
| `GDF001` | `[OnReady]` on a static member |
| `GDF002` | `[OnReady]` on a readonly field |
| `GDF003` | `[OnReady]` on an `init`-only property |
| `GDF004` | `[OnReady]` on a value-type member |
| `GDF005` | `[OnReady]` with an empty, absolute, or `..` path |
| `GDF006` | `[ExportRange]` without `[Export]` |
| `GDF007` | `[ExportRange]` with `min` greater than `max` |

The messages are the same as the runtime errors, so a fix in one place also explains the other.

## Enable it

This repository already uses the analyzer in `free.csproj` and `dev/Demo/GdFeaturesDemo.csproj`:

```xml
<ProjectReference Include="dev/analyzers/GdFeaturesToCs.Analyzers/GdFeaturesToCs.Analyzers.csproj"
                  OutputItemType="Analyzer"
                  ReferenceOutputAssembly="false" />
```

For another project, build the analyzer and reference the DLL:

```bash
dotnet build dev/analyzers/GdFeaturesToCs.Analyzers/GdFeaturesToCs.Analyzers.csproj -c Release
```

```xml
<ItemGroup>
  <Analyzer Include="path/to/GdFeaturesToCs.Analyzers.dll" />
</ItemGroup>
```

## Make a rule fail the build

Add a `.editorconfig` entry:

```ini
[*.cs]
dotnet_diagnostic.GDF003.severity = error
```

Or set the warning as an error in the project file:

```xml
<WarningsAsErrors>GDF001;GDF002;GDF003</WarningsAsErrors>
```

## Limits

The analyzer reads code, not scenes.

- A path can be valid in form and still miss the node at runtime.
- The node type cannot be compared with the member type at build time.
- A property with no setter is not reported at build time. The runtime still reports it.
- `[ExportRange]` on a non-numeric member is not reported at build time. The runtime still reports it.

## Tests

```bash
dotnet test dev/analyzers/GdFeaturesToCs.Analyzers.Tests/GdFeaturesToCs.Analyzers.Tests.csproj
```

## Related

- [Attributes](attributes.md)
- [Troubleshooting](troubleshooting.md)
