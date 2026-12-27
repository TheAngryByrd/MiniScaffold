namespace MyLib._1.Benchmarks

open System
open BenchmarkDotNet.Attributes
open MyLib._1
open MyLib._1.Say

[<MemoryDiagnoser>]
type SayBenchmarks() =
    let person = {
        Name = "Jean-Luc Picard"
        FavoriteNumber = 4
        FavoriteColor = Red
        DateOfBirth = DateTimeOffset(2305, 7, 13, 0, 0, 0, TimeSpan.Zero)
    }

    [<Benchmark>]
    member _.HelloPerson() = Say.helloPerson person
