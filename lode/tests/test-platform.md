# Test platform

The root tests and the generated tests run on Microsoft.Testing.Platform (MTP).
Each `global.json` (root, `Content/Library`, `Content/Console`) selects MTP for `dotnet test`:

```json
"test": {
    "runner": "Microsoft.Testing.Platform"
}
```

YoloDev.Expecto.TestSdk 0.16.1 is the Expecto adapter. It registers Expecto with MTP through `Microsoft.Testing.Extensions.VSTestBridge`. Expecto 11.1.1 has no MTP code of its own.
`Microsoft.Testing.Extensions.TrxReport` writes the TRX reports. No project references `Microsoft.NET.Test.Sdk`.

```mermaid
flowchart LR
    DotnetTest["dotnet test (MTP mode)"] --> Build["ComputeRunArguments per project and TFM"]
    Build -->|"-p:AltCover=true"| Runner["AltCover Runner wraps the test app"]
    Build -->|no coverage| App["test app (Exe)"]
    Runner --> App
    App --> Bridge["VSTestBridge + Expecto adapter"]
    App --> Trx["TrxReport extension"]
    Runner --> Coverage["coverage.xml or coverage.tfm.xml, threshold exit code"]
```

## Test project shape

Each test project sets `EnableExpectoTestingPlatformIntegration=true`. The adapter then sets `IsTestingPlatformApplication` and `GenerateProgramFile=false`.

- Generated test projects (`Content/*/tests/MyLib.1.Tests`, `Content/ProjTest`) have no `Main.fs`. MTP generates the entry point.
- `Content/ProjTest/MyLib.1.fsproj` sets `IsTestProject=true` itself, because it can be created outside `tests/`. The other projects get it from `tests/Directory.Build.props`.
- `tests/MiniScaffold.Tests` keeps its own entry point for the process capture worker. It sets `GenerateTestingPlatformEntryPoint=false` and compiles `Main.fs` with `CompileAfter`. MTP adds the generated `SelfRegisteredExtensions.fs` as a `Compile` item after the project items, and F# needs it before `Main.fs`.

```fsharp
let private runTestApplication argv =
    task {
        let! builder = TestApplication.CreateBuilderAsync argv
        SelfRegisteredExtensions.AddSelfRegisteredExtensions(builder, argv)
        use! app = builder.BuildAsync()
        return! app.RunAsync()
    }
    |> _.GetAwaiter().GetResult()
```

## Coverage

AltCover 9.1.2 supports MTP (experimental). With `-p:AltCover=true`, AltCover instruments into `bin/<configuration>/<tfm>/__Instrumented_<tfm>_<project>/` and runs the test app under `AltCover Runner`. The runner collects coverage and applies `AltCoverThreshold` after the app exits.

- A shortfall fails `dotnet test` with MTP exit code 14 ("One or more code coverage thresholds were not met").
- AltCover acts only when `IsTestProject=true` is set before NuGet imports the AltCover build files: in the project file or a `Directory.Build.props`, not in `Directory.Build.targets`.
- `dotnet test --list-tests` also runs under the runner and overwrites the coverage report. The generated `build.fs` never lists tests with coverage on.
- `AltCoverInPlace` is not supported on MTP. `AltCoverFailFast` and `AltCoverShowSummary` have no effect.
- TRX `UnitTest/@storage` names the instrumented copy, so the TFM is the folder after `bin/<configuration>/`, not the parent folder of the assembly.

## Command line

The FAKE builds call `DotNet.testMTP` (Fake.DotNet.Cli 6.2.0), not `DotNet.test`:

```fsharp
DotNet.testMTP
    (fun c -> {
        c with
            NoBuild = true
            Configuration = Some(configuration (ctx.Context.AllExecutingTargets))
            Properties = coverageProperties
            TrxReport =
                Some {
                    DotNet.MTPTrxReportOptions.Create() with
                        FileName = Some "testResults_{asm}_{tfm}.trx"
                }
    })
    (DotNet.MTPTestTarget.Solution sln)
```

