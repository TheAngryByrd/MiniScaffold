# Library benchmarks

The library output has a BenchmarkDotNet project, the `RunBenchmarks` FAKE target, and a workflow that keeps the benchmark history on the docs site.
Only `Content/Library/` has benchmarks. The console and project outputs have none.

```mermaid
flowchart LR
    Push["push to MyReleaseBranch or workflow_dispatch"] --> Bench["benchmark.yml"]
    Bench -->|"./build.sh RunBenchmarks -- --exporters json"| Results["BenchmarkDotNet.Artifacts/results/*-report-full-compressed.json"]
    Results -->|jq merge| Combined["BenchmarkDotNet.Artifacts/benchmark-results.json"]
    Combined --> Action["github-action-benchmark@v1"]
    Action -->|"auto-push on MyReleaseBranch only"| Data["MyReleaseBranch-benchmarks branch: benchmarks/data.js, benchmarks/index.html"]
    Bench -->|workflow_run completed, success| Docs["fsdocs-gh-pages.yml"]
    Data -->|git archive| Site["docs/benchmarks/ in the Pages artifact"]
    Docs --> Site
```

## Project

- `benchmarks/MyLib.1.Benchmarks/MyLib.1.Benchmarks.fsproj` is an `Exe` on `net10.0` that references `src/MyLib.1`. `MyLib.1.slnx` lists it in the `/benchmarks/` folder, so `DotnetBuild` and `DotnetPack` build it.
- `HashingBenchmarks.fs` is the example from the BenchmarkDotNet getting-started guide: `SHA256.HashData` (`Baseline = true`) against `MD5.HashData`, with `[<Params(1000, 10000)>]` and data from `Random(42)` in `[<GlobalSetup>]`. `[<MemoryDiagnoser>]` adds the allocation columns. The run has four cases, so the chart has four series. The example does not call `src`, but the project reference stays, so a user can add benchmarks of the library.
- `benchmarks/Directory.Build.props` imports the root props and sets `IsPackable=false` and `IsTestProject=false`. `DotnetPack` makes no benchmark package, and `dotnet test` skips the project.
- The project has no analyzers and no `TreatWarningsAsErrors`, as in `tests/`. Format on build runs on it, because the root `Directory.Build.targets` applies to every `.fsproj`.
- FSharp.Core comes through the `src` project reference. `BenchmarkDotNet` `0.15.8` is in `Directory.Packages.props`. Its 24 restored packages had no NuGet advisory when the version was chosen, so `NuGetAuditMode=all` in CI does not fail restore.
- One TFM keeps the benchmark job short, and the chart has one series for each benchmark. `net10.0` is the LTS runtime that `build/build.fsproj` also needs, so each workflow already installs it.

`Program.fs` uses `BenchmarkSwitcher`, so `--filter`, `--job`, `--exporters`, `--list`, and the other console arguments work. It returns 1 when a summary has critical validation errors or a failed report. When the run makes no summary, it asks `ConfigParser.Parse` (public in 0.15.8) for the parse result. It returns 1 for a parse error, except for `--help` and `--version`, which the parser also reports as a failure. It returns 0 for `--list` and `--info`, and 1 for a filter that matches nothing. `-h` hides columns in BenchmarkDotNet, so it is not a help option:

```fsharp
let private failed (summary: Summary) =
    summary.HasCriticalValidationErrors
    || Seq.exists (fun (report: BenchmarkReport) -> not report.Success) summary.Reports
```

## RunBenchmarks target

```fsharp
"DotnetRestore"
==>! "RunBenchmarks"
```

- `runBenchmarks` runs `dotnet run --project <proj> --configuration Release -- <args>` for each `benchmarks/**/*.??proj` outside `bin/` and `obj/`, with the repository root as working directory. With `--keepFiles`, BenchmarkDotNet keeps its generated `.csproj` under `bin/`, and the target must not run it. BenchmarkDotNet therefore writes `BenchmarkDotNet.Artifacts/` at the root. `.gitignore` ignores it.
- The FAKE arguments after `--` go to BenchmarkDotNet: `./build.sh RunBenchmarks -- --job Dry`. FAKE takes `[--] [<targetargs>...]`, and `ctx.Context.Arguments` holds them.
- `benchmarkArguments` adds `--filter *` when no argument is `-f`, `--filter`, `--anyCategories`, `--allCategories`, or `--attribute`. The match ignores case and the `=value` part, as the BenchmarkDotNet parser does. Without a filter, `BenchmarkSwitcher` asks on the console which benchmark to run. BenchmarkDotNet joins two or more filters as a union, so an added `*` would select every benchmark.
- `runBenchmarks` sets the environment variable `FormatOnBuild=false` for `dotnet run`. BenchmarkDotNet builds its generated project in a child process, and that build gets the property only from the environment. Fantomas must not change tracked files before github-action-benchmark runs `git switch` to the data branch.
- BenchmarkDotNet prints `DEBUG` on the Host line of a Release run. The F# compiler sets JIT tracking in `DebuggableAttribute` whenever it writes a PDB, and BenchmarkDotNet reports JIT tracking as `DEBUG`. The JIT optimizer stays on, so `JitOptimizationsValidator` passes and the results are valid.
- `Clean` also deletes `bin` and `obj` of the benchmark projects. It keeps `BenchmarkDotNet.Artifacts/`.

