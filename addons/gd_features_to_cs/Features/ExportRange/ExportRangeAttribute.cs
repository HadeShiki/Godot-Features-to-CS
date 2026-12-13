#nullable enable
using System;
using System.Globalization;

namespace GdFeaturesToCs;

/// <summary>
/// Limits an exported numeric member to a range and lets this addon validate and clamp it.
/// This is the C# equivalent of GDScript <c>@export_range(min, max)</c>.
/// </summary>
/// <remarks>
/// Godot C# has no range attribute. Add <see cref="Godot.ExportAttribute"/> on the same member when
/// the inspector must show a slider. Use <see cref="GetRangeHint"/> to build its hint string.
/// </remarks>
/// <example>
/// <code>
/// public partial class Settings : Node
/// {
///     [Export, ExportRange(0, 100)]
///     public int Volume { get; set; } = 50;
///
///     [Export(PropertyHint.Range, "0,1,0.01")]
///     [ExportRange(0, 1, 0.01)]
///     public float Speed { get; set; } = 1f;
/// }
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class ExportRangeAttribute : Attribute
{
    /// <summary>Initializes a new instance of the <see cref="ExportRangeAttribute"/> class with a step of <c>1</c>.</summary>
    /// <param name="min">The smallest allowed value.</param>
    /// <param name="max">The largest allowed value.</param>
    public ExportRangeAttribute(double min, double max)
        : this(min, max, 1)
    {
    }

    /// <summary>Initializes a new instance of the <see cref="ExportRangeAttribute"/> class.</summary>
    /// <param name="min">The smallest allowed value.</param>
    /// <param name="max">The largest allowed value.</param>
    /// <param name="step">The slider step that <see cref="GetRangeHint"/> writes.</param>
    public ExportRangeAttribute(double min, double max, double step)
    {
        Min = min;
        Max = max;
        Step = step;
    }

    /// <summary>Gets the smallest allowed value.</summary>
    public double Min { get; }

    /// <summary>Gets the largest allowed value.</summary>
    public double Max { get; }

    /// <summary>Gets the slider step.</summary>
    public double Step { get; }

    /// <summary>Gets or sets a value that is <see langword="true"/> when values above <see cref="Max"/> are allowed.</summary>
    public bool OrGreater { get; set; }

    /// <summary>Gets or sets a value that is <see langword="true"/> when values below <see cref="Min"/> are allowed.</summary>
    public bool OrLess { get; set; }

    /// <summary>Gets or sets a value that is <see langword="true"/> when out-of-range values are clamped instead of only reported. Defaults to <see langword="true"/>.</summary>
    public bool Clamp { get; set; } = true;

    /// <summary>Builds the <see cref="Godot.PropertyHint.Range"/> hint string that Godot needs for the inspector slider.</summary>
    /// <returns>A string such as <c>0,100,1</c>.</returns>
    public string GetRangeHint()
    {
        return string.Format(CultureInfo.InvariantCulture, "{0},{1},{2}", Min, Max, Step);
    }
}
