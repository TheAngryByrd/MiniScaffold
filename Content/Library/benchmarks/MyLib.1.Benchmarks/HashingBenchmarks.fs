namespace MyLib._1.Benchmarks

open System
open System.Security.Cryptography
open BenchmarkDotNet.Attributes

[<MemoryDiagnoser>]
type HashingBenchmarks() =
    let mutable data: byte array = Array.empty

    [<Params(1000, 10000)>]
    member val N = 0 with get, set

    [<GlobalSetup>]
    member this.Setup() =
        data <- Array.zeroCreate this.N
        Random(42).NextBytes data

    [<Benchmark(Baseline = true)>]
    member _.Sha256() = SHA256.HashData data

    [<Benchmark>]
    member _.Md5() = MD5.HashData data
