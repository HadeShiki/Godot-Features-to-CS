#if TOOLS
#nullable enable
using System;

namespace LuToolkit.Core;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class LuButtonAttribute : Attribute
{
    public string Label { get; }

    public LuButtonAttribute(string label = "")
    {
        Label = label;
    }
}
#endif
