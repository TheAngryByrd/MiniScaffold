namespace MiniScaffold.Tests

module Main =
    open Microsoft.Testing.Platform.Builder

    let private runTestApplication argv =
        task {
            let! builder = TestApplication.CreateBuilderAsync argv
            SelfRegisteredExtensions.AddSelfRegisteredExtensions(builder, argv)
            use! app = builder.BuildAsync()
            return! app.RunAsync()
        }
        |> _.GetAwaiter().GetResult()

    [<EntryPoint>]
    let main argv =
        match ProcessCaptureTests.parseWorkerArguments argv with
        | ProcessCaptureTests.OrdinaryArguments -> runTestApplication argv
        | ProcessCaptureTests.InvalidWorkerArguments _ -> 2
        | ProcessCaptureTests.CaptureWorker request -> ProcessCaptureTests.runCaptureWorker request
