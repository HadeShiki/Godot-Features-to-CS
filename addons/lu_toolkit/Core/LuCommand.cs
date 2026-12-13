#if TOOLS
#nullable enable
using System;

namespace LuToolkit.Core;

public sealed class LuCommand
{
    public string Title { get; }

    public string Category { get; }

    public string Keywords { get; }

    public Action Execute { get; }

    public string DisplayName => Category.Length == 0 ? Title : $"{Category} > {Title}";

    public LuCommand(string title, string category, Action execute, string keywords = "")
    {
        Title = title;
        Category = category;
        Execute = execute;
        Keywords = keywords;
    }
}
#endif
