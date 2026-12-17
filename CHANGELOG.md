# Changelog

All notable changes to this package will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.2.0] - 2026-12-17

### Changed

- **Requires Unity 7, compiling with MSBuild (its default).** The assembly definitions are replaced by hand-written
  `Unity.Sdk` projects, one per assembly, each in a folder named after its assembly
  (`Vecerdi.Extensions.Logging/Vecerdi.Extensions.Logging.csproj`). Unity 6 is no longer supported.
- References to other Vecerdi packages name their projects (`<UpmProjectReference Include="Vecerdi.Extensions.Core.csproj" />`)
  instead of giving a relative path. Installed through the Package Manager they resolve on their own; installed under
  `Assets`, the project needs the name lookup described in the README.
- The Microsoft.Extensions packages are NuGet package references instead of NuGetForUnity's plugin DLLs. The editor needs
  the NuGet host patch (UnityRoslynUpdater's `nuget` operation) to load them; a standalone checkout of this repository
  takes their versions from `Directory.Packages.props`.
- The UnityCore integration (`Vecerdi.Extensions.Logging.UnityCore`) compiles whenever UnityCore is in the project: the
  project defines `VELOG_UNITY_CORE_SUPPORT` itself when its reference to UnityCore resolves, so an install under `Assets/`
  no longer needs the define in Player Settings, and without UnityCore the assembly is empty.
- Assembly definitions can reference the package's assemblies, and scripts outside any assembly definition see them, as before
  the move to hand-written projects: the package's `Package.Build.targets` points Unity's generated projects at them.

## [0.1.0] - 2026-12-04

The first version with a package manifest, installable through the Package Manager as
`ai.vecerdi.extensions.logging`. Everything the package contains is new in this version; see the
[README](README.md) for what it does and how to set it up.