## Result storage

`benchmark.yml` writes to a separate data branch (`env.BENCHMARK_DATA_BRANCH: MyReleaseBranch-benchmarks`), not to `MyReleaseBranch`. The template derives the name from the release branch, so the two names are never equal, also for `--releaseBranch benchmarks`. Branch protection on the release branch blocked the design that committed results to `docs/benchmarks` on the release branch (closed PR #318).

- The docs site deploys with `actions/upload-pages-artifact` and `actions/deploy-pages`, so GitHub Pages does not serve a branch. `fsdocs-gh-pages.yml` copies the data into the artifact:

```bash
if git ls-remote --exit-code --heads origin "$BENCHMARK_DATA_BRANCH" > /dev/null; then
  git fetch --depth 1 origin "$BENCHMARK_DATA_BRANCH"
  if git cat-file -e FETCH_HEAD:benchmarks 2> /dev/null; then
    git archive FETCH_HEAD benchmarks | tar -x -C docs
  fi
fi
```

- The copy runs after `./build.sh builddocs`, because fsdocs cleans `docs/` (`Clean = Some true`).
- `fsdocs-gh-pages.yml` also runs on `workflow_run` of `Benchmark` (types `completed`, branch `MyReleaseBranch`). Its `build` job runs only when the event is not `workflow_run` or the run concluded `success`. A `workflow_run` run uses the workflow file of the default branch. For a `workflow_run` event, the checkout step sets `ref` to `MyReleaseBranch`, so the job builds the current release branch head. A benchmark run that finishes late therefore cannot deploy older docs over newer docs.
- The docs index has a Benchmarks card that links to `{{root}}benchmarks/index.html`. The link is broken until the first benchmark run on the release branch.

### github-action-benchmark facts (v1.22.2, `src/write.ts`)

- Without `gh-repository`, the action runs `git fetch <remote> <branch>:<branch>` and `git switch <branch>` in the checkout. Both fail when the branch does not exist. So `benchmark.yml` creates the branch first, as an empty orphan commit: `git commit-tree "$(git mktree < /dev/null)"`, then `git push origin "$commit:refs/heads/$BENCHMARK_DATA_BRANCH"`.
- After the switch, the action pulls the branch, writes `<benchmark-data-dir-path>/data.js`, adds a default `index.html` if none exists, and commits. It pushes only when `github-token` is set and `auto-push` is true, and it retries a rejected push up to 10 times. Then it runs `git checkout -`.
- `benchmark.yml` sets `auto-push: ${{ github.ref == 'refs/heads/MyReleaseBranch' }}`. A `workflow_dispatch` run on another branch compares with the history but stores nothing.
- `output-file-path` must name one file. The `benchmarkdotnet` tool reads `Benchmarks[].FullName`, `Statistics.Mean`, and `Statistics.StandardDeviation`, with unit `ns`. BenchmarkDotNet writes one `<Namespace>.<Type>-report-full-compressed.json` for each benchmark class with `--exporters json`, so the workflow merges them: `jq -s '{Benchmarks: [.[].Benchmarks[]]}'`. New benchmark classes and projects need no workflow change.
- `summary-always` and the alert comment need a previous result, so the first run writes neither. `comment-on-alert` writes a commit comment, which needs `contents: write`. `fail-on-alert` is `false`, the action default.
- The action has no `v1` tag. `@v1` is a branch whose head is the `v1.22.2` release commit.
- `skip-fetch-gh-pages` stays `false`. With `true`, the action skips the fetch, and `git switch` fails on a fresh runner.

## Permissions

- `benchmark.yml`: workflow `contents: read`, job `contents: write` (data branch push and commit comments). `concurrency: benchmark` with `cancel-in-progress: false` serializes the pushes.
- `fsdocs-gh-pages.yml`: `contents: read`, `pages: write`, `id-token: write`, as before. The data branch fetch needs only `contents: read`.
- A ruleset that protects all branches also blocks the `MyReleaseBranch-benchmarks` branch. The generated README tells users not to protect it.

## Tests

The `MyCoolLib` case checks the benchmark output. See [../tests/integration-tests.md](../tests/integration-tests.md#benchmark-cases).

## Related

- [library-output.md](library-output.md)
- [dependencies.md](dependencies.md)
- [../ci/action-versions.md](../ci/action-versions.md)
- [../build/documentation-site.md](../build/documentation-site.md)
