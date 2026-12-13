#nullable enable
using System;
using System.Collections.Generic;

namespace GdFeaturesToCs;

/// <summary>
/// Thread-safe list of active feature handlers. Handlers run in registration order.
/// </summary>
/// <remarks>
/// Reads use a copy-on-write snapshot, so <see cref="GdFeatures.InitializeGdFeatures(Godot.Node)"/>
/// never locks. Register new features only during startup.
/// </remarks>
public sealed class FeatureRegistry
{
    private readonly object _gate = new();
    private readonly List<IFeatureHandler> _handlers = new();
    private IFeatureHandler[] _snapshot = Array.Empty<IFeatureHandler>();

    /// <summary>
    /// Gets the registry that <see cref="GdFeatures.InitializeGdFeatures(Godot.Node)"/> uses.
    /// It contains every built-in feature of this addon.
    /// </summary>
    public static FeatureRegistry Default { get; } = FeatureRegistration.CreateDefault();

    /// <summary>Gets an immutable snapshot of the registered handlers, in registration order.</summary>
    public IReadOnlyList<IFeatureHandler> Handlers => _snapshot;

    /// <summary>Gets the number of registered handlers.</summary>
    public int Count => _snapshot.Length;

    /// <summary>
    /// Registers a handler. A handler with the same <see cref="IFeatureHandler.FeatureName"/>
    /// is replaced, so calling this method twice is safe.
    /// </summary>
    /// <param name="handler">The handler to register.</param>
    /// <exception cref="ArgumentNullException"><paramref name="handler"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">The handler has an empty <see cref="IFeatureHandler.FeatureName"/>.</exception>
    public void Register(IFeatureHandler handler)
    {
        if (handler is null)
        {
            throw new ArgumentNullException(nameof(handler));
        }

        if (string.IsNullOrWhiteSpace(handler.FeatureName))
        {
            throw new ArgumentException("The handler must return a non-empty FeatureName.", nameof(handler));
        }

        lock (_gate)
        {
            _handlers.RemoveAll(existing => string.Equals(existing.FeatureName, handler.FeatureName, StringComparison.Ordinal));
            _handlers.Add(handler);
            _snapshot = _handlers.ToArray();
        }
    }

    /// <summary>Removes a handler by feature name.</summary>
    /// <param name="featureName">The name returned by <see cref="IFeatureHandler.FeatureName"/>.</param>
    /// <returns><see langword="true"/> when a handler was removed.</returns>
    public bool Unregister(string featureName)
    {
        if (string.IsNullOrWhiteSpace(featureName))
        {
            return false;
        }

        lock (_gate)
        {
            int removed = _handlers.RemoveAll(existing => string.Equals(existing.FeatureName, featureName, StringComparison.Ordinal));
            if (removed == 0)
            {
                return false;
            }

            _snapshot = _handlers.ToArray();
            return true;
        }
    }

    /// <summary>Checks whether a feature name is registered.</summary>
    /// <param name="featureName">The name returned by <see cref="IFeatureHandler.FeatureName"/>.</param>
    /// <returns><see langword="true"/> when the feature is registered.</returns>
    public bool Contains(string featureName)
    {
        return Array.Exists(_snapshot, handler => string.Equals(handler.FeatureName, featureName, StringComparison.Ordinal));
    }
}
