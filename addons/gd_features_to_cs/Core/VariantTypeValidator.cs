#nullable enable
using System;
using System.Collections.Generic;
using Godot;

namespace GdFeaturesToCs;

/// <summary>
/// Checks whether a type can travel through Godot's <see cref="Variant"/> type,
/// which is the requirement for <see cref="Godot.ExportAttribute"/> and signal arguments.
/// </summary>
public static class VariantTypeValidator
{
    private const int MaxDepth = 8;

    private static readonly HashSet<Type> Scalars = new HashSet<Type>
    {
        typeof(bool),
        typeof(char),
        typeof(sbyte),
        typeof(byte),
        typeof(short),
        typeof(ushort),
        typeof(int),
        typeof(uint),
        typeof(long),
        typeof(ulong),
        typeof(float),
        typeof(double),
        typeof(string),
        typeof(StringName),
        typeof(NodePath),
        typeof(Vector2),
        typeof(Vector2I),
        typeof(Vector3),
        typeof(Vector3I),
        typeof(Vector4),
        typeof(Vector4I),
        typeof(Rect2),
        typeof(Rect2I),
        typeof(Color),
        typeof(Transform2D),
        typeof(Transform3D),
        typeof(Basis),
        typeof(Quaternion),
        typeof(Projection),
        typeof(Aabb),
        typeof(Plane),
        typeof(Callable),
        typeof(Signal),
        typeof(Rid),
        typeof(Variant),
    };

    /// <summary>Gets a value that is <see langword="true"/> when Godot can export the type.</summary>
    /// <param name="type">The type to check.</param>
    /// <returns><see langword="true"/> for primitives, Godot types, enums, and arrays or lists of them.</returns>
    /// <example>
    /// <code>
    /// VariantTypeValidator.IsSupported(typeof(int));                    // true
    /// VariantTypeValidator.IsSupported(typeof(List&lt;Vector2&gt;));    // true
    /// VariantTypeValidator.IsSupported(typeof(DateTime));               // false
    /// </code>
    /// </example>
    public static bool IsSupported(Type type)
    {
        if (type is null)
        {
            throw new ArgumentNullException(nameof(type));
        }

        return IsSupported(type, 0);
    }

    private static bool IsSupported(Type type, int depth)
    {
        if (type is null || depth > MaxDepth)
        {
            return false;
        }

        if (type.IsEnum || Scalars.Contains(type))
        {
            return true;
        }

        if (typeof(GodotObject).IsAssignableFrom(type))
        {
            return true;
        }

        if (type.IsArray)
        {
            return type.GetArrayRank() == 1 && IsSupported(type.GetElementType()!, depth + 1);
        }

        if (!type.IsGenericType)
        {
            return false;
        }

        Type definition = type.GetGenericTypeDefinition();
        Type[] arguments = type.GetGenericArguments();

        if (definition == typeof(List<>)
            || definition == typeof(IList<>)
            || definition == typeof(Godot.Collections.Array<>))
        {
            return IsSupported(arguments[0], depth + 1);
        }

        if (definition == typeof(Dictionary<,>) || definition == typeof(Godot.Collections.Dictionary<,>))
        {
            return IsSupported(arguments[0], depth + 1) && IsSupported(arguments[1], depth + 1);
        }

        return false;
    }
}
