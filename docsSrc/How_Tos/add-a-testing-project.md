---
title: Adding a testing project
category: How To Guides
categoryindex: 1
index: 300
---

# Adding a Testing project

This tutorial will show you how to add a test project to your solution.  We will be using the `projTest` argument to create a project called `MyNewLibrary.Tests`.  This template assumes you've already created a solution using the [Tutorial](../Tutorials/Getting_Started_With_Libraries.md).

The test project runs on [Microsoft.Testing.Platform](https://learn.microsoft.com/en-us/dotnet/core/testing/microsoft-testing-platform-intro). The `test` section of the repository `global.json` selects it for `dotnet test`.

## Steps

1. Open a terminal and navigate to the `tests/` directory of your project:
    - `cd tests/`
2. Run `dotnet new` to create a new test project.
    `dotnet new mini-scaffold -n MyNewLibrary.Tests --outputType projTest`
3. Navigate back to the root of the repository and add the project to the solution file.
    - `cd ..`
    - `dotnet sln add tests/MyNewLibrary.Tests/MyNewLibrary.Tests.fsproj`
4. Optionally, add a reference to the project you want to test.
    - `dotnet add tests/MyNewLibrary.Tests/MyNewLibrary.Tests.fsproj reference src/MyNewLibrary/MyNewLibrary.fsproj`

## Repositories from an earlier MiniScaffold version

A repository from MiniScaffold 0.40 or earlier runs its tests on VSTest. A new `projTest` project does not restore there (`NU1010`), and `dotnet test` cannot run it. Move the repository to Microsoft.Testing.Platform first:

1. In `global.json`, add the runner section after the `sdk` section:
    ```json
    "test": {
        "runner": "Microsoft.Testing.Platform"
    }
    ```
2. In `Directory.Packages.props`, replace the `Microsoft.NET.Test.Sdk` version with `<PackageVersion Include="Microsoft.Testing.Extensions.TrxReport" Version="2.5.3" />`, and set `altcover` to `9.1.2` or later.
3. In each existing test project:
    - Replace `<GenerateProgramFile>false</GenerateProgramFile>` with `<EnableExpectoTestingPlatformIntegration>true</EnableExpectoTestingPlatformIntegration>`.
    - Replace the `Microsoft.NET.Test.Sdk` reference with `<PackageReference Include="Microsoft.Testing.Extensions.TrxReport" />`.
    - Delete `Main.fs` and its `Compile` item. Microsoft.Testing.Platform generates the entry point.
4. In `build/build.fs`, change `dotnetTest` to call `DotNet.testMTP` with `DotNet.MTPTestTarget.Solution sln`, as the current template does. `DotNet.test` puts its arguments before the solution path, and `dotnet test` then fails with "Specifying a solution for 'dotnet test' should be via '--solution'."

## Further Reading

- To see adding a corresponding library project see [Adding a library project](add-a-library-project.md).
- To see adding a corresponding console project see [Adding a console project](add-a-console-project.md).
- MiniScaffold uses [Expecto](https://github.com/haf/expecto) for testing.  See the [Expecto documentation](https://github.com/haf/expecto#testing-hello-world).
- [Unit testing best practices with .NET Core and .NET Standard](https://docs.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices)
