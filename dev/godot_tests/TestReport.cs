#nullable enable
using System;
using Godot;

namespace GdFeaturesGodotTests;

/// <summary>
/// Collects the results of one engine test run and turns them into an exit code.
/// </summary>
internal static class TestReport
{
    private static int _passed;
    private static int _failed;

    internal static void Start(string suite)
    {
        GD.Print($"[GodotTests] START {suite}");
    }

    internal static void Check(string name, bool condition, string? detail = null)
    {
        if (condition)
        {
            _passed++;
            GD.Print($"[GodotTests] PASS {name}");
            return;
        }

        _failed++;
        string suffix = detail is null ? string.Empty : $": {detail}";
        GD.Print($"[GodotTests] FAIL {name}{suffix}");
    }

    internal static void Finish(SceneTree tree)
    {
        GD.Print($"[GodotTests] RESULT passed={_passed} failed={_failed}");
        tree.Quit(_failed == 0 ? 0 : 1);
    }
}
