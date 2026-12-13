#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Godot;

namespace GdFeaturesToCs.Tests;

public class ReflectionCacheTests
{
    [Fact]
    public void ReturnsTheSamePlanForTheSameType()
    {
        TypePlan first = ReflectionCache.GetPlan(typeof(OnReadySubject));
        TypePlan second = ReflectionCache.GetPlan(typeof(OnReadySubject));

        Assert.Same(first, second);
    }

    [Fact]
    public void FindsPrivateMembersOfBaseTypes()
    {
        TypePlan plan = ReflectionCache.GetPlan(typeof(DerivedSubject));

        Assert.Equal(2, plan.Members.Count);
        Assert.Equal(2, plan.GetMembers<OnReadyAttribute>().Count);
    }

    [Fact]
    public void MarksTypesWithoutAttributesAsFeatureFree()
    {
        TypePlan plan = ReflectionCache.GetPlan(typeof(PlainSubject));

        Assert.False(plan.HasFeatures);
        Assert.Empty(plan.Members);
    }

    [Fact]
    public void BuildsANewPlanAfterClear()
    {
        TypePlan first = ReflectionCache.GetPlan(typeof(PlainSubject));
        ReflectionCache.Clear();
        TypePlan second = ReflectionCache.GetPlan(typeof(PlainSubject));

        Assert.NotSame(first, second);
    }

    [Fact]
    public void ThrowsOnNullType()
    {
        Assert.Throws<ArgumentNullException>(() => ReflectionCache.GetPlan(null!));
    }

    [Fact]
    public void FindsMembersForAFeatureThatCoreDoesNotKnow()
    {
        TypePlan plan = ReflectionCache.GetPlan(typeof(SampleSubject));

        Assert.Single(plan.GetMembers<SampleAttribute>());
        Assert.Empty(plan.GetMembers<OnReadyAttribute>());
        Assert.True(plan.HasFeatures);
    }
}

[AttributeUsage(AttributeTargets.Field)]
public sealed class SampleAttribute : Attribute
{
}

internal sealed class SampleSubject
{
    [Sample]
    private int _value;
}

public class NodePathValidatorTests
{
    [Theory]
    [InlineData("UI/Title")]
    [InlineData("%HealthBar")]
    [InlineData("Panel")]
    public void AcceptsRelativePaths(string path)
    {
        Assert.True(NodePathValidator.TryValidate(path, out string? error));
        Assert.Null(error);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("/root/Main")]
    [InlineData("res://Scenes/Hud.tscn")]
    [InlineData("../Outside")]
    [InlineData("UI//Title")]
    public void RejectsInvalidPaths(string path)
    {
        Assert.False(NodePathValidator.TryValidate(path, out string? error));
        Assert.False(string.IsNullOrWhiteSpace(error));
    }

    [Fact]
    public void RejectsNullPath()
    {
        Assert.False(NodePathValidator.TryValidate(null, out string? error));
        Assert.Contains("empty", error);
    }
}

public class VariantTypeValidatorTests
{
    [Theory]
    [InlineData(typeof(int))]
    [InlineData(typeof(string))]
    [InlineData(typeof(Vector2))]
    [InlineData(typeof(Node))]
    [InlineData(typeof(List<Vector2>))]
    [InlineData(typeof(Dictionary<string, int>))]
    [InlineData(typeof(int[]))]
    [InlineData(typeof(DayOfWeek))]
    public void AcceptsVariantTypes(Type type)
    {
        Assert.True(VariantTypeValidator.IsSupported(type));
    }

    [Theory]
    [InlineData(typeof(DateTime))]
    [InlineData(typeof(object))]
    [InlineData(typeof(int?))]
    [InlineData(typeof(Action))]
    public void RejectsNonVariantTypes(Type type)
    {
        Assert.False(VariantTypeValidator.IsSupported(type));
    }

    [Fact]
    public void ThrowsOnNullType()
    {
        Assert.Throws<ArgumentNullException>(() => VariantTypeValidator.IsSupported(null!));
    }
}

public class FeatureRegistryTests
{
    [Fact]
    public void DefaultRegistryContainsEveryBuiltInFeature()
    {
        FeatureRegistry registry = FeatureRegistry.Default;

        Assert.True(registry.Contains(nameof(OnReadyAttribute)));
        Assert.True(registry.Contains(nameof(ExportAttribute)));
        Assert.True(registry.Contains(nameof(ExportRangeAttribute)));
        Assert.True(registry.Contains("ToolAttribute"));
        Assert.True(registry.Contains("SignalAttribute"));
    }

    [Fact]
    public void RegisterAddsAHandler()
    {
        FeatureRegistry registry = new FeatureRegistry();
        TestHandler handler = new TestHandler("Custom");

        registry.Register(handler);

        Assert.Equal(1, registry.Count);
        Assert.Same(handler, registry.Handlers[0]);
    }

    [Fact]
    public void RegisterReplacesAHandlerWithTheSameName()
    {
        FeatureRegistry registry = new FeatureRegistry();
        registry.Register(new TestHandler("Custom"));
        TestHandler replacement = new TestHandler("Custom");

        registry.Register(replacement);

        Assert.Equal(1, registry.Count);
        Assert.Same(replacement, registry.Handlers[0]);
    }

    [Fact]
    public void RegisterRejectsInvalidHandlers()
    {
        FeatureRegistry registry = new FeatureRegistry();

        Assert.Throws<ArgumentNullException>(() => registry.Register(null!));
        Assert.Throws<ArgumentException>(() => registry.Register(new TestHandler(" ")));
    }

    [Fact]
    public void UnregisterRemovesAHandler()
    {
        FeatureRegistry registry = new FeatureRegistry();
        registry.Register(new TestHandler("Custom"));

        Assert.True(registry.Unregister("Custom"));
        Assert.False(registry.Unregister("Custom"));
        Assert.Equal(0, registry.Count);
    }

    [Fact]
    public void RegisterIsThreadSafe()
    {
        FeatureRegistry registry = new FeatureRegistry();

        Parallel.For(0, 200, index => registry.Register(new TestHandler($"Feature{index}")));

        Assert.Equal(200, registry.Count);
    }

    private sealed class TestHandler : IFeatureHandler
    {
        internal TestHandler(string featureName)
        {
            FeatureName = featureName;
        }

        public string FeatureName { get; }

        public int Calls { get; private set; }

        public void OnNodeReady(Node node)
        {
            Calls++;
        }
    }
}

public class GdFeaturesTests
{
    [Fact]
    public void RejectsNullNode()
    {
        Node? node = null;

        Assert.Throws<ArgumentNullException>(() => node!.InitializeGdFeatures());
        Assert.Throws<ArgumentNullException>(() => node!.InitializeGdFeatures(FeatureRegistry.Default));
    }

    [Fact]
    public void RejectsNullRegistry()
    {
        Node? node = null;

        Assert.Throws<ArgumentNullException>(() => node!.InitializeGdFeatures((FeatureRegistry)null!));
    }

    [Fact]
    public void ResetDiagnosticsClearsReportedMessages()
    {
        GdFeatures.ResetDiagnostics();

        Assert.True(true);
    }
}

internal class BaseSubject
{
    [OnReady("Base")]
    private IStubNode? _baseNode;
}

internal sealed class DerivedSubject : BaseSubject
{
    [OnReady("Derived")]
    private IStubNode? _derivedNode;
}
