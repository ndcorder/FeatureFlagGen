# Changelog

All notable changes to FeatureFlagGen will be documented in this file.

## [1.0.0] — 2026-03-09

Initial release of FeatureFlagGen — a Roslyn source generator that turns your `appsettings.json` feature flags into strongly-typed C# code.

### New Features

- **Strongly-typed feature flag interface** — Generates an `IFeatureFlags` interface with `bool IsXxxEnabled` properties for every flag in your `FeatureManagement` config section. No more magic strings.

- **IFeatureManager extension methods** — Generates `IsXxxEnabledAsync()` extension methods on `IFeatureManager` for gradual migration from string-based code.

- **DI registration** — Generates an `AddFeatureFlags()` extension method on `IServiceCollection` that wires up the implementation as a scoped service.

- **Flag groups** — Nest flags in JSON and access them via grouped properties: `flags.Ui.IsDarkModeEnabled`.

- **String constants** — Generates a `FeatureFlagNames` class with `const string` fields for every flag name, useful for logging and diagnostics.

- **Multiple config file support** — Reads from `appsettings.json`, `appsettings.*.json`, and `flags.json`. Flags from multiple files are merged automatically.

- **Filter-based flag support** — Flags using `EnabledFor`/`DisabledFor` filter syntax are recognized and generate the same strongly-typed accessors.

- **Compile-time diagnostics**:
  - `FFG001` (warning): No `FeatureManagement` section found in config file
  - `FFG002` (error): Invalid JSON in configuration file
  - `FFG003` (error): Duplicate feature flag name detected

### Improvements

- **Safe identifier generation** — Flag names with hyphens, spaces, or leading digits are automatically sanitized into valid PascalCase C# identifiers (`"dark-mode"` → `IsDarkModeEnabled`).

- **Cached group accessors** — Group properties like `.Ui` are lazily cached to avoid repeated allocations.

- **Clean NuGet packaging** — Generator dependencies (`Microsoft.CodeAnalysis.CSharp`, `System.Text.Json`) are private and don't leak into consumer projects.
