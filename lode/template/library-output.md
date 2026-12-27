# Library output

`--outputType library` (the default) copies `Content/Library/` into a complete library repository.
`docsSrc/Reference/Library_Output.md` is the human reference for the generated files.

## Layout

- `src/MyLib.1/` - the library. Targets `$(LibraryTargetFrameworks)`, which is net10.0 and net11.0.
- `tests/MyLib.1.Tests/` - Expecto tests on `$(LibraryTargetFrameworks)`, with AltCover coverage. `dotnet test` runs the tests once for each framework.
- `benchmarks/MyLib.1.Benchmarks/` - BenchmarkDotNet benchmarks on `net10.0` only. See [benchmarks.md](benchmarks.md).
- `build/` - `build.fs`, `Changelog.fs`, `FsDocs.fs`, and `build.fsproj` (net10.0).
- `docsSrc/` - fsdocs source for the generated documentation site.
- `.github/workflows/` - `build.yml`, `publish.yml`, `fsdocs-gh-pages.yml`, and `benchmark.yml`.
- `.github/dependabot.yml` - weekly updates of actions, NuGet packages and tools, devcontainer features, and the `global.json` SDK. FSharp.Core is ignored. See [../ci/dependency-updates.md](../ci/dependency-updates.md#generated-repositories).
- `MyLib.1.slnx`, `Directory.Packages.props` (central package management), and `global.json` (SDK `11.0.100`).

## FAKE target graph

`Content/Library/build/build.fs` declares these chains. The default target is `DotnetPack`.

```fsharp
"DotnetRestore"
=?> ("CheckFormatCode", isCI.Value)
==> "DotnetBuild"
==> "DotnetTest"
==> "DotnetPack"
==> "PublishToNuGet"
==> "GitHubRelease"
==>! "Publish"
```

```mermaid
flowchart LR
    DotnetRestore -->|CI only| CheckFormatCode --> DotnetBuild
    DotnetRestore --> DotnetBuild --> DotnetTest --> DotnetPack --> PublishToNuGet --> GitHubRelease --> Publish
    UpdateChangelog --> GitRelease --> Release
    DotnetTest --> GenerateCoverageReport --> ShowCoverageReport
    CleanDocsCache --> BuildDocs
    DotnetBuild --> BuildDocs
    DotnetBuild --> WatchDocs
    Clean --> DotnetPack
    DotnetRestore --> WatchTests
    DotnetRestore --> RunBenchmarks
```

`SourceLinkTest`, `FormatCode`, `RevertChangelog`, and `DeleteChangelogBackupFile` are outside these chains.
`RunBenchmarks` and `WatchTests` depend only on `DotnetRestore`, so the default `DotnetPack` chain does not run benchmarks. `DotnetBuild` builds the benchmark project in the configuration of the build, because the solution lists it.
The source states: `// Do NOT put this in the dependency chain` for `RevertChangelog` and `DeleteChangelogBackupFile`.

## Release contract

1. A maintainer runs `./build.sh Release 0.2.0` locally (`Content/Library/README.md`).
2. `UpdateChangelog` moves `Unreleased` items into a new entry. `GitRelease` checks the branch, commits "Bump version to X", and pushes tag `v{version}`.
3. `publish.yml` runs on `v*` tags in the `nuget` environment with `id-token: write`.
4. `NuGet/login@v1` exchanges the OIDC token for a short-lived key that the job passes as `NUGET_TOKEN`.
5. `./build.sh Publish` runs `PublishToNuGet` and `GitHubRelease`.

`allPublishChecks` guards both publish targets: CI only, a non-empty changelog, and `RELEASE_TAG` equal to `v{NuGetVersion}` (ordinal compare).
The same contract as the root build applies. See [../build/release-and-publish.md](../build/release-and-publish.md).

## Target frameworks

The root `Directory.Build.props` defines one property for the library and its tests:

```xml
<LibraryTargetFrameworks>net10.0;net11.0</LibraryTargetFrameworks>
```

```mermaid
flowchart LR
    Props["Directory.Build.props LibraryTargetFrameworks"] --> Lib["src/MyLib.1 TargetFrameworks"]
    Props --> Tests["tests/MyLib.1.Tests TargetFrameworks"]
    Lib --> Nupkg["lib/net10.0 and lib/net11.0"]
    Tests --> Trx["one TRX file for each framework"]
```

- Change the TFM list of the generated library only in this property, so CI tests each packed framework on its own runtime.
- `ProjLib` keeps a literal `net10.0;net11.0`, because a console host does not define `LibraryTargetFrameworks`. `ProjTest` targets `net10.0` only, so the `net11.0` assembly of a `projLib` project is packed but not tested. The contract test "library projects share their target frameworks" checks that the library and its tests read the property.
- FSharp.Core stays at `10.0.102` in `Directory.Packages.props`. The package has one dependency group for each TFM, and each group has one FSharp.Core dependency at that version.
- `global.json` pins SDK `11.0.100`, because building `net11.0` needs SDK 11 or later. `build/build.fsproj` targets net10.0 (LTS).

## Build settings

- Fantomas runs on each build through `Directory.Build.targets`. Set `FormatOnBuild=false` to skip it.
- `src/Directory.Build.props` enables `TreatWarningsAsErrors` and `Nullable`, and adds the Ionide and G-Research analyzers with `GeneratePathProperty="true"`.
- FSharp.Analyzers.Build runs the analyzers after each `src` build that compiles (see [dependencies.md](dependencies.md)), with the `$(PkgIonide_Analyzers)` and `$(PkgG-Research_FSharp_Analyzers)` paths (`src/Directory.Build.targets`). Analyzer findings do not fail the build.
- `GenerateCoverageReport` writes the HTML report to `docs/coverage`. The Code Coverage card in `Content/Library/docsSrc/index.md` links to `{{root}}coverage/index.html`. `BuildDocs` runs fsdocs with `--clean` (`Clean = Some true`), which deletes `docs/coverage`. Run `GenerateCoverageReport` after `BuildDocs`, or the link gives a 404. `WatchDocs` writes to `temp/watch-docs/`, which has no coverage report, so the link gives a 404 there too.
- With `AltCover=true`, the test runs of the two TFMs run in parallel. AltCover 9 deletes only the settings file of its own run. See [dependencies.md](dependencies.md).
- Coverage is opt-in through `ENABLE_COVERAGE`, or on when the `GenerateCoverageReport` target runs (`coverageEnabled`). The `publish.yml` comment states: "AltCover doesn't work with Release builds". The generated `build.yml` turns it on for the Debug leg only. See [dependencies.md](dependencies.md#coverage-with-continuousintegrationbuild).
- `Directory.Packages.props` sets `RestorePackagesWithLockFile`, and sets `RestoreLockedMode` only when `CI` is `true`. The template ships no `packages.lock.json`, so the first restore creates it. See [dependencies.md](dependencies.md).
- The generated `build.yml` runs Debug and Release on ubuntu, windows, and macOS, plus a devcontainer job.
- The generated workflows and devcontainer use the versions in [../ci/action-versions.md](../ci/action-versions.md).
- `fsdocs-gh-pages.yml` runs `./build.sh builddocs`, copies the benchmark results from the `MyReleaseBranch-benchmarks` branch to `docs/benchmarks/`, then runs `./build.sh GenerateCoverageReport`, and deploys `docs/` to GitHub Pages. The coverage step runs the tests, so a test failure stops the docs deployment. See [benchmarks.md](benchmarks.md).

## Related

- [template-configuration.md](template-configuration.md)
- [console-output.md](console-output.md)
- [benchmarks.md](benchmarks.md) - the benchmark project, `RunBenchmarks`, and the benchmark history.
- [../tests/policy-tests.md](../tests/policy-tests.md) - GeneratedReleasePolicy and TrustedPublishing tests check this output.
