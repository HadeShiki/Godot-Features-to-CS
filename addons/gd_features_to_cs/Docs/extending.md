# Extending

A new feature is an attribute plus a handler. You do not change `Core/`.

## Step 1: create the feature folder

```text
addons/gd_features_to_cs/Features/MyFeature/
├── MyFeatureAttribute.cs
└── MyFeatureHandler.cs
```

## Step 2: write the attribute

```csharp
using System;

namespace GdFeaturesToCs;

/// <summary>
/// Marks a member with a tag that the demo feature logs.
/// </summary>
/// <example>
/// <code>
/// [MyFeature("boss")]
/// private int _health = 100;
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property, AllowMultiple = false, Inherited = true)]
public sealed class MyFeatureAttribute : Attribute
{
    public MyFeatureAttribute(string tag)
    {
        Tag = tag;
    }

    public string Tag { get; }
}
```

Use the namespace `GdFeaturesToCs` for attributes. Then a user needs one using only, and the attribute sits next to `[OnReady]` and `[ExportRange]`.

## Step 3: write the handler

```csharp
using System.Collections.Generic;

namespace GdFeaturesToCs.Features.MyFeature;

public sealed class MyFeatureHandler : FeatureHandler
{
    public override string FeatureName => nameof(MyFeatureAttribute);

    public override bool AppliesTo(TypePlan plan)
    {
        return plan is not null && plan.GetMembers<MyFeatureAttribute>().Count > 0;
    }

    protected override void OnApply(IFeatureTarget target)
    {
        TypePlan plan = target.Plan;
        IReadOnlyList<MemberPlan> members = plan.GetMembers<MyFeatureAttribute>();

        foreach (MemberPlan member in members)
        {
            MyFeatureAttribute attribute = member.GetAttribute<MyFeatureAttribute>()!;

            if (string.IsNullOrWhiteSpace(attribute.Tag))
            {
                Error(target, $"{Describe(plan, member)} has an empty tag. Set a tag, or remove [MyFeature].");
                continue;
            }

            Warning(target, $"{Describe(plan, member)} uses the tag \"{attribute.Tag}\".");
        }
    }
}
```

Notes:

- `FeatureHandler` is in `GdFeaturesToCs`. The child namespace sees it without a using.
- `AppliesTo` keeps the handler out of the loop for types that do not use the attribute.
- `Error` and `Warning` add the prefix `[MyFeatureAttribute]` and the addon name.
- `Describe` prints `Type.Member`, which makes the message easy to search.
- The handler must not throw for user mistakes.

## Step 4: register the handler

Open `Core/FeatureRegistration.cs` and add one line:

```csharp
registry.Register(new MyFeatureHandler());
```

Handlers run in registration order. Put a handler that writes values before a handler that reads them.

## Step 5: test the handler

Handlers take `IFeatureTarget`, so a test needs no Godot runtime. Add a small target:

```csharp
internal sealed class CapturingTarget : IFeatureTarget
{
    public CapturingTarget(object instance)
    {
        Instance = instance;
        Plan = ReflectionCache.GetPlan(instance.GetType());
    }

    public TypePlan Plan { get; }

    public object Instance { get; }

    public bool IsEditor => false;

    public List<string> Errors { get; } = new List<string>();

    public List<string> Warnings { get; } = new List<string>();

    public object? ResolveNode(string path) => null;

    public void ReportError(string message) => Errors.Add(message);

    public void ReportWarning(string message) => Warnings.Add(message);
}
```

Then cover one good case and one bad case:

```csharp
public class MyFeatureHandlerTests
{
    [Fact]
    public void WarnsAboutAnEmptyTag()
    {
        CapturingTarget target = new CapturingTarget(new EmptyTagSubject());

        new MyFeatureHandler().Apply(target);

        Assert.Single(target.Errors);
        Assert.Contains("empty tag", target.Errors[0]);
    }

    [Fact]
    public void AcceptsAValidTag()
    {
        CapturingTarget target = new CapturingTarget(new ValidTagSubject());

        new MyFeatureHandler().Apply(target);

        Assert.Empty(target.Errors);
    }
}

internal sealed class EmptyTagSubject
{
    [MyFeature(" ")]
    private int _health = 100;
}

internal sealed class ValidTagSubject
{
    [MyFeature("boss")]
    private int _health = 100;
}
```

Run the tests:

```bash
cd dev/tests
dotnet test
```

The test project compiles `../../addons/gd_features_to_cs/Core/**` and `../../addons/gd_features_to_cs/Features/**`, so a new file is picked up with no project change.

## Step 6: document the feature

Add one right to [attributes.md](attributes.md). Add a scene to `Demo/` when the feature changes what the user sees.

## Checklist

- [ ] Folder under `Features/`
- [ ] Attribute in namespace `GdFeaturesToCs` with XML docs and an example
- [ ] Handler derives from `FeatureHandler` and implements `OnApply`
- [ ] `AppliesTo` filters on the new attribute
- [ ] One line in `Core/FeatureRegistration.cs`
- [ ] One positive test and one negative test
- [ ] `dotnet build` with no warning
- [ ] Docs updated

## Related

- [Architecture](architecture.md)
- [Attributes](attributes.md)
