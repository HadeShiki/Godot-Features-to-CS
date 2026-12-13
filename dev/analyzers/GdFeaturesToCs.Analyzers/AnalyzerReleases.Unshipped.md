; Unshipped analyzer release
; https://github.com/dotnet/roslyn-analyzers/blob/main/src/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
GDF001 | GdFeaturesToCs | Warning | [OnReady] on a static member
GDF002 | GdFeaturesToCs | Warning | [OnReady] on a readonly field
GDF003 | GdFeaturesToCs | Warning | [OnReady] on an init-only property
GDF004 | GdFeaturesToCs | Warning | [OnReady] on a value-type member
GDF005 | GdFeaturesToCs | Warning | [OnReady] has an invalid node path
GDF006 | GdFeaturesToCs | Warning | [ExportRange] without [Export]
GDF007 | GdFeaturesToCs | Warning | [ExportRange] has min greater than max
