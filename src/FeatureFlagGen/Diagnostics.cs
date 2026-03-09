using Microsoft.CodeAnalysis;

namespace FeatureFlagGen;

/// <summary>
/// Diagnostic descriptors for the FeatureFlagGen source generator.
/// </summary>
internal static class Diagnostics
{
    public static readonly DiagnosticDescriptor NoFeatureManagementSection = new(
        id: "FFG001",
        title: "No FeatureManagement section found",
        messageFormat: "The file '{0}' does not contain a 'FeatureManagement' section",
        category: "FeatureFlagGen",
        defaultSeverity: DiagnosticSeverity.Warning,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor InvalidJson = new(
        id: "FFG002",
        title: "Invalid JSON in configuration file",
        messageFormat: "Failed to parse '{0}': {1}",
        category: "FeatureFlagGen",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);

    public static readonly DiagnosticDescriptor DuplicateFlagName = new(
        id: "FFG003",
        title: "Duplicate feature flag name",
        messageFormat: "The feature flag '{0}' is defined more than once",
        category: "FeatureFlagGen",
        defaultSeverity: DiagnosticSeverity.Error,
        isEnabledByDefault: true);
}
