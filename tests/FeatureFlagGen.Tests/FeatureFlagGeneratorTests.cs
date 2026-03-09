using Microsoft.CodeAnalysis;

namespace FeatureFlagGen.Tests;

public class FeatureFlagGeneratorTests
{
    private const string SimpleConfig = """
    {
        "FeatureManagement": {
            "DarkMode": true,
            "NewCheckout": false
        }
    }
    """;

    private const string GroupedConfig = """
    {
        "FeatureManagement": {
            "Ui": {
                "DarkMode": true,
                "SideBar": false
            }
        }
    }
    """;

    private const string MixedConfig = """
    {
        "FeatureManagement": {
            "DarkMode": true,
            "Ui": {
                "SideBar": false
            }
        }
    }
    """;

    [Fact]
    public void Generator_SimpleConfig_GeneratesAllFiles()
    {
        var sources = TestHelper.GetGeneratedSources(("appsettings.json", SimpleConfig));

        Assert.Equal(5, sources.Count);
        Assert.True(sources.ContainsKey("IFeatureFlags.g.cs"));
        Assert.True(sources.ContainsKey("FeatureFlags.g.cs"));
        Assert.True(sources.ContainsKey("FeatureFlagExtensions.g.cs"));
        Assert.True(sources.ContainsKey("FeatureFlagServiceCollectionExtensions.g.cs"));
        Assert.True(sources.ContainsKey("FeatureFlagNames.g.cs"));
    }

    [Fact]
    public void Generator_SimpleConfig_InterfaceHasCorrectProperties()
    {
        var sources = TestHelper.GetGeneratedSources(("appsettings.json", SimpleConfig));
        var iface = sources["IFeatureFlags.g.cs"];

        Assert.Contains("bool IsDarkModeEnabled { get; }", iface);
        Assert.Contains("bool IsNewCheckoutEnabled { get; }", iface);
    }

    [Fact]
    public void Generator_GroupedConfig_GeneratesGroupInterfaces()
    {
        var sources = TestHelper.GetGeneratedSources(("appsettings.json", GroupedConfig));
        var iface = sources["IFeatureFlags.g.cs"];

        Assert.Contains("IUiFlags Ui { get; }", iface);
        Assert.Contains("public interface IUiFlags", iface);
    }

    [Fact]
    public void Generator_NoFeatureManagement_ReportsWarning()
    {
        var diagnostics = TestHelper.GetDiagnostics(("appsettings.json", """{ "Logging": {} }"""));

        var warning = Assert.Single(diagnostics);
        Assert.Equal("FFG001", warning.Id);
        Assert.Equal(DiagnosticSeverity.Warning, warning.Severity);
    }

    [Fact]
    public void Generator_InvalidJson_ReportsError()
    {
        var diagnostics = TestHelper.GetDiagnostics(("appsettings.json", "not json"));

        var error = Assert.Single(diagnostics);
        Assert.Equal("FFG002", error.Id);
        Assert.Equal(DiagnosticSeverity.Error, error.Severity);
    }

    [Fact]
    public void Generator_NonMatchingFile_ProducesNoOutput()
    {
        var sources = TestHelper.GetGeneratedSources(("other.json", SimpleConfig));
        Assert.Empty(sources);
    }

    [Fact]
    public void Generator_FlagsJson_IsRecognized()
    {
        var sources = TestHelper.GetGeneratedSources(("flags.json", SimpleConfig));
        Assert.Equal(5, sources.Count);
    }

    [Fact]
    public void Generator_AppSettingsDevelopment_IsRecognized()
    {
        var sources = TestHelper.GetGeneratedSources(("appsettings.Development.json", SimpleConfig));
        Assert.Equal(5, sources.Count);
    }

    [Fact]
    public void Generator_EmptyFeatureManagement_ProducesNoOutput()
    {
        var sources = TestHelper.GetGeneratedSources(("appsettings.json", """{ "FeatureManagement": {} }"""));
        Assert.Empty(sources);
    }

    [Fact]
    public void Generator_MixedConfig_GeneratesBothFlatAndGrouped()
    {
        var sources = TestHelper.GetGeneratedSources(("appsettings.json", MixedConfig));
        var iface = sources["IFeatureFlags.g.cs"];

        Assert.Contains("bool IsDarkModeEnabled { get; }", iface);
        Assert.Contains("IUiFlags Ui { get; }", iface);
    }

