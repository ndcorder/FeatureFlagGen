# FeatureFlagGen — Implementation Plan

## Architecture Overview

```
appsettings.json / flags.json
        │
        ▼
┌──────────────────────┐
│  JSON Parser         │  Reads FeatureManagement section
│  (AdditionalFiles)   │  at compile time via System.Text.Json
└──────┬───────────────┘
       │ List<FlagDefinition>
       ▼
┌──────────────────────┐
│  Flag Model          │  FlagDefinition { Name, Group?, IsEnabled }
│                      │  Supports flat + nested (groups)
└──────┬───────────────┘
       │
       ▼
┌──────────────────────┐
│  Code Emitter        │  Generates C# source strings
│                      │  - IFeatureFlags interface
│                      │  - FeatureFlags implementation
│                      │  - IFeatureManager extensions
│                      │  - DI registration (AddFeatureFlags)
└──────┬───────────────┘
       │
       ▼
┌──────────────────────┐
│  Source Generator     │  IIncrementalGenerator entry point
│  (FeatureFlagGenerator)│  Wires parsing → model → emission
└──────────────────────┘
```

## Implementation Tasks (ordered)

### Task 1: Flag Model
- `FlagDefinition` record: Name, Group (nullable), Children (for nested)
- `FlagGroup` for nested flag grouping
- Pure data model, no dependencies

### Task 2: JSON Parser
- Parse `FeatureManagement` section from JSON
- Support flat flags: `"DarkMode": true`
- Support nested/grouped flags: `"Ui": { "DarkMode": true }`
- Support filter-style objects: `"Flag": { "EnabledFor": [...] }` (treat as flag)
- Return `List<FlagDefinition>`
- Use System.Text.Json (available in netstandard2.0 via the Roslyn host)

### Task 3: Code Emitter — Interface
- Generate `IFeatureFlags` with `bool IsXxxEnabled { get; }` for each flag
- For grouped flags, generate nested interfaces or properties
- PascalCase naming from flag names

### Task 4: Code Emitter — Implementation
- Generate `FeatureFlags` class implementing `IFeatureFlags`
- Constructor takes `IFeatureManager`
- Each property calls `_featureManager.IsEnabledAsync("FlagName").Result`
- String constants for flag names

### Task 5: Code Emitter — Extension Methods
- Generate `FeatureFlagExtensions` static class
- `IsXxxEnabledAsync(this IFeatureManager)` methods
- Returns `Task<bool>`

### Task 6: Code Emitter — DI Registration
- Generate `AddFeatureFlags(this IServiceCollection)` extension
- Registers `IFeatureFlags` → `FeatureFlags` as scoped

### Task 7: Source Generator Entry Point
- `IIncrementalGenerator` implementation
- Read AdditionalFiles matching `appsettings*.json` or `flags.json`
- Parse → Model → Emit
- Register source output

### Task 8: Diagnostics
- `FFG001`: No FeatureManagement section found (warning)
- `FFG002`: Invalid JSON in config file (error)
- `FFG003`: Duplicate flag name (error)

### Task 9: Tests
- JSON parser: flat flags, grouped flags, empty, invalid JSON
- Code emitter: verify generated source for each component
- Full generator: end-to-end with CSharpGeneratorDriver
- Diagnostics: verify correct diagnostics reported
- 50-flag stress test

## Key Decisions

1. **netstandard2.0 + LangVersion latest**: Required for source generators, but we can use modern C# syntax
2. **System.Text.Json via JsonDocument**: Available at compile time, no extra NuGet needed (ships with Roslyn host)
3. **Synchronous property wrappers**: `IFeatureFlags` uses sync bool properties wrapping async calls with `.Result` — this matches the spec's interface design
4. **Incremental generator**: Use `IncrementalGeneratorInitializationContext` for efficient rebuilds
5. **Flag groups via nested classes**: `Flags.Ui.IsDarkModeEnabled` pattern
