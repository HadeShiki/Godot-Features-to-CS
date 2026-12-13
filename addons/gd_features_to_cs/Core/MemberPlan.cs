#nullable enable
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace GdFeaturesToCs;

/// <summary>
/// Describes one field or property that carries at least one attribute.
/// </summary>
public sealed class MemberPlan
{
    private readonly FieldInfo? _field;
    private readonly PropertyInfo? _property;

    internal MemberPlan(MemberInfo member, Attribute[] attributes)
    {
        Member = member;
        Attributes = attributes;
        _field = member as FieldInfo;
        _property = member as PropertyInfo;

        if (_field is null && _property is null)
        {
            throw new ArgumentException($"{member.Name} is not a field or a property.", nameof(member));
        }

        Name = member.Name;
        MemberType = _field?.FieldType ?? _property!.PropertyType;
        IsStatic = _field?.IsStatic ?? IsStaticProperty(_property!);
        IsReadOnlyField = _field is not null && (_field.IsInitOnly || _field.IsLiteral);
        IsInitOnly = _property is not null && HasInitModifier(_property);
        CanRead = _field is not null || _property!.GetGetMethod(true) is not null;
        CanWrite = _field is not null ? !IsReadOnlyField : _property!.GetSetMethod(true) is not null;
    }

    /// <summary>Gets the reflected field or property.</summary>
    public MemberInfo Member { get; }

    /// <summary>Gets every attribute of the member, including inherited attributes.</summary>
    public IReadOnlyList<Attribute> Attributes { get; }

    /// <summary>Gets the member name, as written in source.</summary>
    public string Name { get; }

    /// <summary>Gets the declared type of the member.</summary>
    public Type MemberType { get; }

    /// <summary>Gets a value that is <see langword="true"/> when the member is static.</summary>
    public bool IsStatic { get; }

    /// <summary>Gets a value that is <see langword="true"/> when the member is a readonly or const field.</summary>
    public bool IsReadOnlyField { get; }

    /// <summary>Gets a value that is <see langword="true"/> when the member is a property with an <c>init</c> accessor.</summary>
    public bool IsInitOnly { get; }

    /// <summary>Gets a value that is <see langword="true"/> when the member can be read.</summary>
    public bool CanRead { get; }

    /// <summary>Gets a value that is <see langword="true"/> when a feature can assign the member.</summary>
    public bool CanWrite { get; }

    /// <summary>Gets the first attribute of the requested type.</summary>
    /// <typeparam name="TAttribute">The attribute type to find.</typeparam>
    /// <returns>The attribute, or <see langword="null"/> when the member does not have it.</returns>
    /// <example>
    /// <code>
    /// OnReadyAttribute? attribute = member.GetAttribute&lt;OnReadyAttribute&gt;();
    /// </code>
    /// </example>
    public TAttribute? GetAttribute<TAttribute>()
        where TAttribute : Attribute
    {
        foreach (Attribute attribute in Attributes)
        {
            if (attribute is TAttribute match)
            {
                return match;
            }
        }

        return null;
    }

    /// <summary>Reads the current value of the member.</summary>
    /// <param name="instance">The object to read from.</param>
    /// <returns>The current value.</returns>
    public object? GetValue(object instance)
    {
        return _field is not null ? _field.GetValue(instance) : _property!.GetValue(instance);
    }

    /// <summary>Writes the value of the member.</summary>
    /// <param name="instance">The object to write to.</param>
    /// <param name="value">The new value.</param>
    public void SetValue(object instance, object? value)
    {
        if (_field is not null)
        {
            _field.SetValue(instance, value);
            return;
        }

        _property!.SetValue(instance, value);
    }

    internal bool HasAttribute(Type attributeType)
    {
        foreach (Attribute attribute in Attributes)
        {
            if (attributeType.IsInstanceOfType(attribute))
            {
                return true;
            }
        }

        return false;
    }

    private static bool HasInitModifier(PropertyInfo property)
    {
        MethodInfo? setter = property.GetSetMethod(true);
        if (setter is null)
        {
            return false;
        }

        foreach (Type modifier in setter.ReturnParameter.GetRequiredCustomModifiers())
        {
            if (modifier == typeof(IsExternalInit))
            {
                return true;
            }
        }

        return false;
    }

    private static bool IsStaticProperty(PropertyInfo property)
    {
        MethodInfo? accessor = property.GetGetMethod(true) ?? property.GetSetMethod(true);
        return accessor is not null && accessor.IsStatic;
    }
}
