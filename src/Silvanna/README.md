# Silvanna Metapackage

This is the main Silvanna package that includes all components:

- **Silvanna.Core** - Core benchmarking engine
- **Silvanna.Reporting** - Reporting modules (Console, HTML, JSON, CSV, Markdown)
- **Silvanna.Diagnostics** - Diagnostic tools (Memory, JIT, Hardware Counters, Threading)
- **Silvanna.Cloud** - Cloud dashboard integration

## Installation

```bash
dotnet add package Silvanna
```

This will automatically include all Silvanna components in your project.

## Individual Packages

If you only need specific components, you can install them individually:

```bash
# Core only (minimal installation)
dotnet add package Silvanna.Core

# Add reporting capabilities
dotnet add package Silvanna.Reporting

# Add diagnostic tools
dotnet add package Silvanna.Diagnostics

# Add cloud integration
dotnet add package Silvanna.Cloud
```
