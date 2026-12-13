#nullable enable
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;

namespace GdFeaturesToCs;

/// <summary>
/// Caches per-type reflection work so scanning attributes happens once per type, not once per node.
/// </summary>
/// <remarks>
/// The cache is thread-safe and holds weak references to types, so it never keeps a type alive.
/// </remarks>
public static class ReflectionCache
{
    private static readonly ConditionalWeakTable<Type, TypePlan> Plans = new ConditionalWeakTable<Type, TypePlan>();

    /// <summary>Gets the cached plan for a type, and builds the plan on the first call.</summary>
    /// <param name="type">The type to inspect.</param>
    /// <returns>The plan for <paramref name="type"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="type"/> is <see langword="null"/>.</exception>
    public static TypePlan GetPlan(Type type)
    {
        if (type is null)
        {
            throw new ArgumentNullException(nameof(type));
        }

        return Plans.GetValue(type, BuildPlan);
    }

    /// <summary>Removes every cached plan. Use it in editor tooling after a hot reload.</summary>
    public static void Clear()
    {
        Plans.Clear();
    }

    private static TypePlan BuildPlan(Type type)
    {
        List<MemberPlan> members = new List<MemberPlan>();
        HashSet<string> seenNames = new HashSet<string>(StringComparer.Ordinal);

        for (Type? current = type; current is not null && current != typeof(object); current = current.BaseType)
        {
            const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

            foreach (FieldInfo field in current.GetFields(Flags))
            {
                AddMember(field, members, seenNames);
            }

            foreach (PropertyInfo property in current.GetProperties(Flags))
            {
                AddMember(property, members, seenNames);
            }
        }

        List<SignalPlan> signals = new List<SignalPlan>();
        foreach (Type nested in type.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic))
        {
            if (!typeof(Delegate).IsAssignableFrom(nested))
            {
                continue;
            }

            Attribute[] attributes = Attribute.GetCustomAttributes(nested, true);
            if (attributes.Length > 0)
            {
                signals.Add(new SignalPlan(nested, attributes));
            }
        }

        Attribute[] typeAttributes = Attribute.GetCustomAttributes(type, true);
        return new TypePlan(type, members.ToArray(), signals.ToArray(), typeAttributes);
    }

    private static void AddMember(MemberInfo member, List<MemberPlan> members, HashSet<string> seenNames)
    {
        Attribute[] attributes = Attribute.GetCustomAttributes(member, true);
        if (attributes.Length == 0)
        {
            return;
        }

        if (!seenNames.Add(member.Name))
        {
            return;
        }

        members.Add(new MemberPlan(member, attributes));
    }
}
