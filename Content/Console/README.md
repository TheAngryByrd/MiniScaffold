# MyLib.1

[Enter useful description for MyLib.1]

---

## Builds


GitHub Actions |
:---: |
[![GitHub Actions](https://github.com/MyGithubUsername/MyLib.1/actions/workflows/build.yml/badge.svg?branch=MyReleaseBranch)](https://github.com/MyGithubUsername/MyLib.1/actions/workflows/build.yml?query=branch%3AMyReleaseBranch) |
[![Build History](https://buildstats.info/github/chart/MyGithubUsername/MyLib.1)](https://github.com/MyGithubUsername/MyLib.1/actions?query=branch%3AMyReleaseBranch) |

## Releases

[![GitHub Release](https://img.shields.io/github/v/release/MyGithubUsername/MyLib.1?include_prereleases)](https://github.com/MyGithubUsername/MyLib.1/releases)


---

### Developing

Make sure the following **requirements** are installed on your system:

- [.NET SDK](https://dotnet.microsoft.com/download/dotnet/11.0) 11.0.100 or a later 11.0 SDK, as `global.json` specifies
- [.NET runtime](https://dotnet.microsoft.com/download/dotnet/10.0) 10.0 for the build project, the application, and the tests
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
- `GITHUB_TOKEN` will be used to upload release notes and the ZIP archives in `dist/` to GitHub.
  - Be sure to set this before releasing
- `DISABLE_COVERAGE` Will disable running code coverage metrics.  AltCover can have [severe performance degradation](https://github.com/SteveGilham/altcover/issues/57) so it's worth disabling when looking to do a quicker feedback loop.
  - `DISABLE_COVERAGE=1 ./build.sh`


---

### Building


```sh
> build.cmd <optional buildtarget> // on windows
$ ./build.sh  <optional buildtarget>// on unix
```

---

Normal builds format F# files in each project directory, including nested files.
To disable this step, run `dotnet build -p:FormatOnBuild=false`.
Design-time builds do not restore tools or format source files.
To check formatting without changing source files, run `build.cmd CheckFormatCode` on Windows or `./build.sh CheckFormatCode` on Unix.
If you delete the local tool cache, run `dotnet tool restore` before the next build.

### Build Targets


- `Clean` - Cleans artifact and temp directories.
- `DotnetRestore` - Runs [dotnet restore](https://docs.microsoft.com/en-us/dotnet/core/tools/dotnet-restore?tabs=netcore2x) on the [solution file](https://devblogs.microsoft.com/dotnet/introducing-slnx-support-dotnet-cli/).
- [`DotnetBuild`](#Building) - Runs [dotnet build](https://docs.microsoft.com/en-us/dotnet/core/tools/dotnet-build?tabs=netcore2x) on the [solution file](https://devblogs.microsoft.com/dotnet/introducing-slnx-support-dotnet-cli/).
- `DotnetTest` - Runs [dotnet test](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-with-dotnet-test) on the [solution file](https://devblogs.microsoft.com/dotnet/introducing-slnx-support-dotnet-cli/). The tests run on [Microsoft.Testing.Platform](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-intro), which `global.json` selects. The TRX reports go to `TestResults/testResults_<assembly>_<framework>.trx`.
- `GenerateCoverageReport` - Code coverage is run during `DotnetTest` and this generates a report via [ReportGenerator](https://github.com/danielpalme/ReportGenerator).
- `WatchApp` - Runs [dotnet watch](https://docs.microsoft.com/en-us/aspnet/core/tutorials/dotnet-watch?view=aspnetcore-3.0) on the application. Useful for rapid feedback loops.
- `WatchTests` - Runs [dotnet watch](https://docs.microsoft.com/en-us/aspnet/core/tutorials/dotnet-watch?view=aspnetcore-3.0) with the test projects. Useful for rapid feedback loops.
- `CreatePackages` - Uses `dotnet publish` with the application-project target framework to create framework-dependent applications.
    - Creates one ZIP archive for each runtime: `win-x64`, `osx-x64`, `linux-x64`, `win-arm64`, `osx-arm64`, and `linux-arm64`.
    - Writes `<product>-<version>-<runtime>.zip` to `dist/`.
    - Places the executable and supporting files at each archive root.
    - Preserves executable permissions for Unix apphosts after ZIP extraction.
    - Requires the corresponding .NET runtime on the destination computer.
- `GitRelease` - Creates a commit message with the [Release Notes](https://fake.build/apidocs/v5/fake-core-releasenotes.html) and a git tag via the version in the `Release Notes`.
- `GitHubRelease` - Publishes a [GitHub Release](https://help.github.com/en/articles/creating-releases) with the Release Notes and the ZIP archives in `dist/`.
- `FormatCode` - Runs [Fantomas](https://github.com/fsprojects/fantomas) on the root directory and its nested directories. Changes source files. Fails if Fantomas fails.
- `CheckFormatCode` - Runs [Fantomas --check](https://fsprojects.github.io/fantomas/docs/end-users/FormattingCheck.html) on the root directory and its nested directories. Preserves source files. Fails if files need formatting or Fantomas fails.
- [`Release`](#Releasing) - Task that runs all release type tasks such as `GitRelease` and `GitHubRelease`. Make sure to read [Releasing](#Releasing) to setup your environment correctly for releases.

---


### Running tests

The test projects run on [Microsoft.Testing.Platform](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-intro). The `test` section of `global.json` selects it.

- `dotnet test` runs the tests. Select tests with `--filter`, for example `dotnet test --filter "FullyQualifiedName~samples"`.
- The test application does not take the Expecto command-line arguments, such as `--sequenced` or `--summary`. Put Expecto settings in a `.runsettings` file and pass it with `dotnet test --settings <file>`.
- The telemetry extension of Microsoft.Testing.Platform is on by default. Set `TESTINGPLATFORM_TELEMETRY_OPTOUT=1` to turn it off.

---


### Releasing

- [Start a git repo with a remote](https://help.github.com/articles/adding-an-existing-project-to-github-using-the-command-line/)

```sh
git add .
git commit -m "Scaffold"
git remote add origin https://github.com/MyGithubUsername/MyLib.1.git
git push -u origin MyReleaseBranch
```

- [Create a GitHub OAuth Token](https://help.github.com/articles/creating-a-personal-access-token-for-the-command-line/)
  - You must set the `GITHUB_TOKEN` to upload release notes and artifacts to GitHub. The `GitHubRelease` target fails without it.

- Then update the `CHANGELOG.md` with an "Unreleased" section containing release notes for this version, in [KeepAChangelog](https://keepachangelog.com/en/1.1.0/) format.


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

[Unreleased]: https://github.com/user/MyCoolNewApp.git/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/user/MyCoolNewApp.git/releases/tag/v0.1.0
```

- You can then use the `Release` target, specifying the version number either in the `RELEASE_VERSION` environment
  variable, or else as a parameter after the target name.  This will:
  - update `CHANGELOG.md`, moving changes from the `Unreleased` section into a new `0.2.0` section
    - if there were any prerelease versions of 0.2.0 in the changelog, it will also collect their changes into the final 0.2.0 entry
  - make a commit bumping the version:  `Bump version to 0.2.0` and adds the new changelog section to the commit's body
  - push a git tag
  - create a GitHub release for that git tag


macOS/Linux Parameter:

```sh
./build.sh Release 0.2.0
```

macOS/Linux Environment Variable:

```sh
RELEASE_VERSION=0.2.0 ./build.sh Release
```
