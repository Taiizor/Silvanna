# Changelog

All notable changes to Silvanna will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- Cloud dashboard integration for real-time monitoring
- WebSocket support for live benchmark streaming
- Hardware counter diagnostics via ETW
- Multi-targeting support (.NET 8.0, .NET 6.0, .NET Standard 2.1, .NET Framework 4.7.2)

### Changed
- Improved statistical analysis accuracy
- Enhanced memory allocation tracking

### Fixed
- Multi-targeting compatibility issues resolved
- KeyValuePair deconstruction for .NET Framework 4.7.2

## [1.0.0] - 2024-10-31

### Added
- **Core Features**
  - High-precision benchmark execution engine
  - Process isolation for accurate measurements
  - Nanosecond timing accuracy
  - Statistical analysis with mean, median, standard deviation
  - Warmup and iteration configuration
  
- **Diagnostics**
  - Memory allocation tracking
  - GC pressure monitoring
  - JIT compilation analysis
  - Threading diagnostics
  - Hardware counter support (Windows ETW, Linux perf)
  
- **Reporting**
  - Console reporter with colored output
  - HTML reporter with interactive charts
  - Markdown reporter for documentation
  - JSON reporter for automation
  - CSV reporter for data analysis
  
- **Analysis**
  - Baseline management and comparison
  - Regression detection with statistical significance
  - Outlier detection (IQR, Modified Z-Score, Grubbs' test)
  - Performance trend analysis
  
- **Cloud Integration**
  - Dashboard upload capabilities
  - Real-time monitoring via WebSocket
  - Historical trend visualization
  - Team collaboration features
  
- **Configuration**
  - Fluent configuration API
  - Attribute-based setup
  - Parameter support for benchmarks
  - Custom diagnosers and reporters

### Infrastructure
- Comprehensive unit test suite
- Sample projects demonstrating usage
- Full API documentation
- Contributing guidelines
- CI/CD pipeline with GitHub Actions

## [0.1.0] - 2024-10-01 (Pre-release)

### Added
- Initial project structure
- Basic benchmark execution
- Simple timing measurements
- Console output support

---

## Version Guidelines

### Version Format
`MAJOR.MINOR.PATCH`

- **MAJOR**: Incompatible API changes
- **MINOR**: Backwards-compatible functionality additions
- **PATCH**: Backwards-compatible bug fixes

### Pre-release Versions
- Alpha: `x.y.z-alpha.n`
- Beta: `x.y.z-beta.n`
- Release Candidate: `x.y.z-rc.n`

### Release Schedule
- **Patch releases**: As needed for critical fixes
- **Minor releases**: Monthly with new features
- **Major releases**: Yearly or when breaking changes are necessary

[Unreleased]: https://github.com/Taiizor/Silvanna/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/Taiizor/Silvanna/releases/tag/v1.0.0
[0.1.0]: https://github.com/Taiizor/Silvanna/releases/tag/v0.1.0
