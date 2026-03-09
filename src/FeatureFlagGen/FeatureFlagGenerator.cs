using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text.Json;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace FeatureFlagGen;

/// <summary>
/// Incremental source generator that produces strongly-typed feature flag code
/// from appsettings.json or flags.json configuration files.
/// </summary>
[Generator]
public sealed class FeatureFlagGenerator : IIncrementalGenerator
{
    private static readonly string[] ConfigFileNames = { "appsettings.json", "flags.json" };

    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Find additional files that match our config file patterns
        var configFiles = context.AdditionalTextsProvider
            .Where(static file => IsFeatureFlagConfigFile(file.Path));

        // Parse each config file into a flag model
        var flagModels = configFiles.Select(static (file, ct) => ParseConfigFile(file, ct));

        // Generate source code
        context.RegisterSourceOutput(flagModels, static (ctx, result) =>
        {
            if (result.Diagnostics.Length > 0)
            {
                foreach (var diagnostic in result.Diagnostics)
                {
                    ctx.ReportDiagnostic(diagnostic);
                }
            }

            if (result.ParseResult is null || result.ParseResult.IsEmpty)
                return;

            var parseResult = result.ParseResult;

            // Validate for duplicates
            var duplicates = FindDuplicateFlags(parseResult);
            foreach (var dup in duplicates)
            {
                ctx.ReportDiagnostic(Diagnostic.Create(
                    Diagnostics.DuplicateFlagName,
                    Location.None,
                    dup));
            }

            if (duplicates.Count > 0)
                return;

            // Emit all generated source files
            ctx.AddSource("IFeatureFlags.g.cs",
                SourceText.From(CodeEmitter.EmitInterface(parseResult), System.Text.Encoding.UTF8));

            ctx.AddSource("FeatureFlags.g.cs",
                SourceText.From(CodeEmitter.EmitImplementation(parseResult), System.Text.Encoding.UTF8));

            ctx.AddSource("FeatureFlagExtensions.g.cs",
                SourceText.From(CodeEmitter.EmitExtensions(parseResult), System.Text.Encoding.UTF8));

            ctx.AddSource("FeatureFlagServiceCollectionExtensions.g.cs",
                SourceText.From(CodeEmitter.EmitDiRegistration(), System.Text.Encoding.UTF8));

            ctx.AddSource("FeatureFlagNames.g.cs",
                SourceText.From(CodeEmitter.EmitConstants(parseResult), System.Text.Encoding.UTF8));
        });
    }

    private static bool IsFeatureFlagConfigFile(string path)
    {
        var fileName = System.IO.Path.GetFileName(path);
        foreach (var name in ConfigFileNames)
        {
            if (fileName.Equals(name, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        // Also match appsettings.*.json (e.g., appsettings.Development.json)
        if (fileName.StartsWith("appsettings.", StringComparison.OrdinalIgnoreCase) &&
            fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }

    private static GeneratorResult ParseConfigFile(AdditionalText file, CancellationToken ct)
    {
        var text = file.GetText(ct);
        if (text is null)
            return GeneratorResult.Empty;

        var json = text.ToString();
        var fileName = System.IO.Path.GetFileName(file.Path);

        try
        {
            var parseResult = FlagJsonParser.Parse(json);
            if (parseResult is null)
            {
                return new GeneratorResult(
                    null,
                    ImmutableArray.Create(
                        Diagnostic.Create(Diagnostics.NoFeatureManagementSection, Location.None, fileName)));
            }

            return new GeneratorResult(parseResult, ImmutableArray<Diagnostic>.Empty);
        }
        catch (JsonException ex)
        {
            return new GeneratorResult(
                null,
                ImmutableArray.Create(
                    Diagnostic.Create(Diagnostics.InvalidJson, Location.None, fileName, ex.Message)));
        }
    }

    private static List<string> FindDuplicateFlags(FlagParseResult result)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var duplicates = new List<string>();

        foreach (var flag in result.FlatFlags)
        {
            if (!seen.Add(flag.PropertyName))
                duplicates.Add(flag.Name);
        }

        foreach (var group in result.Groups)
        {
            foreach (var flag in group.Flags)
            {
                var key = $"{group.Name}.{flag.PropertyName}";
                if (!seen.Add(key))
                    duplicates.Add($"{group.Name}.{flag.Name}");
            }
        }

        return duplicates;
    }

    private sealed class GeneratorResult
    {
        public FlagParseResult? ParseResult { get; }
        public ImmutableArray<Diagnostic> Diagnostics { get; }

        public GeneratorResult(FlagParseResult? parseResult, ImmutableArray<Diagnostic> diagnostics)
        {
            ParseResult = parseResult;
            Diagnostics = diagnostics;
        }

        public static GeneratorResult Empty { get; } =
            new(null, ImmutableArray<Diagnostic>.Empty);
    }
}
