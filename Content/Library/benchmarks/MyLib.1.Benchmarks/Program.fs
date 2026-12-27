module MyLib._1.Benchmarks.Program

open System
open BenchmarkDotNet.ConsoleArguments
open BenchmarkDotNet.ConsoleArguments.ListBenchmarks
open BenchmarkDotNet.Loggers
open BenchmarkDotNet.Reports
open BenchmarkDotNet.Running

let private failed (summary: Summary) =
    summary.HasCriticalValidationErrors
    || Seq.exists (fun (report: BenchmarkReport) -> not report.Success) summary.Reports

let private asksForHelp (argv: string array) =
    argv
    |> Array.exists (fun argument ->
        String.Equals(argument, "--help", StringComparison.OrdinalIgnoreCase)
        || String.Equals(argument, "--version", StringComparison.OrdinalIgnoreCase)
    )

let private printsInformation (options: CommandLineOptions) =
    options.PrintInformation
    || options.ListBenchmarkCaseMode
       <> ListBenchmarkCaseMode.Disabled

[<EntryPoint>]
let main argv =
    let switcher = BenchmarkSwitcher.FromAssembly(typeof<HashingBenchmarks>.Assembly)
    let summaries = List.ofSeq (switcher.Run(argv))

    let struct (parsed, _, options) =
        ConfigParser.Parse(argv, NullLogger.Instance, null)

    match summaries with
    | [] when not parsed -> if asksForHelp argv then 0 else 1
    | [] when printsInformation options -> 0
    | [] -> 1
    | _ when List.exists failed summaries -> 1
    | _ -> 0
