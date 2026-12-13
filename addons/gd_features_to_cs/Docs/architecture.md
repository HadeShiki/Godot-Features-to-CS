# Architecture

The addon turns attribute declarations into one cached plan per type. Each feature reads its own part of the plan.

## One call, five steps

```text
Node._Ready()
  └── this.InitializeGdFeatures()                    Core/GdFeatures.cs
        1. ReflectionCache.GetPlan(node.GetType())   Core/ReflectionCache.cs
        2. plan.HasFeatures ? continue : return      (no attribute = stop here)
        3. read FeatureRegistry.Default.Handlers     Core/FeatureRegistry.cs
        4. skip handlers where AppliesTo(plan) is false
        5. handler.OnNodeReady(node)                 FeatureHandler -> NodeFeatureTarget
              └── OnApply(IFeatureTarget)
                    ├── FakeTarget in tests
                    └── NodeFeatureTarget: ResolveNode, Diagnostics
```

## Core types

| Type | File | Responsibility |
| --- | --- | --- |
| `GdFeatures` | `Core/GdFeatures.cs` | Public entry point and diagnostics reset |
| `ReflectionCache` | `Core/ReflectionCache.cs` | Build one `TypePlan` per type, keep it weakly |
| `TypePlan` | `Core/TypePlan.cs` | Attributed members, signal delegates, type attributes, per-attribute cache |
| `MemberPlan` | `Core/MemberPlan.cs` | One field or property, its attributes, read and write |
| `SignalPlan` | `Core/SignalPlan.cs` | One nested delegate and its signature |
| `FeatureRegistry` | `Core/FeatureRegistry.cs` | Thread-safe handler list with copy-on-write reads |
| `FeatureRegistration` | `Core/FeatureRegistration.cs` | The only file that lists the built-in handlers |
| `IFeatureHandler` | `Core/IFeatureHandler.cs` | `FeatureName` and `OnNodeReady(Node)` |
| `FeatureHandler` | `Core/FeatureHandler.cs` | Base class: node adapter, argument checks, `Error` and `Warning` |
| `IFeatureTarget` | `Core/IFeatureTarget.cs` | What a handler needs, without a Godot runtime |
| `NodePathValidator` | `Core/NodePathValidator.cs` | Relative path rules |
| `VariantTypeValidator` | `Core/VariantTypeValidator.cs` | Variant-compatible type rules |
| `Diagnostics` | `Core/Diagnostics.cs` | One log line per unique message |

## The plan

`ReflectionCache` walks the type and its base types once. It keeps every field and property that has at least one attribute, and every nested delegate that has an attribute. It also keeps the attributes of the type itself.

```text
TypePlan
├── Type
├── Members[]        each has Attributes[], MemberType, CanRead, CanWrite
├── Signals[]        each has DelegateType, ReturnType, ParameterTypes
├── TypeAttributes[] e.g. [Tool]
├── HasFeatures
├── GetMembers<TAttribute>()   cached filter
├── GetSignals<TAttribute>()   cached filter
└── GetTypeAttribute<TAttribute>()
```

Every feature can read the same plan. Each filter result is cached in a `ConcurrentDictionary`, so the filter runs once per type.

The cache uses `ConditionalWeakTable<Type, TypePlan>`. Types stay collectable, and `Clear()` supports editor hot reloads.

## Handler contract

```csharp
public interface IFeatureHandler
{
    string FeatureName { get; }
    void OnNodeReady(Node node);
}
```

`FeatureHandler` adds the useful parts:

- `Apply(IFeatureTarget)` checks the argument and calls `OnApply`.
- `AppliesTo(TypePlan)` lets the registry skip a handler that has no work.
- `Describe`, `Error`, and `Warning` keep messages short and consistent.

A handler never throws for bad user code. It reports and returns.

## Why it is fast

| Cost | When it is paid |
| --- | --- |
| Type scan and attribute read | Once per type |
| Attribute filter | Once per feature and type |
| Type plan lookup | Once per node (weak table, no lock) |
| Handler list read | Once per node (array snapshot, no lock) |

A type without attributes stops after the plan lookup. No handler runs.

## Thread safety

- `FeatureRegistry` writes inside a lock and publishes a new array. Reads use the array, so they never wait.
- `ReflectionCache` uses `ConditionalWeakTable`, which is thread-safe.
- `Diagnostics` uses `ConcurrentDictionary`.
- Handlers themselves are stateless. You can call `InitializeGdFeatures` for different nodes on different threads.

## Editor and runtime

`NodeFeatureTarget.IsEditor` reports `Engine.IsEditorHint()`. `[Tool]` scripts run the same path in the editor. Nothing in the addon writes to the scene or the resource files.

## Source tree

```text
addons/gd_features_to_cs/
├── GdFeaturesToCsPlugin.cs     Editor plugin entry point
├── plugin.cfg                  Plugin metadata
├── Core/                       Engine, registry, cache, diagnostics, validators
├── Features/
│   ├── OnReady/                Attribute and handler
│   ├── Export/                 Handler for Godot's attribute
│   ├── ExportRange/            Attribute and handler
│   ├── Tool/                   Handler for Godot's attribute
│   └── Signal/                 Handler for Godot's attribute
├── Docs/                       This documentation
├── README.md
├── LICENSE.md
└── CHANGELOG.md
```

The demo (`dev/Demo/`) and the tests (`dev/tests/`) live outside the addon payload at the repository root. Each one links `addons/gd_features_to_cs/Core` and `addons/gd_features_to_cs/Features` with a relative path.

## Related

- [Extending](extending.md)
- [Attributes](attributes.md)
