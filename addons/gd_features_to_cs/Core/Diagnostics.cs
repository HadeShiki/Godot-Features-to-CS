#nullable enable
using System.Collections.Concurrent;

namespace GdFeaturesToCs;

/// <summary>
/// Sends feature diagnostics to the Godot log once per unique message, so a bad path on 100 nodes
/// does not print 100 times.
/// </summary>
internal static class Diagnostics
{
    private const string Prefix = "[GdFeaturesToCs] ";

    private static readonly ConcurrentDictionary<string, byte> ReportedErrors = new ConcurrentDictionary<string, byte>();
    private static readonly ConcurrentDictionary<string, byte> ReportedWarnings = new ConcurrentDictionary<string, byte>();

    internal static void Error(string message)
    {
        string line = Prefix + message;
        if (ReportedErrors.TryAdd(line, 0))
        {
            Godot.GD.PushError(line);
        }
    }

    internal static void Warning(string message)
    {
        string line = Prefix + message;
        if (ReportedWarnings.TryAdd(line, 0))
        {
            Godot.GD.PushWarning(line);
        }
    }

    internal static void Reset()
    {
        ReportedErrors.Clear();
        ReportedWarnings.Clear();
    }
}
