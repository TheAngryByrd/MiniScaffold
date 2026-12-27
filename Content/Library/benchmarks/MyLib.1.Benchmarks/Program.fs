module MyLib._1.Benchmarks.Program

open BenchmarkDotNet.Reports
open BenchmarkDotNet.Running

let private failed (summary: Summary) =
    summary.HasCriticalValidationErrors
    || Seq.exists (fun (report: BenchmarkReport) -> not report.Success) summary.Reports

[<EntryPoint>]
let main argv =
    let switcher = BenchmarkSwitcher.FromAssembly(typeof<SayBenchmarks>.Assembly)
    let summaries = switcher.Run(argv)

    if Seq.exists failed summaries then 1 else 0
