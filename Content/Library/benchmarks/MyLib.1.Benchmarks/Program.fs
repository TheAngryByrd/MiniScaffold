module MyLib._1.Benchmarks.Program

open BenchmarkDotNet.Reports
open BenchmarkDotNet.Running

let private failed (summary: Summary) =
    summary.HasCriticalValidationErrors
    || Seq.exists (fun (report: BenchmarkReport) -> not report.Success) summary.Reports

let private informationalOptions = [
    "--help"
    "-h"
    "-?"
    "--list"
    "--info"
    "--version"
]

let private isInformational argument = List.contains argument informationalOptions

[<EntryPoint>]
let main argv =
    let switcher = BenchmarkSwitcher.FromAssembly(typeof<SayBenchmarks>.Assembly)

    match List.ofSeq (switcher.Run(argv)) with
    | [] when Array.exists isInformational argv -> 0
    | [] -> 1
    | summaries when List.exists failed summaries -> 1
    | _ -> 0
