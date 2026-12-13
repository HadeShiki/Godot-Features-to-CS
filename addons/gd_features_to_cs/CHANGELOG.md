# Changelog

All notable changes to this project are documented in this file.
This project follows [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Added

- Roslyn analyzer with seven build-time rules: `[OnReady]` on a static, readonly, `init`-only, or value-type member, an invalid node path, and `[ExportRange]` without `[Export]` or with `min` greater than `max`.
- Analyzer tests for every rule, and a probe that shows the warnings in a real Godot project build.
- `Docs/analyzers.md`, which lists the rules and explains how to enable the analyzer in another project.
- CI workflow with build, unit tests, headless Godot tests, analyzer tests, and a release zip of `addons/gd_features_to_cs/`.

## [1.0.0] - 2026-12-13

### Added

- `[OnReady("Path")]` node injection for private, protected, and public fields and properties.
- `[ExportRange(min, max)]` and `[ExportRange(min, max, step)]` validation and clamping for exported numbers.
- Handlers that validate `[Export]`, `[Tool]`, and `[Signal]` declarations with actionable errors.
- `InitializeGdFeatures()` extension method with one cache lookup per type.
- Thread-safe `FeatureRegistry` with copy-on-write reads.
- `ReflectionCache` with weak type keys and per-type plans.
- `NodePathValidator` and `VariantTypeValidator` public helpers.
- Editor plugin entry point (`GdFeaturesToCsPlugin`).
- Demo project with one scene per attribute.
- xUnit tests for every handler, both success and error paths.
- English documentation set in `Docs/`: getting started, attributes, cheatsheet, architecture, extending, troubleshooting.

### Changed

- The addon payload is only `addons/gd_features_to_cs/`. The demo and tests moved to `dev/`, so a copy of the addon builds with no `.csproj` change.
- Each handler implements `OnApply()` only; the base class handles argument checks.
- `[OnReady]` rejects `init`-only properties, because it writes members at runtime.
- Each diagnostic message is logged once per session. Call `GdFeatures.ResetDiagnostics()` after a fix.
