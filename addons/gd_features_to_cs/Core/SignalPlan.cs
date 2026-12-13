#nullable enable
using System;
using System.Collections.Generic;
using System.Reflection;

namespace GdFeaturesToCs;

/// <summary>
/// Describes one nested delegate that carries at least one attribute.
/// </summary>
public sealed class SignalPlan
{
    internal SignalPlan(Type delegateType, Attribute[] attributes)
    {
        DelegateType = delegateType;
        Attributes = attributes;
        Name = delegateType.Name;
        IsPublic = delegateType.IsNestedPublic || delegateType.IsPublic;

        MethodInfo? invoke = delegateType.GetMethod("Invoke");
        ReturnType = invoke?.ReturnType ?? typeof(void);

        ParameterInfo[] parameters = invoke?.GetParameters() ?? Array.Empty<ParameterInfo>();
        Type[] parameterTypes = new Type[parameters.Length];
        for (int index = 0; index < parameters.Length; index++)
        {
            parameterTypes[index] = parameters[index].ParameterType;
        }

        ParameterTypes = parameterTypes;
    }

    /// <summary>Gets the nested delegate type.</summary>
    public Type DelegateType { get; }

    /// <summary>Gets every attribute of the delegate.</summary>
    public IReadOnlyList<Attribute> Attributes { get; }

    /// <summary>Gets the delegate name.</summary>
    public string Name { get; }

    /// <summary>Gets a value that is <see langword="true"/> when the delegate is public.</summary>
    public bool IsPublic { get; }

    /// <summary>Gets the return type of the delegate.</summary>
    public Type ReturnType { get; }

    /// <summary>Gets the parameter types of the delegate, in declaration order.</summary>
    public IReadOnlyList<Type> ParameterTypes { get; }

    /// <summary>Gets the first attribute of the requested type.</summary>
    /// <typeparam name="TAttribute">The attribute type to find.</typeparam>
    /// <returns>The attribute, or <see langword="null"/> when the delegate does not have it.</returns>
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
}
