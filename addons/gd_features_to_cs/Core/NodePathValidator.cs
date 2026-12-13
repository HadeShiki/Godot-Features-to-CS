#nullable enable
using System;

namespace GdFeaturesToCs;

/// <summary>
/// Validates paths that <see cref="OnReadyAttribute"/> accepts.
/// </summary>
/// <remarks>
/// A path must be relative to the node that declares the field, like <c>UI/Title</c> or <c>%HealthBar</c>.
/// Absolute paths and <c>..</c> segments are rejected, because they make the script depend on scene position.
/// </remarks>
public static class NodePathValidator
{
    /// <summary>Validates a node path.</summary>
    /// <param name="path">The path to validate.</param>
    /// <param name="error">The reason why the path is invalid, or <see langword="null"/> when it is valid.</param>
    /// <returns><see langword="true"/> when the path is valid.</returns>
    /// <example>
    /// <code>
    /// if (!NodePathValidator.TryValidate(path, out string? error))
    /// {
    ///     GD.PushError(error);
    /// }
    /// </code>
    /// </example>
    public static bool TryValidate(string? path, out string? error)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            error = "The node path is empty. Pass a relative path such as \"UI/Title\".";
            return false;
        }

        if (path[0] == '/' || path.Contains("://", StringComparison.Ordinal))
        {
            error = $"The node path \"{path}\" is absolute. Use a path relative to this node, such as \"UI/Title\".";
            return false;
        }

        string[] segments = path.Split('/');
        foreach (string segment in segments)
        {
            if (segment.Length == 0)
            {
                error = $"The node path \"{path}\" has an empty segment (a double slash). Remove the extra '/'.";
                return false;
            }

            if (string.Equals(segment, "..", StringComparison.Ordinal))
            {
                error = $"The node path \"{path}\" goes up the tree. Use a path below this node instead.";
                return false;
            }
        }

        error = null;
        return true;
    }
}
