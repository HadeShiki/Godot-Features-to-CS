using Microsoft.CodeAnalysis;

namespace GdFeaturesToCs.Analyzers;

/// <summary>
/// Every diagnostic that the analyzer can report. The ids match the build-time checks.
/// </summary>
public static class DiagnosticDescriptors
{
    private const string Category = "GdFeaturesToCs";

    /// <summary>A <c>[OnReady]</c> member is static.</summary>
    public static readonly DiagnosticDescriptor OnReadyStatic = new(
        id: "GDF001",
        title: "[OnReady] on a static member",
        messageFormat: "{0} is static. [OnReady] works only on instance members. Remove static, or assign the node in _Ready().",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The addon writes the node into the member at runtime, so the member must belong to one instance.");

    /// <summary>A <c>[OnReady]</c> field is readonly.</summary>
    public static readonly DiagnosticDescriptor OnReadyReadOnly = new(
        id: "GDF002",
        title: "[OnReady] on a readonly field",
        messageFormat: "{0} is read-only. [OnReady] needs a settable field. Remove readonly, or assign the node in _Ready().",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The addon writes the node into the member at runtime, so a readonly field cannot hold it.");

    /// <summary>A <c>[OnReady]</c> property has an init accessor.</summary>
    public static readonly DiagnosticDescriptor OnReadyInitOnly = new(
        id: "GDF003",
        title: "[OnReady] on an init-only property",
        messageFormat: "{0} is init-only. [OnReady] writes the member at runtime, so remove init and use a private set, or assign the node in _Ready().",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "An init accessor runs only during construction, so the addon cannot write the member in _Ready().");

    /// <summary>A <c>[OnReady]</c> member has a value type.</summary>
    public static readonly DiagnosticDescriptor OnReadyValueType = new(
        id: "GDF004",
        title: "[OnReady] on a value-type member",
        messageFormat: "{0} is a value type ({1}). [OnReady] injects nodes, so use a reference type such as Node or Label.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "A node reference cannot be stored in an int, a struct, or an enum.");

    /// <summary>A <c>[OnReady]</c> path is empty, absolute, or goes up the tree.</summary>
    public static readonly DiagnosticDescriptor OnReadyPath = new(
        id: "GDF005",
        title: "[OnReady] has an invalid node path",
        messageFormat: "{0} has an invalid node path \"{1}\": {2}",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The path must be relative to the node. Absolute paths and '..' segments are not allowed.");

    /// <summary>An <c>[ExportRange]</c> member has no <c>[Export]</c>.</summary>
    public static readonly DiagnosticDescriptor ExportRangeWithoutExport = new(
        id: "GDF006",
        title: "[ExportRange] without [Export]",
        messageFormat: "{0} has [ExportRange] but no [Export]. Add [Export] to expose the value, or remove [ExportRange].",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "[ExportRange] limits a value that the inspector shows, so the member also needs [Export].");

    /// <summary>An <c>[ExportRange]</c> has a minimum above its maximum.</summary>
    public static readonly DiagnosticDescriptor ExportRangeEmpty = new(
        id: "GDF007",
        title: "[ExportRange] has min greater than max",
        messageFormat: "{0} has [ExportRange({1}, {2})] with min greater than max. Swap the values.",
        category: Category,
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true,
        description: "The range has no valid value when the minimum is above the maximum.");
}
