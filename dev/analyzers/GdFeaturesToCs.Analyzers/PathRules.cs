using System;

namespace GdFeaturesToCs.Analyzers;

/// <summary>
/// Checks node paths with the same rules as <c>NodePathValidator</c> in the addon.
/// </summary>
internal static class PathRules
{
    /// <summary>Returns the reason why the path is invalid, or <see langword="null"/> when it is valid.</summary>
    internal static string? GetError(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "the path is empty, so use a relative path such as UI/Title";
        }

        if (path![0] == '/' || path.IndexOf("://", StringComparison.Ordinal) >= 0)
        {
            return "the path is absolute, so use a path relative to this node";
        }

        foreach (string segment in path.Split('/'))
        {
            if (segment.Length == 0)
            {
                return "the path has an empty segment, so remove the extra slash";
            }

            if (string.Equals(segment, "..", StringComparison.Ordinal))
            {
                return "the path goes up the tree, so use a path below this node";
            }
        }

        return null;
    }
}
