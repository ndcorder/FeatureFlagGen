using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace FeatureFlagGen.Tests;

/// <summary>
/// Helper methods for source generator testing.
/// </summary>
internal static class TestHelper
{
    /// <summary>
    /// Runs the FeatureFlagGenerator against the given additional files and returns the result.
    /// </summary>
    public static GeneratorDriverRunResult RunGenerator(params (string fileName, string content)[] additionalFiles)
    {
        var compilation = CSharpCompilation.Create(
            "TestAssembly",
            references: new[]
            {
                MetadataReference.CreateFromFile(typeof(object).Assembly.Location)
            },
            options: new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));

        var generator = new FeatureFlagGenerator();

        var additionalTexts = additionalFiles
            .Select(f => (AdditionalText)new InMemoryAdditionalText(f.fileName, f.content))
            .ToImmutableArray();

        GeneratorDriver driver = CSharpGeneratorDriver.Create(generator)
            .AddAdditionalTexts(additionalTexts);

        driver = driver.RunGeneratorsAndUpdateCompilation(compilation, out _, out _);
        return driver.GetRunResult();
    }

    /// <summary>
    /// Runs the generator and returns the generated source texts keyed by hint name.
    /// </summary>
    public static Dictionary<string, string> GetGeneratedSources(params (string fileName, string content)[] additionalFiles)
    {
        var result = RunGenerator(additionalFiles);
        return result.GeneratedTrees
            .ToDictionary(
                t => System.IO.Path.GetFileName(t.FilePath),
                t => t.GetText().ToString());
    }

    /// <summary>
    /// Runs the generator and returns diagnostics.
    /// </summary>
    public static ImmutableArray<Diagnostic> GetDiagnostics(params (string fileName, string content)[] additionalFiles)
    {
        var result = RunGenerator(additionalFiles);
        return result.Diagnostics;
    }
}

/// <summary>
/// In-memory implementation of AdditionalText for testing.
/// </summary>
internal sealed class InMemoryAdditionalText : AdditionalText
{
    private readonly Microsoft.CodeAnalysis.Text.SourceText _text;

    public override string Path { get; }

    public InMemoryAdditionalText(string path, string content)
    {
        Path = path;
        _text = Microsoft.CodeAnalysis.Text.SourceText.From(content, System.Text.Encoding.UTF8);
    }

    public override Microsoft.CodeAnalysis.Text.SourceText? GetText(System.Threading.CancellationToken cancellationToken = default)
        => _text;
}