`DotNet.test` writes its extra arguments before the solution path and adds `/nodeReuse:False`. On MTP, a test app option such as `--report-trx` before a positional path fails with "Specifying a solution for 'dotnet test' should be via '--solution'.", and MTP hands MSBuild switches such as `/nodeReuse:False` to the test apps. `DotNet.testMTP` passes `--solution` or `--project`, and `--property:` for MSBuild properties.

MTP takes other options than VSTest:

| Item | MTP option |
| --- | --- |
| TRX | `--report-trx --report-trx-filename testResults_{asm}_{tfm}.trx` |
| Console detail | `--output Detailed` |
| Expecto settings | `--settings tests/ci.runsettings`. Inline `-- Expecto.x=y` fails with exit code 5 |
| Project or solution | `--project <path>` or `--solution <path>`. A positional path fails after a test app option |
| Discovery | `--list-tests` prints `Discovered N tests in assembly - <path> (<tfm>\|<arch>)`, N indented names, then `Discovered N tests.` |

- MTP writes TRX files to `TestResults/` under the working directory, not under the test project. With more than one test app, it also writes `TestResults/merged/merged-*.trx`. The `testResults*.trx` globs of the reporters skip that file.
- MSBuild properties pass as `-p:` or `/p:`. A shell that rewrites `/p:` (Git Bash path conversion) breaks them.
- The test app prints its own output during discovery. `tests/MiniScaffold.Tests` installs the template from a module initializer, so its `--list-tests` output starts with template text. `build/TestPartitions.ps1` reads only the lines from the `Discovered N tests in assembly` header on. See [test-partitions.md](test-partitions.md).

`tests/ci.runsettings` holds the CI Expecto setting:

```xml
<RunSettings>
    <Expecto>
        <fail-on-focused-tests>true</fail-on-focused-tests>
    </Expecto>
</RunSettings>
```

- A focused test (`ftestCase`) with this file fails the run with exit code 8: "It was requested that no focused tests exist, but 1 focused tests were found", and "Zero tests ran". Without the file, the run passes and skips the other tests.
- The check sees only the tests that `--filter` selects. A focused test outside the filter does not fail a filtered run. The partition flow still finds it, because the partitions together cover the whole inventory.
- Without a partition, the FAKE target `IntegrationTests` passes the file only when the `CI` environment variable is `true`. With a partition, `build/TestPartitions.ps1` always passes it. The ARM64 steps of `.github/workflows/build.yml` pass it with `--settings tests/ci.runsettings`. MTP resolves that path from the working directory and fails with exit code 5 when the file is missing.

## Package versions

`Microsoft.Testing.Platform` and `Microsoft.Testing.Extensions.TrxReport` resolve to 2.5.3. `Microsoft.Testing.Extensions.VSTestBridge`, `Microsoft.Testing.Platform.MSBuild`, and `Microsoft.Testing.Extensions.Telemetry` resolve to 2.3.3. The Expecto adapter declares VSTestBridge and MSBuild with the minimum 2.3.3, and VSTestBridge brings Telemetry. No project sets their versions, so NuGet picks the lowest allowed version. The mix works. When Dependabot raises `TrxReport`, the integration tests on that PR are the check, because the 2.3.3 MSBuild package generates the entry point.

The telemetry extension comes with the adapter and is on by default. `TESTINGPLATFORM_TELEMETRY_OPTOUT=1` turns it off. The generated READMEs state this.

## Invariants

- Keep the `test` runner section in each `global.json`. Without it, `dotnet test` uses VSTest, and the .NET 10 SDK and later refuse to run an MTP test app on VSTest.
- Keep `IsTestProject=true` in `tests/Directory.Build.props` and in `Content/ProjTest/MyLib.1.fsproj`. Without it, `-p:AltCover=true` writes no coverage and gives no error.
- Keep `Main.fs` of `tests/MiniScaffold.Tests` as `CompileAfter`.

## Related

- [summary.md](summary.md)
- [test-partitions.md](test-partitions.md)
- [integration-tests.md](integration-tests.md)
- [../template/dependencies.md](../template/dependencies.md)
- [../build/fake-targets.md](../build/fake-targets.md)