    [Fact]
    public void Generator_ImplementationWrapsFeatureManager()
    {
        var sources = TestHelper.GetGeneratedSources(("appsettings.json", SimpleConfig));
        var impl = sources["FeatureFlags.g.cs"];

        Assert.Contains("IFeatureManager _featureManager", impl);
        Assert.Contains("IsEnabledAsync(\"DarkMode\")", impl);
    }

    [Fact]
    public void Generator_ExtensionsUseCorrectKeys()
    {
        var sources = TestHelper.GetGeneratedSources(("appsettings.json", GroupedConfig));
        var ext = sources["FeatureFlagExtensions.g.cs"];

        Assert.Contains("IsEnabledAsync(\"Ui.DarkMode\")", ext);
        Assert.Contains("IsEnabledAsync(\"Ui.SideBar\")", ext);
    }

    [Fact]
    public void Generator_50Flags_GeneratesCorrectly()
    {
        var flags = string.Join(",\n",
            Enumerable.Range(1, 50).Select(i => $"\"Flag{i}\": true"));
        var json = $$"""
        {
            "FeatureManagement": {
                {{flags}}
            }
        }
        """;

        var sources = TestHelper.GetGeneratedSources(("appsettings.json", json));
        var iface = sources["IFeatureFlags.g.cs"];

        for (int i = 1; i <= 50; i++)
        {
            Assert.Contains($"bool IsFlag{i}Enabled {{ get; }}", iface);
        }
    }

    [Fact]
    public void Generator_FilterBasedFlag_TreatedAsFlatFlag()
    {
        var json = """
        {
            "FeatureManagement": {
                "Beta": {
                    "EnabledFor": [
                        { "Name": "Percentage", "Parameters": { "Value": 50 } }
                    ]
                }
            }
        }
        """;

        var sources = TestHelper.GetGeneratedSources(("appsettings.json", json));
        var iface = sources["IFeatureFlags.g.cs"];

        Assert.Contains("bool IsBetaEnabled { get; }", iface);
    }

    [Fact]
    public void Generator_DiRegistration_RegistersScoped()
    {
        var sources = TestHelper.GetGeneratedSources(("appsettings.json", SimpleConfig));
        var di = sources["FeatureFlagServiceCollectionExtensions.g.cs"];

        Assert.Contains("AddFeatureFlags", di);
        Assert.Contains("AddScoped<IFeatureFlags, FeatureFlags>", di);
    }

    [Fact]
    public void Generator_Constants_ContainFlagNames()
    {
        var sources = TestHelper.GetGeneratedSources(("appsettings.json", SimpleConfig));
        var constants = sources["FeatureFlagNames.g.cs"];

        Assert.Contains("public const string DarkMode = \"DarkMode\"", constants);
        Assert.Contains("public const string NewCheckout = \"NewCheckout\"", constants);
    }

    [Fact]
    public void Generator_MultipleConfigFiles_DoesNotCrash()
    {
        var config1 = """{ "FeatureManagement": { "FlagA": true } }""";
        var config2 = """{ "FeatureManagement": { "FlagB": true } }""";

        var sources = TestHelper.GetGeneratedSources(
            ("appsettings.json", config1),
            ("appsettings.Development.json", config2));

        Assert.Equal(5, sources.Count);
        var iface = sources["IFeatureFlags.g.cs"];
        Assert.Contains("IsFlagAEnabled", iface);
        Assert.Contains("IsFlagBEnabled", iface);
    }

    [Fact]
    public void Generator_MultipleConfigFiles_DuplicateFlag_ReportsDiagnostic()
    {
        var config1 = """{ "FeatureManagement": { "DarkMode": true } }""";
        var config2 = """{ "FeatureManagement": { "DarkMode": false } }""";

        var diagnostics = TestHelper.GetDiagnostics(
            ("appsettings.json", config1),
            ("appsettings.Development.json", config2));

        Assert.Contains(diagnostics, d => d.Id == "FFG003");
    }

    [Fact]
    public void Generator_HyphenatedFlagName_GeneratesValidIdentifier()
    {
        var json = """{ "FeatureManagement": { "dark-mode": true } }""";

        var sources = TestHelper.GetGeneratedSources(("appsettings.json", json));
        var iface = sources["IFeatureFlags.g.cs"];

        Assert.Contains("bool IsDarkModeEnabled { get; }", iface);
    }

    [Fact]
    public void Generator_GroupProperty_IsCached()
    {
        var sources = TestHelper.GetGeneratedSources(("appsettings.json", GroupedConfig));
        var impl = sources["FeatureFlags.g.cs"];

        Assert.Contains("??=", impl);
    }
}
