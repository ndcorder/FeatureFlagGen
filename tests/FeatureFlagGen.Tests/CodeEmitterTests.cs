namespace FeatureFlagGen.Tests;

public class CodeEmitterTests
{
    private static FlagParseResult CreateSimpleResult()
    {
        return new FlagParseResult(
            new List<FlagDefinition>
            {
                new("DarkMode"),
                new("NewCheckout")
            },
            new List<FlagGroup>());
    }

    private static FlagParseResult CreateGroupedResult()
    {
        return new FlagParseResult(
            new List<FlagDefinition>(),
            new List<FlagGroup>
            {
                new("Ui", new List<FlagDefinition>
                {
                    new("DarkMode", "Ui"),
                    new("SideBar", "Ui")
                })
            });
    }

    private static FlagParseResult CreateMixedResult()
    {
        return new FlagParseResult(
            new List<FlagDefinition> { new("GlobalFlag") },
            new List<FlagGroup>
            {
                new("Ui", new List<FlagDefinition>
                {
                    new("DarkMode", "Ui")
                })
            });
    }

    [Fact]
    public void EmitInterface_FlatFlags_GeneratesProperties()
    {
        var result = CreateSimpleResult();
        var source = CodeEmitter.EmitInterface(result);

        Assert.Contains("public interface IFeatureFlags", source);
        Assert.Contains("bool IsDarkModeEnabled { get; }", source);
        Assert.Contains("bool IsNewCheckoutEnabled { get; }", source);
    }

    [Fact]
    public void EmitInterface_GroupedFlags_GeneratesNestedInterface()
    {
        var result = CreateGroupedResult();
        var source = CodeEmitter.EmitInterface(result);

        Assert.Contains("public interface IFeatureFlags", source);
        Assert.Contains("IUiFlags Ui { get; }", source);
        Assert.Contains("public interface IUiFlags", source);
        Assert.Contains("bool IsDarkModeEnabled { get; }", source);
        Assert.Contains("bool IsSideBarEnabled { get; }", source);
    }

    [Fact]
    public void EmitImplementation_FlatFlags_GeneratesClass()
    {
        var result = CreateSimpleResult();
        var source = CodeEmitter.EmitImplementation(result);

        Assert.Contains("public sealed class FeatureFlags : IFeatureFlags", source);
        Assert.Contains("IFeatureManager _featureManager", source);
        Assert.Contains("IsDarkModeEnabled => _featureManager.IsEnabledAsync(\"DarkMode\")", source);
        Assert.Contains("IsNewCheckoutEnabled => _featureManager.IsEnabledAsync(\"NewCheckout\")", source);
    }

    [Fact]
    public void EmitImplementation_GroupedFlags_GeneratesGroupImpl()
    {
        var result = CreateGroupedResult();
        var source = CodeEmitter.EmitImplementation(result);

        Assert.Contains("internal sealed class UiFlagsImpl : IUiFlags", source);
        Assert.Contains("IsEnabledAsync(\"Ui.DarkMode\")", source);
        Assert.Contains("IsEnabledAsync(\"Ui.SideBar\")", source);
    }

    [Fact]
    public void EmitExtensions_GeneratesAsyncMethods()
    {
        var result = CreateSimpleResult();
        var source = CodeEmitter.EmitExtensions(result);

        Assert.Contains("public static class FeatureFlagExtensions", source);
        Assert.Contains("Task<bool> IsDarkModeEnabledAsync(this Microsoft.FeatureManagement.IFeatureManager featureManager)", source);
        Assert.Contains("=> featureManager.IsEnabledAsync(\"DarkMode\")", source);
    }

    [Fact]
    public void EmitExtensions_GroupedFlags_UsesFullKey()
    {
        var result = CreateGroupedResult();
        var source = CodeEmitter.EmitExtensions(result);

        Assert.Contains("IsEnabledAsync(\"Ui.DarkMode\")", source);
    }

    [Fact]
    public void EmitDiRegistration_GeneratesExtensionMethod()
    {
        var source = CodeEmitter.EmitDiRegistration();

        Assert.Contains("public static class FeatureFlagServiceCollectionExtensions", source);
        Assert.Contains("AddFeatureFlags(this Microsoft.Extensions.DependencyInjection.IServiceCollection services)", source);
        Assert.Contains("services.AddScoped<IFeatureFlags, FeatureFlags>()", source);
    }

    [Fact]
    public void EmitConstants_FlatFlags_GeneratesConstants()
    {
        var result = CreateSimpleResult();
        var source = CodeEmitter.EmitConstants(result);

        Assert.Contains("public static class FeatureFlagNames", source);
        Assert.Contains("public const string DarkMode = \"DarkMode\"", source);
        Assert.Contains("public const string NewCheckout = \"NewCheckout\"", source);
    }

    [Fact]
    public void EmitConstants_GroupedFlags_GeneratesNestedClass()
    {
        var result = CreateGroupedResult();
        var source = CodeEmitter.EmitConstants(result);

        Assert.Contains("public static class Ui", source);
        Assert.Contains("public const string DarkMode = \"Ui.DarkMode\"", source);
    }

    [Fact]
    public void EmitInterface_MixedFlags_GeneratesBoth()
    {
        var result = CreateMixedResult();
        var source = CodeEmitter.EmitInterface(result);

        Assert.Contains("bool IsGlobalFlagEnabled { get; }", source);
        Assert.Contains("IUiFlags Ui { get; }", source);
    }

    [Fact]
    public void AllEmitters_IncludeAutoGeneratedComment()
    {
        var result = CreateSimpleResult();

        Assert.StartsWith("// <auto-generated/>", CodeEmitter.EmitInterface(result));
        Assert.StartsWith("// <auto-generated/>", CodeEmitter.EmitImplementation(result));
        Assert.StartsWith("// <auto-generated/>", CodeEmitter.EmitExtensions(result));
        Assert.StartsWith("// <auto-generated/>", CodeEmitter.EmitDiRegistration());
        Assert.StartsWith("// <auto-generated/>", CodeEmitter.EmitConstants(result));
    }

    [Fact]
    public void AllEmitters_IncludeNullableEnable()
    {
        var result = CreateSimpleResult();

        Assert.Contains("#nullable enable", CodeEmitter.EmitInterface(result));
        Assert.Contains("#nullable enable", CodeEmitter.EmitImplementation(result));
        Assert.Contains("#nullable enable", CodeEmitter.EmitExtensions(result));
        Assert.Contains("#nullable enable", CodeEmitter.EmitDiRegistration());
        Assert.Contains("#nullable enable", CodeEmitter.EmitConstants(result));
    }

    [Fact]
    public void AllEmitters_UseCorrectNamespace()
    {
        var result = CreateSimpleResult();

        Assert.Contains("namespace FeatureFlagGen.Generated;", CodeEmitter.EmitInterface(result));
        Assert.Contains("namespace FeatureFlagGen.Generated;", CodeEmitter.EmitImplementation(result));
        Assert.Contains("namespace FeatureFlagGen.Generated;", CodeEmitter.EmitExtensions(result));
        Assert.Contains("namespace FeatureFlagGen.Generated;", CodeEmitter.EmitDiRegistration());
        Assert.Contains("namespace FeatureFlagGen.Generated;", CodeEmitter.EmitConstants(result));
    }
}
