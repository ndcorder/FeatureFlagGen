using System;
using System.Collections.Generic;
using System.Text.Json;

namespace FeatureFlagGen;

/// <summary>
/// Parses feature flag definitions from JSON configuration.
/// </summary>
internal static class FlagJsonParser
{
    /// <summary>
    /// Parses the FeatureManagement section from a JSON string.
    /// Returns null if the section is not found.
    /// </summary>
    public static FlagParseResult? Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        if (!root.TryGetProperty("FeatureManagement", out var featureManagement))
            return null;

        return ParseFeatureManagementSection(featureManagement);
    }

    /// <summary>
    /// Parses a FeatureManagement JSON element into flag definitions.
    /// </summary>
    internal static FlagParseResult ParseFeatureManagementSection(JsonElement section)
    {
        var flatFlags = new List<FlagDefinition>();
        var groups = new List<FlagGroup>();

        foreach (var property in section.EnumerateObject())
        {
            var name = property.Name;
            var value = property.Value;

            switch (value.ValueKind)
            {
                case JsonValueKind.True:
                case JsonValueKind.False:
                    // Simple flag: "DarkMode": true
                    flatFlags.Add(new FlagDefinition(name));
                    break;

                case JsonValueKind.Object:
                    // Could be a filter-based flag or a group
                    if (IsFilterBasedFlag(value))
                    {
                        // Filter-style: "Flag": { "EnabledFor": [...] }
                        flatFlags.Add(new FlagDefinition(name));
                    }
                    else
                    {
                        // Group: "Ui": { "DarkMode": true, "SideBar": false }
                        var groupFlags = ParseGroup(name, value);
                        if (groupFlags.Count > 0)
                        {
                            groups.Add(new FlagGroup(name, groupFlags));
                        }
                    }
                    break;
            }
        }

        return new FlagParseResult(flatFlags, groups);
    }

    /// <summary>
    /// Determines if a JSON object represents a filter-based flag definition
    /// (e.g., { "EnabledFor": [...] }) rather than a flag group.
    /// </summary>
    private static bool IsFilterBasedFlag(JsonElement element)
    {
        foreach (var prop in element.EnumerateObject())
        {
            if (prop.Name.Equals("EnabledFor", StringComparison.OrdinalIgnoreCase) ||
                prop.Name.Equals("DisabledFor", StringComparison.OrdinalIgnoreCase) ||
                prop.Name.Equals("RequirementType", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Parses a group element into a list of flag definitions.
    /// </summary>
    private static List<FlagDefinition> ParseGroup(string groupName, JsonElement groupElement)
    {
        var flags = new List<FlagDefinition>();

        foreach (var property in groupElement.EnumerateObject())
        {
            switch (property.Value.ValueKind)
            {
                case JsonValueKind.True:
                case JsonValueKind.False:
                    flags.Add(new FlagDefinition(property.Name, groupName));
                    break;

                case JsonValueKind.Object:
                    if (IsFilterBasedFlag(property.Value))
                    {
                        flags.Add(new FlagDefinition(property.Name, groupName));
                    }
                    break;
            }
        }

        return flags;
    }
}
