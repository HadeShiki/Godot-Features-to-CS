#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace GdFeaturesToCs;

/// <summary>
/// Immutable description of the attribute work that a type needs.
/// </summary>
/// <remarks>
/// The plan stores every attributed member once. Each feature asks for its own attribute type with
/// <see cref="GetMembers{TAttribute}"/> or <see cref="GetSignals{TAttribute}"/>, and the answer is
/// cached. A new feature therefore needs no change in <c>Core/</c>.
/// </remarks>
public sealed class TypePlan
{
    private readonly MemberPlan[] _members;
    private readonly SignalPlan[] _signals;
    private readonly Attribute[] _typeAttributes;
    private readonly ConcurrentDictionary<Type, MemberPlan[]> _memberFilters = new ConcurrentDictionary<Type, MemberPlan[]>();
    private readonly ConcurrentDictionary<Type, SignalPlan[]> _signalFilters = new ConcurrentDictionary<Type, SignalPlan[]>();

    internal TypePlan(Type type, MemberPlan[] members, SignalPlan[] signals, Attribute[] typeAttributes)
    {
        Type = type;
        _members = members;
        _signals = signals;
        _typeAttributes = typeAttributes;
        HasFeatures = members.Length > 0 || signals.Length > 0 || typeAttributes.Length > 0;
    }

    /// <summary>Gets the inspected type.</summary>
    public Type Type { get; }

    /// <summary>Gets every member that carries at least one attribute.</summary>
    public IReadOnlyList<MemberPlan> Members => _members;

    /// <summary>Gets every nested delegate that carries at least one attribute.</summary>
    public IReadOnlyList<SignalPlan> Signals => _signals;

    /// <summary>Gets every attribute of the type itself.</summary>
    public IReadOnlyList<Attribute> TypeAttributes => _typeAttributes;

    /// <summary>
    /// Gets a value that is <see langword="true"/> when the type uses any attribute. When it is
    /// <see langword="false"/>, feature initialization returns after one cache lookup.
    /// </summary>
    public bool HasFeatures { get; }

    /// <summary>Gets the members that carry the requested attribute. The result is cached.</summary>
    /// <typeparam name="TAttribute">The attribute type that a feature defines.</typeparam>
    /// <returns>The matching members, in declaration order.</returns>
    public IReadOnlyList<MemberPlan> GetMembers<TAttribute>()
        where TAttribute : Attribute
    {
        return _memberFilters.GetOrAdd(typeof(TAttribute), static (attributeType, members) => FilterMembers(members, attributeType), _members);
    }

    /// <summary>Gets the nested delegates that carry the requested attribute. The result is cached.</summary>
    /// <typeparam name="TAttribute">The attribute type that a feature defines.</typeparam>
    /// <returns>The matching delegates, in declaration order.</returns>
    public IReadOnlyList<SignalPlan> GetSignals<TAttribute>()
        where TAttribute : Attribute
    {
        return _signalFilters.GetOrAdd(typeof(TAttribute), static (attributeType, signals) => FilterSignals(signals, attributeType), _signals);
    }

    /// <summary>Gets the first attribute of the requested type that is applied to the type itself.</summary>
    /// <typeparam name="TAttribute">The attribute type to find.</typeparam>
    /// <returns>The attribute, or <see langword="null"/> when the type does not have it.</returns>
    public TAttribute? GetTypeAttribute<TAttribute>()
        where TAttribute : Attribute
    {
        foreach (Attribute attribute in _typeAttributes)
        {
            if (attribute is TAttribute match)
            {
                return match;
            }
        }

        return null;
    }

    private static MemberPlan[] FilterMembers(MemberPlan[] members, Type attributeType)
    {
        List<MemberPlan> result = new List<MemberPlan>();
        foreach (MemberPlan member in members)
        {
            if (member.HasAttribute(attributeType))
            {
                result.Add(member);
            }
        }

        return result.ToArray();
    }

    private static SignalPlan[] FilterSignals(SignalPlan[] signals, Type attributeType)
    {
        List<SignalPlan> result = new List<SignalPlan>();
        foreach (SignalPlan signal in signals)
        {
            if (signal.HasAttribute(attributeType))
            {
                result.Add(signal);
            }
        }

        return result.ToArray();
    }
}
