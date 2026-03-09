namespace FeatureFlagGen.Tests;

public class FlagJsonParserTests
{
    [Fact]
    public void Parse_FlatFlags_ReturnsFlagDefinitions()
    {
        var json = """
        {
            "FeatureManagement": {
                "DarkMode": true,
                "NewCheckout": false
            }
        }
        """;

        var result = FlagJsonParser.Parse(json);

        Assert.NotNull(result);
        Assert.Equal(2, result!.FlatFlags.Count);
        Assert.Empty(result.Groups);
        Assert.Equal("DarkMode", result.FlatFlags[0].Name);
        Assert.Equal("NewCheckout", result.FlatFlags[1].Name);
        Assert.Null(result.FlatFlags[0].Group);
    }

    [Fact]
    public void Parse_GroupedFlags_ReturnsFlagGroups()
    {
        var json = """
        {
            "FeatureManagement": {
                "Ui": {
                    "DarkMode": true,
                    "SideBar": false
                }
            }
        }
        """;

        var result = FlagJsonParser.Parse(json);

        Assert.NotNull(result);
        Assert.Empty(result!.FlatFlags);
        Assert.Single(result.Groups);
        Assert.Equal("Ui", result.Groups[0].Name);
        Assert.Equal(2, result.Groups[0].Flags.Count);
        Assert.Equal("DarkMode", result.Groups[0].Flags[0].Name);
        Assert.Equal("Ui", result.Groups[0].Flags[0].Group);
    }

    [Fact]
    public void Parse_MixedFlatAndGrouped_ReturnsBoth()
    {
        var json = """
        {
            "FeatureManagement": {
                "DarkMode": true,
                "Ui": {
                    "SideBar": false
                }
            }
        }
        """;

        var result = FlagJsonParser.Parse(json);

        Assert.NotNull(result);
        Assert.Single(result!.FlatFlags);
        Assert.Single(result.Groups);
    }

    [Fact]
    public void Parse_FilterBasedFlag_TreatedAsFlatFlag()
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

        var result = FlagJsonParser.Parse(json);

        Assert.NotNull(result);
        Assert.Single(result!.FlatFlags);
        Assert.Equal("Beta", result.FlatFlags[0].Name);
        Assert.Empty(result.Groups);
    }

    [Fact]
    public void Parse_NoFeatureManagement_ReturnsNull()
    {
        var json = """
        {
            "Logging": {
                "LogLevel": { "Default": "Information" }
            }
        }
        """;

        var result = FlagJsonParser.Parse(json);

        Assert.Null(result);
    }

    [Fact]
    public void Parse_EmptyFeatureManagement_ReturnsEmptyResult()
    {
        var json = """
        {
            "FeatureManagement": {}
        }
        """;

        var result = FlagJsonParser.Parse(json);

        Assert.NotNull(result);
        Assert.True(result!.IsEmpty);
    }

    [Fact]
    public void Parse_InvalidJson_ThrowsJsonException()
    {
        var json = "{ invalid json }";

        Assert.ThrowsAny<System.Text.Json.JsonException>(() => FlagJsonParser.Parse(json));
    }

    [Fact]
    public void FlagDefinition_PropertyName_FollowsConvention()
    {
        var flag = new FlagDefinition("DarkMode");
        Assert.Equal("IsDarkModeEnabled", flag.PropertyName);
    }

    [Fact]
    public void FlagDefinition_FeatureKey_FlatFlag()
    {
        var flag = new FlagDefinition("DarkMode");
        Assert.Equal("DarkMode", flag.FeatureKey);
    }

    [Fact]
    public void FlagDefinition_FeatureKey_GroupedFlag()
    {
        var flag = new FlagDefinition("DarkMode", "Ui");
        Assert.Equal("Ui.DarkMode", flag.FeatureKey);
    }

    [Fact]
    public void Parse_DisabledForFilter_TreatedAsFlatFlag()
    {
        var json = """
        {
            "FeatureManagement": {
                "Maintenance": {
                    "DisabledFor": [
                        { "Name": "AlwaysOff" }
                    ]
                }
            }
        }
        """;

        var result = FlagJsonParser.Parse(json);

        Assert.NotNull(result);
        Assert.Single(result!.FlatFlags);
        Assert.Equal("Maintenance", result.FlatFlags[0].Name);
    }

    [Fact]
    public void Parse_GroupWithFilterBasedFlags_TreatedCorrectly()
    {
        var json = """
        {
            "FeatureManagement": {
                "Ui": {
                    "DarkMode": true,
                    "Beta": {
                        "EnabledFor": [{ "Name": "Percentage", "Parameters": { "Value": 50 } }]
                    }
                }
            }
        }
        """;

        var result = FlagJsonParser.Parse(json);

        Assert.NotNull(result);
        Assert.Empty(result!.FlatFlags);
        Assert.Single(result.Groups);
        Assert.Equal(2, result.Groups[0].Flags.Count);
    }

    [Theory]
    [InlineData("DarkMode", "IsDarkModeEnabled")]
    [InlineData("dark-mode", "IsDarkModeEnabled")]
    [InlineData("dark_mode", "IsDarkModeEnabled")]
    [InlineData("dark mode", "IsDarkModeEnabled")]
    [InlineData("123flag", "Is_123flagEnabled")]
    [InlineData("flag.name", "IsFlagNameEnabled")]
    public void FlagDefinition_PropertyName_SanitizesIdentifiers(string name, string expected)
    {
        var flag = new FlagDefinition(name);
        Assert.Equal(expected, flag.PropertyName);
    }

    [Fact]
    public void SanitizeIdentifier_EmptyString_ReturnsUnderscore()
    {
        Assert.Equal("_", FlagDefinition.SanitizeIdentifier(""));
    }
}
