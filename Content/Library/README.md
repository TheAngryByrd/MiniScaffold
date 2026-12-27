# MyLib.1

[Enter useful description for MyLib.1]

---

## Builds

GitHub Actions |
:---: |
[![GitHub Actions](https://github.com/MyGithubUsername/MyLib.1/actions/workflows/build.yml/badge.svg?branch=MyReleaseBranch)](https://github.com/MyGithubUsername/MyLib.1/actions/workflows/build.yml?query=branch%3AMyReleaseBranch) |

## NuGet

Package | Stable | Prerelease
--- | --- | ---
MyLib.1 | [![NuGet](https://img.shields.io/nuget/v/MyLib.1)](https://www.nuget.org/packages/MyLib.1/) | [![NuGet prerelease](https://img.shields.io/nuget/vpre/MyLib.1)](https://www.nuget.org/packages/MyLib.1/)

---

### Developing

Make sure the following **requirements** are installed on your system:

- [.NET SDK](https://dotnet.microsoft.com/download/dotnet/11.0) 11.0.100 or a later 11.0 SDK, as `global.json` specifies
- [.NET runtime](https://dotnet.microsoft.com/download/dotnet/10.0) 10.0 for the build project and the `net10.0` tests
- [Git LFS](https://git-lfs.com/) for handling binary assets

or

- [VSCode Dev Container](https://code.visualstudio.com/docs/remote/containers)

#### Git LFS Setup

This project uses Git LFS to handle binary assets efficiently. After cloning the repository, initialize Git LFS:

```sh
git lfs install
git lfs pull
```

The `.gitattributes` file is already configured to track binary files (images, documents, archives, etc.) with LFS automatically.


---

### Environment Variables

- `CONFIGURATION` will set the [configuration](https://docs.microsoft.com/en-us/dotnet/core/tools/dotnet-build?tabs=netcore2x#options) of the dotnet commands.  If not set, it defaults to Debug, or to Release when the build runs a release target.
  - `CONFIGURATION=Debug ./build.sh` will result in `-c` additions to commands such as in `dotnet build -c Debug`
- `ENABLE_COVERAGE` Will enable running code coverage metrics.  AltCover can have [severe performance degradation](https://github.com/SteveGilham/altcover/issues/57) so code coverage evaluation are disabled by default to speed up the feedback loop.
  - `ENABLE_COVERAGE=1 ./build.sh` will enable code coverage evaluation


---

### Building


```sh
> build.cmd <optional buildtarget> // on windows
$ ./build.sh  <optional buildtarget>// on unix
```

Normal builds format F# files in each project directory, including nested files.
To disable this step, run `dotnet build -p:FormatOnBuild=false`.
Design-time builds do not restore tools or format source files.
To check formatting without changing source files, run `build.cmd CheckFormatCode` on Windows or `./build.sh CheckFormatCode` on Unix.
If you delete the local tool cache, run `dotnet tool restore` before the next build.

The library and its tests read their target frameworks from the `LibraryTargetFrameworks` property in `Directory.Build.props` (`net10.0;net11.0`).
To change the target frameworks, change that property and restore again.

The first restore writes a `packages.lock.json` file for each project. Commit these files. A local restore updates them when a dependency changes. With `CI=true`, restore runs in locked mode and fails with `NU1004` when a lock file does not match the project.

The bin of your library should look similar to:

```
$ tree src/MyLib.1/bin/
src/MyLib.1/bin/
└── Debug
    ├── net10.0
    │   ├── MyLib.1.deps.json
    │   ├── MyLib.1.dll
    │   ├── MyLib.1.pdb
    │   └── MyLib.1.xml
    └── net11.0
        ├── MyLib.1.deps.json
        ├── MyLib.1.dll
        ├── MyLib.1.pdb
        └── MyLib.1.xml

```

---

### Build Targets

- `Clean` - Cleans artifact and temp directories.
- `DotnetRestore` - Runs [dotnet restore](https://docs.microsoft.com/en-us/dotnet/core/tools/dotnet-restore?tabs=netcore2x) on the [solution file](https://devblogs.microsoft.com/dotnet/introducing-slnx-support-dotnet-cli/).
- [`DotnetBuild`](#Building) - Runs [dotnet build](https://docs.microsoft.com/en-us/dotnet/core/tools/dotnet-build?tabs=netcore2x) on the [solution file](https://devblogs.microsoft.com/dotnet/introducing-slnx-support-dotnet-cli/).
- `DotnetTest` - Runs [dotnet test](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-with-dotnet-test) on the [solution file](https://devblogs.microsoft.com/dotnet/introducing-slnx-support-dotnet-cli/). The tests run on [Microsoft.Testing.Platform](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-intro), which `global.json` selects. The TRX reports go to `TestResults/testResults_<assembly>_<framework>.trx`.
- `GenerateCoverageReport` - Code coverage is run during `DotnetTest`, and this target writes a report to `docs/coverage` with [ReportGenerator](https://github.com/danielpalme/ReportGenerator). The documentation index links to this report, and the `Deploy Docs` workflow publishes it. `BuildDocs` deletes `docs/coverage`, so run `GenerateCoverageReport` after `BuildDocs`.
- `ShowCoverageReport` - Shows the report generated in `GenerateCoverageReport`.
- `WatchTests` - Runs [dotnet watch](https://docs.microsoft.com/en-us/aspnet/core/tutorials/dotnet-watch?view=aspnetcore-3.0) with the test projects. Useful for rapid feedback loops.
- [`RunBenchmarks`](#running-benchmarks) - Runs each [BenchmarkDotNet](https://benchmarkdotnet.org/) project in `benchmarks` in the Release configuration. Arguments after `--` go to BenchmarkDotNet. The default build does not run this target.
- `DotnetPack` - Runs [dotnet pack](https://docs.microsoft.com/en-us/dotnet/core/tools/dotnet-pack). This includes running [Source Link](https://github.com/dotnet/sourcelink).
- `SourceLinkTest` - Runs a Source Link test tool to verify Source Links were properly generated.
- `PublishToNuGet` - Publishes the NuGet packages generated in `DotnetPack` to NuGet via [nuget push](https://learn.microsoft.com/en-us/dotnet/core/tools/dotnet-nuget-push). Runs only from `Github Actions`.
- `GitRelease` - Creates a commit message with the [Release Notes](https://fake.build/apidocs/v5/fake-core-releasenotes.html) and a git tag via the version in the `Release Notes`.
- `GitHubRelease` - Publishes a [GitHub Release](https://help.github.com/en/articles/creating-releases) with the Release Notes and any NuGet packages. Runs only from `Github Actions`.
- `FormatCode` - Runs [Fantomas](https://github.com/fsprojects/fantomas) on the root directory and its nested directories. Changes source files. Fails if Fantomas fails.
- `CheckFormatCode` - Runs [Fantomas --check](https://fsprojects.github.io/fantomas/docs/end-users/FormattingCheck.html) on the root directory and its nested directories. Preserves source files. Fails if files need formatting or Fantomas fails.
- `BuildDocs` - Generates [Documentation](https://fsprojects.github.io/FSharp.Formatting) from `docsSrc` and the [XML Documentation Comments](https://docs.microsoft.com/en-us/dotnet/csharp/programming-guide/xmldoc/) from your libraries in `src`.
- `WatchDocs` - Generates documentation and starts a webserver locally.  It will rebuild and hot reload if it detects any changes made to `docsSrc` files, or libraries in `src`.

---


### Running tests

The test projects run on [Microsoft.Testing.Platform](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-intro). The `test` section of `global.json` selects it.

- `dotnet test` runs the tests. Select tests with `--filter`, for example `dotnet test --filter "FullyQualifiedName~samples"`.
- The test application does not take the Expecto command-line arguments, such as `--sequenced` or `--summary`. Put Expecto settings in a `.runsettings` file and pass it with `dotnet test --settings <file>`.
- The telemetry extension of Microsoft.Testing.Platform is on by default. Set `TESTINGPLATFORM_TELEMETRY_OPTOUT=1` to turn it off.

---


### Running benchmarks

The `benchmarks` folder holds [BenchmarkDotNet](https://benchmarkdotnet.org/) projects. The benchmark projects target `net10.0`.

`benchmarks/MyLib.1.Benchmarks/HashingBenchmarks.fs` is an example. It compares SHA256 and MD5 for inputs of 1,000 and 10,000 bytes. SHA256 is the baseline, so the results show the ratio of MD5 to SHA256. Replace the example with benchmarks of the code in `src`. The project already references `src/MyLib.1`.

- `./build.sh RunBenchmarks` runs all benchmarks. On Windows, use `build.cmd RunBenchmarks`.
- Put BenchmarkDotNet [arguments](https://benchmarkdotnet.org/articles/guides/console-args.html) after `--`. For example, `./build.sh RunBenchmarks -- --job Dry --filter "*Hashing*"` runs the matching benchmarks one time.
- If you do not give `--filter`, `--anyCategories`, `--allCategories`, or `--attribute`, the target adds `--filter "*"`.
- BenchmarkDotNet writes the results to `BenchmarkDotNet.Artifacts/`. Git ignores this folder.

The [Benchmark workflow](https://github.com/MyGithubUsername/MyLib.1/blob/MyReleaseBranch/.github/workflows/benchmark.yml) runs the benchmarks on each push to `MyReleaseBranch`. It uses [github-action-benchmark](https://github.com/benchmark-action/github-action-benchmark) to keep the results:

1. The workflow creates the `MyReleaseBranch-benchmarks` branch if it does not exist. This branch holds only the benchmark data. Do not protect this branch.
2. The workflow adds the results to `benchmarks/data.js` on that branch. It does not push to `MyReleaseBranch`.
3. When a result is more than 2 times slower than the previous result, the workflow adds a comment to the commit.
4. After the workflow completes, the docs workflow copies the results to `docs/benchmarks/`. The chart is at `https://MyGithubUsername.github.io/MyLib.1/benchmarks/`.

The workflow reads every `BenchmarkDotNet.Artifacts/results/*-report-full-compressed.json` file, so new benchmark classes and projects do not need a workflow change.

---


### Releasing

- [Start a git repo with a remote](https://help.github.com/articles/adding-an-existing-project-to-github-using-the-command-line/)

```sh
git init
git add .
git commit -m "Scaffold"
git branch -M MyReleaseBranch
git remote add origin https://github.com/MyGithubUsername/MyLib.1.git
git push -u origin MyReleaseBranch
```

#### Configure trusted publishing

1. Create a GitHub environment named `nuget` if it does not exist.
2. Create a [NuGet trusted publishing policy](https://www.nuget.org/account/trustedpublishing) with the correct NuGet package owner and package scopes.
3. Use these GitHub policy fields:

| Field | Value |
| --- | --- |
| GitHub owner | `MyGithubUsername` |
| Repository | `MyLib.1` |
| Workflow filename | `publish.yml` |
| Environment | `nuget` |

If you rename the repository, use its actual name in the policy.
The workflow filename is `publish.yml`, not the workflow display name or its full path.

4. Add an environment variable named `NUGET_USER` in the `nuget` environment.
5. Set the variable to the policy creator's actual NuGet profile name.

Do not use an email address or assume that the NuGet profile matches the GitHub owner.
The NuGet package owner can be an organization with a different name.
`NuGet/login@v1` supplies a short-lived API key through the existing `NUGET_TOKEN` build input.
The workflow has no stored-key fallback.

Before you remove an existing key, authorize a tag-triggered release and verify the NuGet package version and GitHub release artifacts.
Check the complete run logs for credentials and credential fragments.
Check that NuGet reports the policy as active and permanent.
Only after all verification succeeds, remove the stored GitHub `NUGET_TOKEN` secret and revoke the old scoped NuGet key.
Keep both credentials until these checks pass.
See the [release guide](https://TheAngryByrd.github.io/MiniScaffold/How_Tos/release-a-nuget-package.html) for failure checks and manual emergency recovery.

#### Prepare the release notes

Update `CHANGELOG.md` with an "Unreleased" section in [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) format.

NOTE: Its highly recommend to add a link to the Pull Request next to the release note that it affects. The reason for this is when the `RELEASE` target is run, it will add these new notes into the body of git commit. GitHub will notice the links and will update the Pull Request with what commit referenced it saying ["added a commit that referenced this pull request"](https://github.com/TheAngryByrd/MiniScaffold/pull/179#ref-commit-837ad59). Since the build script automates the commit message, it will say "Bump Version to x.y.z". The benefit of this is when users goto a Pull Request, it will be clear when and which version those code changes released. Also when reading the `CHANGELOG`, if someone is curious about how or why those changes were made, they can easily discover the work and discussions.

Here's an example of adding an "Unreleased" section to a `CHANGELOG.md` with a `0.1.0` section already released.

```markdown
## [Unreleased]

### Added
- Does cool stuff!

### Fixed
- Fixes that silly oversight

## [0.1.0] - 2017-03-17
First release

### Added
- This release already has lots of features

[Unreleased]: https://github.com/MyGithubUsername/MyLib.1/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/MyGithubUsername/MyLib.1/releases/tag/v0.1.0
```

- You can then use the `GitRelease` target, specifying the version number either in the `RELEASE_VERSION` environment
  variable, or else as a parameter after the target name.  This will:
  - update `CHANGELOG.md`, moving changes from the `Unreleased` section into a new `0.2.0` section
    - if there were any prerelease versions of 0.2.0 in the changelog, it will also collect their changes into the final 0.2.0 entry
  - make a commit bumping the version:  `Bump version to 0.2.0` and adds the new changelog section to the commit's body
  - push a git tag

macOS/Linux Parameter:

```sh
./build.sh Release 0.2.0
```

macOS/Linux Environment Variable:

```sh
RELEASE_VERSION=0.2.0 ./build.sh Release
```

- The [Github Action](https://github.com/MyGithubUsername/MyLib.1/blob/MyReleaseBranch/.github/workflows/publish.yml) will handle the new tag:
  - publish the package to NuGet
  - create a GitHub release for that git tag, upload release notes and NuGet packages to GitHub


### Releasing Documentation

- Set Source for "Build and deployment" on [GitHub Pages](https://github.com/MyGithubUsername/MyLib.1/settings/pages) to `GitHub Actions`.
- Documentation is auto-deployed via [Github Action](https://github.com/MyGithubUsername/MyLib.1/blob/MyReleaseBranch/.github/workflows/fsdocs-gh-pages.yml) to [Your GitHub Page](https://MyGithubUsername.github.io/MyLib.1/)
