# Documentation

Start with the guide that matches your task.

| Guide | Read it when |
| --- | --- |
| [Getting started](getting-started.md) | You install the addon and run the first script |
| [Attributes](attributes.md) | You need the full rules for one attribute |
| [Cheatsheet](cheatsheet.md) | You want a GDScript to C# translation, fast |
| [Build-time checks](analyzers.md) | You want mistakes in the editor and in the build log, before the game runs |
| [Architecture](architecture.md) | You want to know how the addon works and why it is fast |
| [Extending](extending.md) | You add a new feature or handler |
| [Troubleshooting](troubleshooting.md) | The Output panel shows a `[GdFeaturesToCs]` message |

The [main README](../README.md) is the short overview.

## Quick facts

- Entry point: one call, `this.InitializeGdFeatures();`, at the start of `_Ready()`.
- Public namespace: `GdFeaturesToCs`.
- Engine: Godot 4.2 or newer with C# / .NET 6 or newer.
- Dependencies: none.
- Cost when a type uses no attribute: one cache lookup per node.
- Build-time checks: optional Roslyn analyzer with seven rules.
