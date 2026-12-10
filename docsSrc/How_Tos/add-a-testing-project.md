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

A repository from MiniScaffold 0.40 or earlier runs its tests on VSTest. A `projTest` project from the current template runs on Microsoft.Testing.Platform, and it does not restore in such a repository (`NU1010`).

To add a test project to such a repository, install the template version that generated the repository, then follow the steps above. For example, for a repository from 0.40.0-beta001:

```bash
dotnet new install MiniScaffold::0.40.0-beta001
```

This command replaces the installed MiniScaffold version. To go back, install the current version again with `dotnet new install MiniScaffold::<version>`.

To move such a repository to Microsoft.Testing.Platform, generate a new repository with the current template and compare the two. The move changes the SDK in `global.json`, the package versions in `Directory.Packages.props` (FAKE, Expecto, AltCover, and the Expecto adapter), the test projects, and the `build/` scripts.

## Further Reading

- To see adding a corresponding library project see [Adding a library project](add-a-library-project.md).
- To see adding a corresponding console project see [Adding a console project](add-a-console-project.md).
- MiniScaffold uses [Expecto](https://github.com/haf/expecto) for testing.  See the [Expecto documentation](https://github.com/haf/expecto#testing-hello-world).
- [Unit testing best practices with .NET Core and .NET Standard](https://docs.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices)
