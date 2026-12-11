---
title: Use code coverage
category: How To Guides
categoryindex: 1
index: 800
---

# Use code coverage

Use this guide in a repository that a MiniScaffold template generates.
The tests use [AltCover](https://github.com/SteveGilham/altcover) to collect coverage.
[ReportGenerator](https://github.com/danielpalme/ReportGenerator) builds an HTML report from the coverage files.
The root MiniScaffold repository has no `GenerateCoverageReport` target.

## Generate the report in a library repository

1. Open a terminal in the repository root.
2. On macOS or Linux, run this command:

    [lang=bash]
    ./build.sh GenerateCoverageReport

3. On Windows, run this command:

    [lang=powershell]
    .\build.cmd GenerateCoverageReport

The target runs the tests with coverage.
It then runs ReportGenerator on the `tests/**/coverage*.xml` files.
The report is in `docs/coverage/`.
Open `docs/coverage/index.html` in a browser to view the report.

To enable coverage in a normal library build, set `ENABLE_COVERAGE`:

    [lang=bash]
    ENABLE_COVERAGE=1 ./build.sh

## Generate the report in a console repository

Coverage is on by default in a generated console repository.
Run the default build:

    [lang=bash]
    ./build.sh

The build runs the tests with coverage and then builds the report in `docs/coverage/`.
Open `docs/coverage/index.html` in a browser to view the report.

To turn coverage off, set `DISABLE_COVERAGE`:

    [lang=bash]
    DISABLE_COVERAGE=1 ./build.sh
