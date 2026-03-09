using System.Collections.Generic;
using System.Text;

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
    /// Sanitized to be a valid C# identifier.
    /// </summary>
    public string PropertyName => $"Is{SanitizeIdentifier(Name)}Enabled";

    /// <summary>
    /// The original string key used with IFeatureManager.
    /// For grouped flags this is "Group.Name", for flat flags just "Name".
    /// </summary>
    public string FeatureKey => Group is not null ? $"{Group}.{Name}" : Name;

    /// <summary>
    /// Sanitizes a string to be a valid C# identifier part.
    /// Converts "dark-mode" → "DarkMode", "new checkout" → "NewCheckout",
    /// strips invalid characters, and ensures PascalCase.
    /// </summary>
    internal static string SanitizeIdentifier(string name)
    {
        if (string.IsNullOrEmpty(name))
            return "_";

        var sb = new StringBuilder(name.Length);
        bool capitalizeNext = true;

        for (int i = 0; i < name.Length; i++)
        {
            var c = name[i];

            if (c == '-' || c == '_' || c == ' ' || c == '.')
            {
                // Separator: skip character but capitalize the next one
                capitalizeNext = true;
                continue;
            }

            if (sb.Length == 0 && char.IsDigit(c))
            {
                // Leading digit: prefix with underscore
                sb.Append('_');
            }

            if (!char.IsLetterOrDigit(c))
                continue;

            if (capitalizeNext)
            {
                sb.Append(char.ToUpperInvariant(c));
                capitalizeNext = false;
            }
            else
            {
                sb.Append(c);
            }
        }

        return sb.Length == 0 ? "_" : sb.ToString();
    }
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
