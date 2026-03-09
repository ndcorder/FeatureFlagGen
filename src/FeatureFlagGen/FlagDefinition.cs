using System.Collections.Generic;

namespace FeatureFlagGen;

/// <summary>
/// Represents a single feature flag parsed from configuration.
/// </summary>
internal sealed class FlagDefinition
{
    public string Name { get; }
    public string? Group { get; }

    public FlagDefinition(string name, string? group = null)
    {
        Name = name;
        Group = group;
    }

    /// <summary>
    /// The property name used in generated code (e.g., "Is{Name}Enabled").
    /// </summary>
    public string PropertyName => $"Is{Name}Enabled";

    /// <summary>
    /// The original string key used with IFeatureManager.
    /// For grouped flags this is "Group.Name", for flat flags just "Name".
    /// </summary>
    public string FeatureKey => Group is not null ? $"{Group}.{Name}" : Name;
}

/// <summary>
/// Represents a group of feature flags parsed from nested JSON.
/// </summary>
internal sealed class FlagGroup
{
    public string Name { get; }
    public List<FlagDefinition> Flags { get; }

    public FlagGroup(string name, List<FlagDefinition> flags)
    {
        Name = name;
        Flags = flags;
    }
}

/// <summary>
/// The complete result of parsing feature flag configuration.
/// </summary>
internal sealed class FlagParseResult
{
    public List<FlagDefinition> FlatFlags { get; }
    public List<FlagGroup> Groups { get; }

    public FlagParseResult(List<FlagDefinition> flatFlags, List<FlagGroup> groups)
    {
        FlatFlags = flatFlags;
        Groups = groups;
    }

    public bool IsEmpty => FlatFlags.Count == 0 && Groups.Count == 0;
}
