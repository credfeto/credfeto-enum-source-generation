# .NET Instructions

> Load when: any `.csproj`, `.sln`, or `.slnx` file is present.

[Back to Global Instructions Index](index.md)

## NuGet Configuration (MANDATORY)

- Never modify `nuget.config`; it is managed by the repo owner, not by AI.
- Before searching for or adding a package, check which sources are actually configured: `dotnet nuget list source`. Use those sources for lookups rather than assuming nuget.org, since they may include a private feed, proxy, or mirror.
- Look up a package's available versions with the `package_versions` [build-dotnet MCP tool](#build-dotnet-mcp-tools-mandatory), which queries the configured sources. This applies to MSBuild SDK packages in `global.json` too. Ask for pre-release versions (the tool's pre-release option) only when the task explicitly needs a pre-release, because release versions are the default choice.
- Never fetch nuget.org URLs (`curl`, `WebFetch` or any HTTP call to `api.nuget.org`) and never pass `--source` pointing at nuget.org, because that skips the configured feeds: packages that exist only on the private feed look missing, and the versions shown may not be the ones restore can use.

## NuGet Restore Dependency Errors (MANDATORY)

Restore errors `NU1603` and `NU1605` are dependency problems in the repository, not package-feed or infrastructure failures: fix them in your own PR and never add `Blocked` for them. Search the knowledge base for the error code before attempting the fix, and add or update the note once it is fixed, as [Tooling Problems](learnings.instructions.md#tooling-problems-search-first-record-every-fix-mandatory) requires, because fixes for them are recorded there.

- `NU1603` (`<Pkg> X depends on <Dep> (>= A) but <Dep> A was not found ... B was resolved instead`) and `NU1901` to `NU1904` (`Package <Dep> X has a known <severity> severity vulnerability`): a package version missing from the feed, or a vulnerable transitive version, means the dependency chain needs updating to its latest versions, not pinning at the old one, because the latest releases depend on versions the feed has and carry the security fixes:
  - Find the direct `PackageReference` that pulls the chain in, because `<Pkg>` or `<Dep>` may itself be transitive (for example `Microsoft.CodeAnalysis.CSharp` pulled in by `Credfeto.Exceptions.SourceGenerator`). Update that direct reference to its latest version first, then restore again.
  - Only if that does not clear the error or warning, add a direct `PackageReference` to `<Dep>`. For `NU1603`, use its latest version, never below the resolved version B, because an older pin only brings the error back. For `NU1901` to `NU1904`, use a patched version and add it only to the project that reports the warning, because a pin anywhere else forces the version on projects that do not need it.
  - Never add a `NuGetAuditSuppress` ([NuGet Vulnerability Suppression](#nuget-vulnerability-suppression)) in place of these steps, because a suppression hides a vulnerability that an update fixes.
  - When the version chosen would be a pre-release and a stable release later in SemVer order exists (for example `5.9.0` after `5.9.0-1.26328.17`), use the latest such stable release, in the same way as the [stable-over-pre-release rule](git-rebasing.instructions.md#stable-over-pre-release); otherwise use the latest version, pre-release included. Never move to a stable release below the version already referenced or, for the `NU1603` `<Dep>` pin, below the resolved version B, because that is a downgrade that brings the error back.
  - Comment on the PR naming the missing package version (`<Dep> A`) for `NU1603`, or the vulnerable package version and its advisory for `NU1901` to `NU1904`, and the update made, so a reviewer can see why a package changed.
- `NU1605` (`Detected package downgrade: <Dep> from <newer> to <older>`): a direct reference to `<Dep>` is lower than the version a dependency now needs. Raise the direct reference to `<newer>`. A direct reference to a package that is also a transitive dependency (such as `System.Security.Cryptography.Pkcs`) is usually a security pin over a vulnerable transitive version: raise it, never remove it, because removing it brings the vulnerable version back.
- After the fix, run the `restore` and `build` [build-dotnet MCP tools](#build-dotnet-mcp-tools-mandatory) again and confirm the error or warning is gone and no new `NU1901` to `NU1904` warning appears.

## Running .NET Tools (MANDATORY)

- Invoke the dotnet tools no MCP tool covers via `dotnet <toolname>` (e.g. `dotnet buildversion`).
- Change `CHANGELOG.md` with the [`changelog` MCP tools](changelog.instructions.md#changelog-mcp-tools) when the server lists them; run `dotnet changelog` only as their fallback, never both ways for one operation.
- Run `FunFair.BuildCheck`, `cscleanup` and `reportgenerator` only through the [build-dotnet MCP tools](#build-dotnet-mcp-tools-mandatory), never as `dotnet <toolname>`, `dotnet tool run <toolname>` or a bare `buildcheck`, because the agent container denies those commands.
- Never search for the tool binary, add it to `PATH`, or invoke it directly as `~/.dotnet/tools/toolname` or similar.

## build-dotnet MCP Tools (MANDATORY)

The `build-dotnet` MCP server runs the repository's .NET builds, tests, coverage and checks as jobs, with the arguments the repository's pre-commit and CI use, and keeps each job's full log. Its tool list follows the repository: it lists a tool only when the repository has something for it to run (for example `test` and `coverage` only when there is a unit test project), and it updates the list when projects are added or removed.

- **P1.** **Use the MCP tools for every build, test, coverage, format and check run.** The raw commands they replace are denied in the agent container, so a raw run is refused, never a fallback:

  | Task | MCP tool | Denied raw command |
  | ---- | -------- | ------------------ |
  | Restore packages | `restore` | `dotnet restore` |
  | Build the solution | `build` | `dotnet build`, `dotnet clean` |
  | Run the unit tests | `test` | `dotnet test` |
  | Collect coverage | `coverage` | `dotnet test ... -- --coverage`, `dotnet reportgenerator` |
  | Run `FunFair.BuildCheck` | `buildcheck` | `dotnet buildcheck` |
  | Format changed files | `cleanup` | `dotnet cscleanup`, `dotnet format` |
  | Look up package versions | `package_versions` | `dotnet package search` |
  | Full pre-commit build and test | `buildtest` | none, but run the repository's `buildtest` script through this tool |

  `dotnet tool run` of `buildcheck`, `cscleanup`, `reportgenerator`, `dotnet-format` or `csharpier` is denied too. Changelog work, linting included, goes through the separate `changelog` MCP server's tools, with `dotnet changelog` available only as their fallback (see [changelog.instructions.md](changelog.instructions.md#changelog-mcp-tools)). The dotnet commands no MCP tool covers stay available: `dotnet buildversion`, `dotnet pack`, `dotnet publish`, `dotnet run`, `dotnet nuget list source` and the other `dotnet nuget` commands. They follow every rule in this file and in [Never Truncate Test/Commit Commands](task-workflow.instructions.md#never-truncate-testcommit-commands-mandatory).
- **P2.** **A role without the build-dotnet tools delegates the task.** A session that has no build-dotnet tools because its role is not granted them (the Orchestrator) hands the build, test, coverage or check to the role that has them (Code Tester for tests and coverage), because the raw commands are denied there too.
- **P3.** **When the server is not connected, stop and report it.** If no build-dotnet tools are available in a role that is granted them, the server failed to start or connect: stop the task, comment on the issue or PR that the build-dotnet MCP server is not connected, and add `Blocked`. Never work around it with a raw command or a script that runs one, because the raw commands are denied and a workaround hides the broken setup.
- **P4.** **A tool the server does not list has nothing to run.** When the server is connected but does not list the tool for a task, the repository has nothing for that tool (for example no unit test project means no `test` or `coverage` tool); say so in your report instead of composing a command.
- **P5.** **A job's `job_result` is the result.** Do not repeat a build, test, coverage or check job to confirm it. An MCP job is a long-running command for [One Long-Running Command at a Time](task-workflow.instructions.md#one-long-running-command), and the server itself runs only one job at a time.
- **P6.** **Wait for a job with `job_result`, never by polling `job_status`.** Every tool except `detect`, `package_versions`, `job_status` and `job_result` starts a job and returns its id at once. Call `job_result` with that id: it waits up to 240 seconds for the job to finish and then returns its outcome, sending progress while it waits. Call `job_result` again only while the `state` it returns is `running`. `job_status` is a single look at which step a job is on; never call it in a loop, and never put a shell wait or `sleep` around either call, because the server already does the waiting. Judge the job by `job_result`'s per-step exit codes, test counts and failing tests. A job is not a background shell command: do not wait for it with [`cfwf-task-wait`](task-workflow.instructions.md#cfwf-task-wait) or a completion notification.
- **P7.** Before handing back, wait for every job you started to finish, as [Finishing background work before handing back](task-workflow.instructions.md#background-command-wait) requires for background commands.

## Pre-Work Repository Health Check (MANDATORY)

The [Pre-Work Baseline Check](git.instructions.md#pre-work-baseline-check-mandatory-before-starting-any-work) applies to every language and says when it runs (a fresh branch from `main`, or as the final step after a rebase; never when resuming an existing branch that needed no rebase). In a .NET repository, run it as follows:

- **P1.** Find the solution file (prefer `*.slnx` over `*.sln`; look in the repo root and `src/`).
- **P2.** Run the `buildcheck` [build-dotnet MCP tool](#build-dotnet-mcp-tools-mandatory).
- **P3.** If it fails:
  - Fix all reported issues. If a fix is a package change (adding, changing, or removing a package reference), follow [Conflict Resolution: Pre-Commit/Component-Tool-Mandated Package Changes](packages.instructions.md#conflict-resolution-pre-commitcomponent-tool-mandated-package-changes-mandatory) instead of automatically treating it as a new package request requiring approval-and-wait; that section still falls back to approval-and-wait if its own security review finds a genuine blocker.
  - Verify with the `build` and `test` MCP tools.
  - Commit the fixes with a conventional commit message and push.
  - Only proceed with the original work once buildcheck passes cleanly.
- **P4.** If buildcheck still fails after all fixing attempts:
  - For an issue: add a comment and label it `Blocked`; do not start work.
  - For a PR: comment on the PR and label it `Blocked`; do not continue work.

## Build and Test Before Commit (MANDATORY)

Build and test before every commit with the `build` and `test` [build-dotnet MCP tools](#build-dotnet-mcp-tools-mandatory); see [git.instructions.md](git.instructions.md#build-and-test-verification-mandatory-before-any-commit-or-push).

## Identifying Test Projects (MANDATORY)

A project is a test project **only** if its assembly name ends with one of these suffixes:

| Suffix | Type |
| ------ | ---- |
| `.Tests` | Unit tests |
| `.Integration.Tests` | Integration tests |
| `.Benchmark.Tests` | Benchmarks |

**Rules that must never be broken:**

- **Never** use "contains 'Test'" in a project name as a heuristic; a project named `*.TestHarness`, `*.Tests.Mocks`, or `*.Tests.Common` is NOT a test project.
- **Never** run the tests of a `*.Benchmark.Tests` project (never name one as the `test` tool's project) and never `dotnet run` one; BenchmarkDotNet performs real measurements that take hours and spawn dozens of build processes. CI handles benchmarks; never run them manually.
- **Never** name a project as a test target if its csproj contains `<IsTestProject>false</IsTestProject>` or `<IsTestingPlatformApplication>false</IsTestingPlatformApplication>`.
- **Do not** rely on `OutputType` or the project SDK as a discriminator; with Microsoft.Testing.Platform, legitimate test projects also use `OutputType=Exe`, and some test projects use `Microsoft.NET.Sdk.Web`.
- **Always** verify `IsTestingPlatformApplication` in the csproj: this is the property `dotnet test` in .NET 10 uses for discovery, not `IsTestProject`. The naming convention and `IsTestingPlatformApplication` are the only reliable signals.

Test support libraries (e.g. `*.Tests.Mocks`, `*.Tests.Common`) exist to be referenced by test projects. They are **not** test projects themselves and must never be targeted for test runs.

A fuzz harness project (`<AssemblyName>.Fuzz`) is a console application, **not** a test project: never name it as a test or coverage target, and run it only as [Property-Based and Fuzz Testing](#property-based-and-fuzz-testing-mandatory) describes.

### Setting Up a Test Support Library (MANDATORY)

When a project is a test support library (provides mocks, helpers, or base types for test projects) but is **not** itself a test runner, it must have all four of the following properties set explicitly:

```xml
<IsTestProject>false</IsTestProject>
<IsTestingPlatformApplication>false</IsTestingPlatformApplication>
<UseMicrosoftTestingPlatformRunner>true</UseMicrosoftTestingPlatformRunner>
<TestingPlatformDotnetTestSupport>true</TestingPlatformDotnetTestSupport>
```

It must also import `UnitTests.props` (a temporary workaround required by `FunFair.BuildCheck`; drop it once `FunFair.BuildCheck` no longer requires the import):

```xml
<Import Project="$(SolutionDir)UnitTests.props" Condition="Exists('$(SolutionDir)UnitTests.props')" />
```

- `IsTestProject=false`: tells `FunFair.BuildCheck` this is not a test project; without it, buildcheck errors because a project referencing test packages that lacks this flag is expected to be a test runner.
- `IsTestingPlatformApplication=false`: overrides the implicit `true` set by `FunFair.Test.Common`, xunit, and similar packages; without it, `dotnet test` on .NET 10 attempts to run the project as an executable and fails because `OutputType=Library`.
- `UseMicrosoftTestingPlatformRunner=true`: required by `FunFair.BuildCheck` for any project that references test packages, even when `IsTestProject=false`.
- `TestingPlatformDotnetTestSupport=true`: required by `dotnet buildcheck` for any project that references test packages (e.g. `xunit.v3.extensibility.core`, `FunFair.Test.Common`), even when `IsTestProject=false`; without it, buildcheck reports `Should specify TestingPlatformDotnetTestSupport as true`.

These projects keep `OutputType=Library`.

## Code Coverage (MANDATORY)

Collect coverage with the `coverage` [build-dotnet MCP tool](#build-dotnet-mcp-tools-mandatory) and read the figures from its `job_result`. It measures one unit test project at a time with Microsoft.Testing.Platform's code coverage extension, writes each project's Cobertura file to `coverage/<AssemblyName>.coverage.cobertura.xml`, and reports per-assembly and Overall line coverage, so each assembly's figure comes from its own tests only. A successful run also writes `COVERAGE.md`: with `project: all` the whole .NET section, with one project only that assembly's row and the Overall (.NET) row. Only the [coverage ratchet](coverage-ratchet.instructions.md#committed-coverage-file-mandatory) commits that file; restore it after any other run.

**Only unit test projects (`<AssemblyName>.Tests`) are measured for coverage**; see [Identifying Test Projects](#identifying-test-projects-mandatory) for the authoritative definition. These are never measured:

- `<AssemblyName>.Integration.Tests`: integration tests inflate coverage numbers and test external dependencies, not isolated units.
- `<AssemblyName>.Benchmark.Tests`: benchmarks are not functionality tests and must never be included in coverage runs.
- `<AssemblyName>.Fuzz`: a fuzz harness is not a test project, and its time-boxed runs reach different code on every run. Property-based tests live in the unit test project and are measured with it.

`UnitTests.props` **must** contain the coverage extension package. If it is missing, stop and demand it is added:

```xml
<PackageReference Include="Microsoft.Testing.Extensions.CodeCoverage" Version="*" />
```

Do not install `coverlet.collector`, `coverlet.msbuild`, or any VSTest data collector; they do not work with Microsoft.Testing.Platform. Do not switch to `dotnet-coverage` or any wrapper tool. If coverage is still not collected, verify that `UnitTests.props` is imported by the test project and that `Microsoft.Testing.Extensions.CodeCoverage` is present.

### Specific Coverage Rules (MANDATORY)

- If a source generator is used then it is because we **WANT** the source generated version. Don't turn it off to get 100% code coverage. Source-generated code (classes decorated with `[GeneratedCode]`) should be excluded from coverage measurements; it is considered tested by the generator's author, not by us.
- For methods whose success-path requires live infrastructure (database connections, network sockets, file handles), follow the [Infrastructure-Dependent Success Paths](code-quality.instructions.md#infrastructure-dependent-success-paths) guidance in `code-quality.instructions.md`; do not suppress PH2140 or add `[ExcludeFromCodeCoverage]`.

## Source-Generated Logging

- Prefer `LoggerMessage` source generators over runtime string-based logging: faster, allocation-free, and compile-time structured.
- Logging methods must be in a dedicated `internal static` class:
  - Placed in a `LoggingExtensions` sub-namespace relative to the class it serves.
  - Named `<ClassName>LoggingExtensions` (e.g. `FooLoggingExtensions` for `Foo`).
- Guard a log call with `if (logger.IsEnabled(<level>))` when any of its arguments is a method call (`.ToString()`, `Stopwatch.GetElapsedTime(...)`, `timer.Successful().TotalMilliseconds`), because C# evaluates the arguments before the generated method's own `IsEnabled` check runs, so the work is done even when the level is disabled (CA1873). Arguments that are plain property or field reads (`algorithm.AlgorithmName`, `network.Name`) need no guard, and CA1873 does not fire on them.
- Put that guard in the logging extensions class, not in the calling code: a `public` method takes the cheap value (a `SimpleExecutionTimer`, or the typed value such as an `AccountAddress` rather than a pre-built `string`), checks `IsEnabled`, and only then computes the expensive part and calls a `private` `[LoggerMessage]` method of the same name that takes the computed value. Callers then log unconditionally and business logic carries no guards. See [Source-Generated Logging with Guards](dotnet.examples.md#source-generated-logging-with-guards).
- Keep `this ILogger<T> logger` as the first parameter of that private method, even though it is private, because FFS0020 (which otherwise requires such parameters to be last, as it does for `CancellationToken`) exempts an extension-style logger parameter. Call it with dot syntax (`logger.LogX(...)`), not as `LogX(logger, ...)`, because CA1873 only recognises the `IsEnabled` guard around a dot-syntax call.
- `[Conditional("DEBUG")]` removes the call itself from every non-DEBUG build, including Release and CI. Pair it with `LogLevel.Debug` only for development-only diagnostics whose arguments are values the method uses anyway, because a local that exists only to feed the call (a timer or `Stopwatch` started earlier) is left unused in Release and fails the build under `TreatWarningsAsErrors`. For diagnostics that must survive into Release, such as those for diagnosing a hang in CI or production, use `LogLevel.Information` without `[Conditional]`. General level choice is in [Log Levels](logging.instructions.md#log-levels).
- Where the project already references `FunFair.Common`, time elapsed-time logging with `FunFair.Common.Metrics.ExecutionTimer.Start()` and `SimpleExecutionTimer.Successful()` rather than raw `Stopwatch.GetTimestamp()`/`GetElapsedTime()`, because those metrics types are the shared convention in those repos.

## Asynchronous Code

See [code-quality.instructions.md](code-quality.instructions.md) for general async rules. .NET-specific:

- Prefer `ValueTask`/`ValueTask<T>` over `Task`/`Task<T>`: avoids heap allocations on synchronous-completion paths.
- Only use `Task`/`Task<T>` where `ValueTask` is unsupported or the method always completes asynchronously.

## Cancellation

- All async methods must accept and pass down a `CancellationToken`.
- Never create a new `CancellationToken` when one has been provided, unless combining with a timeout via `CancellationTokenSource.CreateLinkedTokenSource`.
- Prefer overloads that accept a `CancellationToken`.
- Do not pass `CancellationToken.None` without explicit documented reason.

## HTTP Clients (MANDATORY)

- Production code obtains `HttpClient` only through `IHttpClientFactory`: register a typed or named client with `AddHttpClient` and attach retry and resilience behaviour as policies on that registration. Never write `new HttpClient(...)` or keep a static or shared `HttpClient` instance, because the factory pools and recycles handlers (avoiding socket exhaustion and stale DNS), configures handlers in one place, and adds request logging and policies to every client it creates.
- Tests may construct an `HttpClient` around a fake `HttpMessageHandler` and return it from a mocked `IHttpClientFactory`; see [FunFair.Test.Infrastructure](#funfairtestinfrastructure) for `MockCreateClientWithResponse`.

## Project and Solution Structure

`FunFair.BuildCheck` is an org-owned package; see [dotnet-owned-packages.instructions.md](dotnet-owned-packages.instructions.md) for the GitHub source repository.

- All projects must be added to the solution file (`.slnx` or `.sln`).
- All projects must pass `FunFair.BuildCheck` before committing: run the `buildcheck` [build-dotnet MCP tool](#build-dotnet-mcp-tools-mandatory).
- If a build fails because `$(SolutionDir)` is undefined (e.g. imports guarded by `Exists('$(SolutionDir)...')` are silently skipped, leading to errors such as `NU5017`), fix it by ensuring the solution's `src/` directory has a `Directory.Build.props` that sets a fallback:

  ```xml
  <Project>
      <PropertyGroup>
          <SolutionDir Condition="'$(SolutionDir)' == ''">$(MSBuildThisFileDirectory)</SolutionDir>
      </PropertyGroup>
  </Project>
  ```

  This makes `$(SolutionDir)` resolve correctly in solution-less build contexts (e.g. BenchmarkDotNet host processes, `dotnet watch`, direct project builds) without changing any project files.

## Source Generator Test Projects

When writing unit tests that directly reference a source generator project via `<ProjectReference>` on .NET 10+, add the following MSBuild target to the test project's `.csproj`:

```xml
<Target Name="RemoveGeneratorNuGetCompileDependencies"
        AfterTargets="ResolveProjectReferences"
        BeforeTargets="ResolveAssemblyReferences">
  <ItemGroup>
    <_ResolvedProjectReferencePaths Remove="@(_ResolvedProjectReferencePaths)"
        Condition="'%(_ResolvedProjectReferencePaths.NuGetPackageId)' != '' And '%(_ResolvedProjectReferencePaths.IncludeRuntimeDependency)' == 'false'" />
  </ItemGroup>
</Target>
```

This prevents the generator's Roslyn NuGet dependencies (e.g. `System.Collections.Immutable 9.0` exported via `GetDependencyTargetPaths`) from appearing alongside the .NET 10 in-box versions in the test project's reference list, which would cause CS1685 ("predefined type defined in multiple assemblies").

## Test Assembly Naming

| Test type | Assembly name pattern |
| --------- | --------------------- |
| Unit tests | `<AssemblyName>.Tests` |
| Integration tests | `<AssemblyName>.Integration.Tests` |
| Benchmarks | `<AssemblyName>.Benchmark.Tests` |

## Test Dependencies

The `FunFair.Test.*` packages are org-owned; see [dotnet-owned-packages.instructions.md](dotnet-owned-packages.instructions.md) for the GitHub source repository.

- All test projects must reference the latest release of `FunFair.Test.Common`.
- All test projects must import the latest release of `FunFair.Test.Source.Generator`.
- All test projects must include `<Import Project="$(SolutionDir)UnitTests.props" Condition="Exists('$(SolutionDir)UnitTests.props')" />`.
- Test fixture classes must derive from `FunFair.Test.Common.TestBase` or one of its derivatives; see the table below for guidance.:

| Test type | Base class |
| --------- | ---------- |
| General unit tests | `TestBase` |
| Dependency injection registration tests | `DependencyInjectionTestsBase` |
| Validator tests | `ComplexValidatorTestBase` |
| Simple validator tests | `ValidatorTestBase` |
| Comparable object type tests | `ComparableObjectTestBase` |
| Comparable value type tests | `ComparableValueTestBase` |
| Equatable object type tests | `EquatableObjectTestBase` |
| Equatable value type tests | `EquatableValueTestBase` |
| Integration tests | `IntegrationTestBase` |
| General unit tests where we want logging | `LoggingTestBase` |
| Value type JSON converters | `JsonConverterStructTestBase` |
| Object type JSON converters | `JsonConverterTestBase` |
| Unit tests where we want to write temp files to disk and have them cleaned up | `LoggingFolderCleanupTestBase` |
| Tests on model binders | `ModelBinderTestsBase` |

## Property-Based and Fuzz Testing (MANDATORY)

This section gives the .NET tools for [Fuzz Testing](code-quality.instructions.md#fuzz-testing-mandatory), which sets the policy: what to cover, the time boxes, and how findings become regression tests. Adding any of these packages follows [Third-Party Packages Require Human Approval](packages.instructions.md#third-party-packages-require-human-approval-mandatory). See [Property-Based Tests](dotnet.examples.md#property-based-tests) and [Fuzz Harness](dotnet.examples.md#fuzz-harness) for examples.

### Property-Based Tests

- Use CsCheck in C#. Use FsCheck in F#, or where a project already uses it, with the FsCheck xunit integration package that matches the project's xunit version.
- Put property tests in the `<AssemblyName>.Tests` project beside the example-based tests, deriving from `TestBase` like any other test, so the `test` and `coverage` [build-dotnet MCP tools](#build-dotnet-mcp-tools-mandatory) run and measure them.
- In CsCheck, build generators from `Gen` combinators (`Gen.Int[0, 100]`, `Gen.String`, `Gen.Select`, `.Array`, `.List`) and run them with `Sample`, passing either an assertion action or a predicate returning `bool`. Keep the default iteration count or pass `iter:`; never pass `time:`.
- A CsCheck failure reports the shrunk input and its seed (`Set seed: "<seed>" or $env:CsCheck_Seed=<seed> to reproduce`). Pass that seed as `seed:` to `Sample` only while fixing, then pin the shrunk input in a `[Fact]` or `[Theory]` regression test and remove the seed.
- In FsCheck, write the property as a `[Property]` method; a failure reports the shrunk counterexample and a replay value to pass as the attribute's `Replay` while fixing, which is removed in the same way.

### Coverage-Guided Fuzzing

- Put each SharpFuzz harness in a separate `<AssemblyName>.Fuzz` console project that references the library under test. It is not a test project, as [Identifying Test Projects](#identifying-test-projects-mandatory) says, so the `test` and `coverage` tools never run or measure it, and it needs no attribute or settings exclusion.
- The harness's `Main` passes a delegate taking the input bytes to `Fuzzer.LibFuzzer.Run`, and catches only the exceptions the code under test documents for invalid input.
- No build-dotnet MCP tool runs a fuzz harness. Run one only with an explicit local instruction or work item that asks for it: publish the harness with `dotnet publish`, instrument the library under test in the publish output with the `sharpfuzz` tool, then run it under `libfuzzer-dotnet` with `-max_total_time=60` and `-artifact_prefix=fuzz/artifacts/`. When the repository has no such instruction, the scheduled CI job described in [Scheduled Fuzz Job](github-workflows.instructions.md#scheduled-fuzz-job) is where the harness runs.
- Reproduce a crash by passing its file to the same `libfuzzer-dotnet` command in place of the corpus folder, then pin the input as a regression test in the `<AssemblyName>.Tests` project.

## Mutation Testing (MANDATORY)

This section gives the .NET tool for [Mutation Testing](code-quality.instructions.md#mutation-testing-mandatory), which sets the policy: the scope, the time box, and how surviving mutants are handled. Adding the tool follows [Third-Party Packages Require Human Approval](packages.instructions.md#third-party-packages-require-human-approval-mandatory). See [Stryker.NET Configuration](dotnet.examples.md#strykernet-configuration) for an example. The commands below are guidance: check them against the Stryker.NET version the repository pins.

- Use Stryker.NET, installed as the `dotnet-stryker` local tool in `.config/dotnet-tools.json` and run as `dotnet stryker` from the solution folder. No [build-dotnet MCP tool](#build-dotnet-mcp-tools-mandatory) runs it. If the agent container refuses `dotnet stryker`, report the refusal verbatim and leave .NET unmeasured; never work around it with another command or a script, and never use it to run the build or the tests for any other purpose.
- Before adopting it, confirm that the pinned Stryker.NET version supports the repository's test runner, Microsoft.Testing.Platform included; if it does not, record that on the work item and do not add the tool.
- Keep its settings in a `stryker-config.json` beside the solution, not on the command line, so every run uses the same settings. List only the `<AssemblyName>.Tests` unit test projects as test projects, never Integration, Benchmark or Fuzz projects, as [Identifying Test Projects](#identifying-test-projects-mandatory) describes.
- Exclude generated code from mutation with negated `mutate` patterns in `stryker-config.json`: `*.g.cs`, `*.g.i.cs` and `*.Designer.cs` files, and any other generated file the report shows being mutated.
- On a work item, run only on the diff with `dotnet stryker --since:origin/main`, so only mutants in changed files are tested. The scheduled full run omits `--since`.
- Read the mutation score and the surviving mutants from the JSON or HTML report Stryker.NET writes under `StrykerOutput/`; the console summary is not a substitute when reporting survivors, because it omits their location and replacement.
- Suppress a mutant that cannot be killed only with a `// Stryker disable once <mutator> : <reason>` comment on the line, giving the reason, as [Surviving Mutants Are Findings](code-quality.instructions.md#surviving-mutants-are-findings) requires; never disable a mutator for the whole project to hide survivors.

## Benchmark Guidance

- For .NET benchmark implementation and threshold assertions, follow [performance.instructions.md](performance.instructions.md#benchmarks-and-optimisation).

## NSubstitute and FunFair.Test.Common Patterns

| Instead of | Use |
| ---------- | --- |
| `Substitute.For<IMyInterface>()` | `GetSubstitute<IMyInterface>()` (static, no `this.`) |
| `Substitute.For<ILogger<MyClass>>()` | `this.GetTypedLogger<MyClass>()` (instance, requires `this.`) |

- Never call `Substitute.For<T>()` in classes deriving from `TestBase` or `DependencyInjectionTestsBase`.
- Remove unused `using NSubstitute;` after replacing all `Substitute.For<>()` calls.
- All instance method calls on `TestBase` (including `GetTypedLogger<T>()`, `GetSubstitute<T>()`, `CancellationToken()`, and custom helpers) require explicit `this.`; IDE0009 is enforced as an error. Static helpers (e.g. `GetSubstitute<T>()`) must remain `static` to avoid this requirement.

## FunFair.Test.*: Prefer Library Code Over Custom Implementations (MANDATORY)

The `FunFair.Test.*` packages in this section are org-owned; see [dotnet-owned-packages.instructions.md](dotnet-owned-packages.instructions.md) for the GitHub source repository.

**Do not write code that FunFair.Test.* already provides.** Before implementing a custom test helper, check what `FunFair.Test.Common` and `FunFair.Test.Infrastructure` offer.

### FunFair.Test.Infrastructure

`FunFair.Test.Infrastructure` is already a transitive dependency of `FunFair.Test.Common`; no explicit `<PackageReference>` is needed. It supplies:

**`MockBase<T>`** (`FunFair.Test.Infrastructure.Mocks`):

As of `FunFair.Test.Common` 6.3.1.2342, `MockBase<T>` was moved from `FunFair.Test.Common.Mocks` to `FunFair.Test.Infrastructure.Mocks`. When upgrading to 6.3.1.2342 or later, update the `using` directive in any file that references `MockBase<T>`:

```csharp
// BEFORE (FunFair.Test.Common < 6.3.1.2342)
using FunFair.Test.Common.Mocks;

// AFTER (FunFair.Test.Common >= 6.3.1.2342)
using FunFair.Test.Infrastructure.Mocks;
```

No new `<PackageReference>` is required; `FunFair.Test.Infrastructure` is already a transitive dependency.

**`HttpClientFactoryExtensions`** (`FunFair.Test.Infrastructure.Extensions`):

Use `MockCreateClientWithResponse` to set up a named `IHttpClientFactory` substitute with a fixed response; do NOT hand-write `GetSubstitute<IHttpClientFactory>()` + `.Returns()` for simple cases:

```csharp
IHttpClientFactory factory = GetSubstitute<IHttpClientFactory>();
factory.MockCreateClientWithResponse(
    clientName: "MyClientName",
    httpStatusCode: HttpStatusCode.OK,
    responseMessage: """{"data":[]}"""
);
```

Overloads accept `string`, typed object (serialised to JSON), or `HttpStatusCode`-only. Use the typed overload when the response is a .NET object to avoid manual serialisation.

**Limitation**: `MockCreateClientWithResponse` sets up one fixed response per named client. For tests that need sequential different responses from the same client, use `NSubstitute`'s `.Returns()` with a delegate or a custom `HttpMessageHandler`.

### General rule

If `FunFair.Test.Common` or `FunFair.Test.Infrastructure` provides a helper for a pattern you are about to write from scratch, use the library version. Examples of patterns NOT to reinvent:

- Custom `ILogger<T>` mocks → `this.GetTypedLogger<T>()`
- Custom `TimeProvider` fakes → `MockDateTimeSources` (`Past`, `Future`, `AdvancingDateTimeUseWithCaution`) from `FunFair.Test.Infrastructure`
- Custom `IHttpClientFactory` setups → `MockCreateClientWithResponse`

## Constructor-Bypassing Instantiation (MANDATORY)

Never use `RuntimeHelpers.GetUninitializedObject` or `FormatterServices.GetUninitializedObject` to get an instance of a type you cannot construct or mock. Follow [Obtaining Instances of Types You Cannot Construct or Mock](code-quality.instructions.md#obtaining-instances-of-types-you-cannot-construct-or-mock-mandatory) instead: look for a [real way to build it](code-quality.instructions.md#unconstructable-type-existing-path), [check the org test libraries](code-quality.instructions.md#unconstructable-type-library-helpers), and otherwise [ask the human](code-quality.instructions.md#unconstructable-type-ask) and [wait for the answer](code-quality.instructions.md#unconstructable-type-wait).

## xunit Assertion Patterns

- `Assert.Single(collection)` returns the single element; capture it directly instead of asserting then indexing:

  ```csharp
  // WRONG
  Assert.Single(collection);
  var item = collection[0];

  // CORRECT
  var item = Assert.Single(collection);
  ```

- `Assert.NotNull(result)` returns the collect element; capture it if it is going to be used later in the test body:

  ```csharp
  // WRONG (Object)
  Assert.NotNull(result);
  Assert.Equals("Hello World", result.Name);

  // CORRECT
  var itemResult = AssertReallyNotNull(result);
  Assert.Equals("Hello World", itemResult.Name);


  // WRONG (Value Type)
  Assert.NotNull(result);
  Assert.Equals("Hello World", result.Value!.Name);

  // CORRECT
  var itemResult = AssertReallyNotNull(result);
  Assert.Equals("Hello World", itemResult.Name);
    ```

## DI Setup Test Patterns

Use `AddMockedService<T>()` in tests deriving from `DependencyInjectionTestsBase`; see [dotnet.examples.md](dotnet.examples.md) for `AddMockedService` and `IOptions` patterns.

- Never create concrete no-op inner classes to satisfy DI mocking.
- `GetSubstitute<T>()` is safe in `static` Configure methods.

## Naming Conventions

| Identifier | Convention | Example |
| ---------- | ---------- | ------- |
| Private constants (`const`) | `UPPER_SNAKE_CASE` | `private const int MAX_RETRY_COUNT = 3;` |
| Enum members | `UPPER_SNAKE_CASE` | `NO_REFERRER_WHEN_DOWNGRADE` |
| Private instance fields | `_camelCase` | `private readonly string _emailAddress;` |
| Private static readonly fields | `PascalCase` | `private static readonly Regex HostRegex = ...;` |
| Public/internal constants (`const`) | `PascalCase` | `public const int MaximumStringLength = 255;` |
| Public/internal properties | `PascalCase` | `public int PageSize { get; }` |
| Public/internal methods | `PascalCase` | `public bool TryParse(...)` |
| Local variables | `camelCase` | `int retryCount = 0;` |
| Method parameters | `camelCase` | `void Method(int retryCount, ...)` |
| Interfaces | `IPascalCase` | `IHostedBackgroundService` |
| Type parameters (generics) | `TPascalCase` | `<TKey, TValue>` |

## String Comparison

`FunFair.CodeAnalysis` is an org-owned package that enforces FFS rules in this section; see [dotnet-owned-packages.instructions.md](dotnet-owned-packages.instructions.md) for the GitHub source repository.

- Prefer `StringComparer.<type>.Equals(x, y)` over `string.Equals(x, y, StringComparison.<type>)`, enforced by FFS0050.
- This applies to all `StringComparison` variants (`Ordinal`, `OrdinalIgnoreCase`, etc.).
- Do not use `StringComparison.InvariantCulture`, `StringComparison.InvariantCultureIgnoreCase`, `StringComparison.CurrentCulture`, or `StringComparison.CurrentCultureIgnoreCase`, enforced by FFS0045 to FFS0048.

## Source File Organisation

- One type per file: class, record, struct, interface, or enum.
- File name must match the type name exactly (e.g. `FooBar.cs` for `class FooBar`).
- Collection literals and initialisers follow [List Sort Order Comments](code-quality.instructions.md#list-sort-order-comments-mandatory); MSBuild project files are exempt from it.

## Data Types: Prefer Records over Classes

Use a positional `record` (or `readonly record struct`) instead of a hand-written data class wherever the type is a pure carrier of data with no behaviour.

```csharp
// WRONG: hand-written data class
public sealed class GlobalJsonInfo
{
    public GlobalJsonInfo(string? sdkVersion, string? rollForward, bool? allowPrerelease)
    {
        this.SdkVersion = sdkVersion;
        this.RollForward = rollForward;
        this.AllowPrerelease = allowPrerelease;
    }

    public string? SdkVersion { get; }
    public string? RollForward { get; }
    public bool? AllowPrerelease { get; }
}

// CORRECT: positional record
[DebuggerDisplay("SdkVersion={SdkVersion}, RollForward={RollForward}, AllowPrerelease={AllowPrerelease}")]
public sealed record GlobalJsonInfo(string? SdkVersion, string? RollForward, bool? AllowPrerelease);
```

- Always add `[DebuggerDisplay("...")]` showing all key properties (see [Debugger Diagnostics](#debugger-diagnostics)).
- If the type is a pure value (no identity semantics, small, immutable) prefer `readonly record struct` over `record class`.
- If the target framework does **not** support records (e.g. `netstandard2.0`), continue using a `class` or `struct`, but manually implement everything a record would provide: a constructor that sets all properties, read-only auto-properties, `Equals`, `GetHashCode`, `ToString`, and `IEquatable<T>`.

## Value Types (struct / record struct)

- Prefer `struct` or `record struct` over `class` for small, short-lived, immutable data, avoids heap allocations.
- Use `struct` when: the type is logically a value (not an identity), is generally small, and is frequently created/discarded.
- Prefer `readonly struct` or `readonly record struct` to enforce immutability and enable compiler optimisations.
- Avoid mutable structs; unexpected copy semantics cause subtle bugs.
- Do not use `struct` for types that need inheritance or will be boxed frequently.

## Exception Classes

`Credfeto.Exceptions.SourceGenerator` is an org-owned package; see [dotnet-owned-packages.instructions.md](dotnet-owned-packages.instructions.md) for the GitHub source repository.

Use `Credfeto.Exceptions.SourceGenerator` to define exception types; it generates all required constructors automatically.

- **P1.** Add the package to the project (analyzer only, not a runtime dependency):

  ```xml
  <PackageReference Include="Credfeto.Exceptions.SourceGenerator" Version="0.0.1.30" PrivateAssets="All" ExcludeAssets="runtime" />
  ```

- **P2.** Declare the exception as a `sealed partial class` with a `[Description]` attribute for the default message:

  ```csharp
  [Description("Default message")]
  public sealed partial class MyException : Exception;
  ```

- When code raises an exception, throw a project-defined exception type generated with `Credfeto.Exceptions.SourceGenerator`, named for the specific failure (for example `DatabaseConfigurationIncompleteException`).
- Do not force a failure into a framework exception whose meaning does not match it (for example `InvalidOperationException`, `ArgumentException` or `Exception`).
- Throw a framework exception only where it genuinely matches the contract, for example `ArgumentNullException` or `ArgumentOutOfRangeException` for argument validation at a public API boundary, or `NotSupportedException` for an unsupported operation.
- Adding `Credfeto.Exceptions.SourceGenerator` to a project to follow this rule needs no separate package approval.
- Existing code that throws an ill-fitting framework exception need not be changed opportunistically, but code review flags any new code that does.
- Always use the **latest stable release** of `Credfeto.Exceptions.SourceGenerator`.
- Never hand-write exception constructors when this generator is available.
- Apply the same rule to any project that already defines exceptions: add the package and convert existing hand-written exception classes to `partial`.

## Debugger Diagnostics

- All value types (`struct`, `record struct`, records with positional parameters) must have `[DebuggerDisplay("...")]` showing key fields.
- All configuration/options classes must have `[DebuggerDisplay("...")]` showing key properties.

## Time Abstraction

- Use `System.TimeProvider` (.NET 8+) for all time abstractions.
- Never use `Credfeto.Date.ICurrentTimeSource` or `FunFair.Common.Services.IDateTimeSource`; these are obsolete.
- In tests, always obtain a time provider from `MockDateTimeSources` (`Past`, `Future`, `AdvancingDateTimeUseWithCaution`); each returns a `FakeTimeProvider`, so call `Advance()`/`SetUtcNow()` on it to move the clock. Never construct `FakeTimeProvider` directly and never roll a custom mock.
- Do not add an explicit `Microsoft.Extensions.TimeProvider.Testing` PackageReference to test projects; it arrives transitively via `FunFair.Test.Infrastructure`.

### Test Date Values (MANDATORY)

Never use hardcoded literal dates (e.g. `new DateTime(2024, 1, 1)`) in tests. Use the `MockDateTimeSources` helpers instead:

| Scenario | Use |
| -------- | --- |
| A date in the past | `MockDateTimeSources.Past` |
| A date in the future | `MockDateTimeSources.Future` |
| A date that advances over time (use sparingly) | `MockDateTimeSources.AdvancingDateTimeUseWithCaution` |

- `MockDateTimeSources.AdvancingDateTimeUseWithCaution` auto-advances the clock by one day on each read (not wall-clock time); only use it when the test genuinely requires time to move on its own. Prefer `Past` or `Future` for all other cases.

## Conditional Compilation and Dead Code

A project's **target set** is every target framework it builds, judged per project rather than per repo, because each project compiles only for the frameworks it builds.
Read the target set from the evaluated MSBuild properties (for example `dotnet msbuild <project> -getProperty:TargetFrameworks -getProperty:TargetFramework`), not only from the `<TargetFramework>`/`<TargetFrameworks>` element in the `.csproj`, so that frameworks set in `Directory.Build.props` or an imported `.props` file are included.
Where a condition adds a framework only in some environments (such as only on Windows or only in CI), that framework is part of the target set.
Because the evaluated properties reflect only the current host environment, also read every conditional `TargetFramework`/`TargetFrameworks` element in the project and in imported `.props`/`.targets` files, and take the union of all of them as the target set.
Any guard, condition, file or package whose outcome is identical for every framework in the target set is dead structure: it can never take its other path, so it only adds noise and untested branches.
Collapse it to the single surviving path.
A guard whose outcome differs for any framework in the target set is live and stays unchanged, such as `NET8_0_OR_GREATER` in a project targeting `net6.0;net8.0`.
The test applies across framework families too: in a project targeting `netstandard2.0;net8.0` or `net48;net8.0`, `NET8_0_OR_GREATER` is false for the `netstandard2.0` or `net48` build, so the guard and its fallback stay.
A project's **supported floor** is the lowest framework in its target set, and is defined only when every framework in the target set is .NET 5 or later.
A project that also targets .NET Standard, .NET Framework or .NET Core 3.1 or earlier has no supported floor, so judge each guard against each framework in its target set individually rather than against a floor.

Preprocessor guards (`#if`, `#elif`, `#else`):

- A symbol defined for every framework in the target set, or the negation of a symbol defined for none of them, is always true: remove the directive, keep the body, and delete the `#else` branch and its fallback implementation.
  For example `NETx_0_OR_GREATER` with `x` at or below the floor, `NET` when every target is .NET 5 or later, `NETCOREAPP` when every target is .NET Core or later, and exact `NETx_0` when `netx.0` is the only framework in the target set (such as `NET8_0` in a project targeting only `net8.0`).
- A symbol defined for none of the frameworks in the target set, or the negation of a symbol defined for every one of them, is always false: remove the whole block including its body.
  For example `#if !NETx_0_OR_GREATER` with `x` at or below the floor, `NETx_0_OR_GREATER` with `x` above the highest framework in the target set (such as `NET10_0_OR_GREATER` in a project targeting only `net8.0`), exact `NETx_0` for any version not in the target set, whether below or above the floor (such as `NET7_0` in a project targeting `net6.0;net8.0`), `NETSTANDARD*` when the target set has no .NET Standard target, and `NETFRAMEWORK`/`NET4*` when the target set has no .NET Framework target.
- Collapse an `#if`/`#elif`/`#else` chain to the one branch that survives, without any directive around it.

Fallback source files:

- Delete source files that exist solely as fallback implementations for frameworks below the floor or not targeted (e.g. files named `*.net6.cs`, `*.netstandard2.0.cs` or `*SourceGenerated.net6.cs`, such as a hand-written `new Regex(...)` fallback for the `[GeneratedRegex]` source generator once the floor is .NET 7 or later).
- Remove any `<Compile Remove="..."/>`/`<Compile Include="..."/>` items that existed only to switch those files in or out.

MSBuild conditions in `.csproj`, `Directory.Build.props` and `Directory.Build.targets`:

- Apply the same always-true/always-false test to `Condition` attributes on `PropertyGroup`, `ItemGroup`, `PackageReference`, `Compile` and similar elements, including comparisons against `$(TargetFramework)` and `$([MSBuild]::IsTargetFrameworkCompatible(...))` calls.
  Unwrap an always-true condition (keep the element, drop the `Condition`); delete an element whose condition is always false.
- In a project whose evaluated `TargetFrameworks` property (`dotnet msbuild <project> -getProperty:TargetFrameworks`) is non-empty, however many frameworks it lists (a single `<TargetFrameworks>net8.0</TargetFrameworks>` counts), or a shared file imported by any such project, MSBuild also evaluates an outer (cross-targeting) build in which `$(TargetFramework)` is empty, and restore and pack run in that build, so judge a condition that reads `$(TargetFramework)` against that empty value as well as against every framework in the target set.
  Such a condition is always true only when it is also true with `$(TargetFramework)` empty: `$([MSBuild]::IsTargetFrameworkCompatible('$(TargetFramework)', 'net8.0'))` in a project targeting `net8.0;net9.0` is true for every framework in the target set but not in the outer build, so it stays, because unwrapping it would apply its items and properties to restore and pack as well and can change the package's dependency groups.
  A condition that exists only to exclude the outer build, such as `'$(TargetFramework)' != ''`, is live for the same reason and stays unchanged.
- A shared `Directory.Build.props`/`.targets` file, or any `.props`/`.targets` file imported explicitly, applies to every project that imports it, including projects outside its directory, so judge its conditions against the union of the target sets of all those projects, not just the one being edited.
  A condition in that file is dead only when its outcome is identical for every framework in that union, so `'$(TargetFramework)' == 'netstandard2.0'` stays live when one importing project targets `netstandard2.0` even though every other importing project targets `net8.0`.

Runtime framework-version checks:

- Collapse a runtime version check to its surviving path only when the project has a supported floor and the check is a lower bound at or below that floor, because roll-forward lets an app run on any runtime at or above its target framework, so the floor fixes only that the runtime is at least the floor: for example `Environment.Version.Major >= 8`, or a version parsed from `RuntimeInformation.FrameworkDescription` compared the same way, is always true with a floor of .NET 8 or later.
- Leave equality and upper-bound checks (such as `Environment.Version.Major == 8` or `Environment.Version.Major < 9`), and lower bounds above the floor, in place: a newer runtime the app rolls forward to can change their outcome.
- Collapse `RuntimeFeature.IsSupported(...)` only for a feature constant that every runtime at or above the floor always reports as supported and that no publish option or runtime configuration can switch off, such as `RuntimeFeature.IsSupported(RuntimeFeature.DefaultImplementationsOfInterfaces)` with any supported floor.
- Leave dynamic-code, AOT and trimming checks (`RuntimeFeature.IsDynamicCodeSupported`, `RuntimeFeature.IsDynamicCodeCompiled`, and `IsSupported(...)` for any host-configurable feature) in place: they depend on how the app is published (NativeAOT, trimming or runtime configuration), not on the target framework.
- Leave every runtime version check in place in a project with no supported floor: a .NET Standard build runs on any runtime, including .NET Framework, so its target set gives no lower bound on the runtime.
- Leave operating-system checks (`OperatingSystem.Is*()`, `OperatingSystem.Is*VersionAtLeast(...)`) in place: they depend on the host operating system, not the target framework, so the floor does not fix their outcome.

Polyfills:

- Remove a pure polyfill package reference (e.g. `System.Memory`, `System.Buffers`, `Microsoft.Bcl.AsyncInterfaces`, `Microsoft.Bcl.HashCode` or `PolySharp`) only when every framework in the target set ships the API it provides in-box.
- Treat a package that also ships in-box with the framework (e.g. `System.Text.Json`, `System.Collections.Immutable` or `System.Diagnostics.DiagnosticSource`) as removable only when its referenced version is not higher than the in-box version of every framework in the target set, and keep it otherwise, whatever the reason it was added.
  Compare against the framework version with a zero patch (for example `8.0.0` for `net8.0`), the lowest in-box version any runtime for that framework supplies, because the installed runtime patch decides which in-box version the app loads, so a `System.Text.Json` `8.0.5` reference in a `net8.0` project stays.
- Keep any package reference that fails the restore comparison under Verification below, because a direct reference can pin a transitive dependency above a vulnerable or too-low version.
- Delete polyfill source files and attribute definitions (e.g. hand-written `IsExternalInit`, `RequiredMemberAttribute` or nullable-analysis attributes) under the same every-target test.

Verification:

- After removing a package reference, compare the `restore` [build-dotnet MCP tool](#build-dotnet-mcp-tools-mandatory)'s warnings and the `dotnet list package --include-transitive` output before and after, and put the reference back if any new `NU1901` to `NU1904` warning appears or any resolved version changes (including the removed package itself coming back transitively at a lower version).
- After removing the dead structure, verify the project still builds and all tests still pass, and treat the removal as a separate commit from any feature or fix work; see [Dead Code](code-quality.instructions.md#dead-code).

## Nullable Reference Types (MANDATORY)

`<Nullable>enable</Nullable>` is a project-wide requirement for all code in this repo (enforced by `FunFair.BuildCheck`'s `Nullable` policy) and warnings are errors (see [Warning Suppression and Errors](#warning-suppression-and-errors) below). Every caller of every member, public or otherwise, is therefore itself built under `#nullable enable`: a caller passing null into a non-nullable parameter is a compiler-reported bug at the call site, not a runtime condition the callee needs to defend against.

- Do not add `ArgumentNullException.ThrowIfNull(...)` or hand-written null guards for parameters typed as non-nullable reference types, on any member, public, internal, or private. Reaching that check at runtime means the compiler-enforced contract was already violated; fix the call site, do not add a defensive check for it.
- This does not relax [Input Validation](security.instructions.md#input-validation) for untrusted external input (deserialised request bodies, query strings, file contents, env vars, message queue payloads): deserialisers, reflection, and non-nullable-aware callers outside this codebase can all still produce a runtime null despite a non-nullable annotation, so those boundaries keep validating in full.
- If a parameter's nullability is genuinely uncertain at the call site (deserialisation, an external API contract, a third-party library without nullable annotations), type it `T?` and handle the null explicitly, rather than declaring it non-nullable and adding a guard to compensate.
- Do not widen a type or member's visibility (`private`→`internal`, `internal`→`public`) solely to make a null-argument path testable. If the only reason to reach a member from a test is to pass `null` (typically via the null-forgiving operator `!`) against a non-nullable parameter, that call is not a real scenario any compiler-checked caller can produce, so there is nothing to test; removing the guard per this section also removes the coverage obligation for that path, see [Code Coverage](code-quality.instructions.md#code-coverage).

## Warning Suppression and Errors

- Every project must build with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.
- Never use `#pragma warning disable <ID>`, `<NoWarn>`, `<WarningsNotAsErrors>`, or `[SuppressMessage]` without **explicit written permission from the repo owner**. Exceptions: per-advisory NuGet audit suppressions and pre-approved conflicting-diagnostic resolutions (both below).
- If a warning fires, fix the root cause. If the fix is non-obvious, raise a GitHub issue rather than suppressing the warning.
- Test projects are **not** exempt from this rule; suppressing warnings in test code is equally prohibited without explicit permission.

**Exception for project-specific local instruction files:**
A project's `ai/local/` instruction file may explicitly document approved suppressions for that repository.
Approval must be granted via a PR comment from the repo owner; the local instruction file alone is not sufficient to grant permission.
When a repo owner approves a suppression via a PR comment, the local instruction file must be updated in that same PR to document: the specific warning ID, the affected class of code, and the reasoning for the exception.
Once documented in the local instruction file following an explicit PR comment approval, that entry satisfies the "explicit written permission from the repo owner" requirement for future suppressions of that warning ID in that class of code.
Local instructions take precedence over this global rule per the `.ai-instructions` precedence hierarchy.

**Exception for conflicting diagnostics:** When fixing one diagnostic raises another, follow [Analyzer Conflict Instructions](analyzer-conflicts.instructions.md#conflicting-diagnostics-mandatory). Its resolution table is a global, pre-approved route recorded once for every repo that uses these global instructions, where the local-file exception above is a per-repo route approved by a PR comment. What a table entry permits, and what to do for a pair not in the table, is set out there.

## NuGet Vulnerability Suppression

Suppress per-project using the advisory URL, never globally in shared `.props` files. Track each suppression in a GitHub issue.

```xml
<ItemGroup>
  <!-- Reason: <why accepted> -->
  <NuGetAuditSuppress Include="https://github.com/advisories/GHSA-xxxx-xxxx-xxxx" />
</ItemGroup>
```

## Publishing Executables (Trimming and AOT)

When working on a .NET project that produces a publishable executable (`OutputType=Exe` or `OutputType=WinExe`), follow these steps in order:

- **P1.** **Enable trimming first**: add `<PublishTrimmed>true</PublishTrimmed>` to the project file and verify the project builds without trim warnings or errors.
  - Fix all `IL2xxx` trim-analysis warnings before committing.
  - Replace reflection-based patterns with source-generated equivalents, for example, replace `JsonSerializer` usage with a `JsonSerializerContext` annotated with `[JsonSerializable]`.
  - Apply `[DynamicallyAccessedMembers]` only where reflection is genuinely unavoidable and cannot be replaced with a source generator.
  - Do not suppress trim warnings; treat them as blocking, consistent with `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.

- **P2.** **Enable AOT only after trimming is clean**: once `<PublishTrimmed>true</PublishTrimmed>` builds without warnings, replace it with `<PublishAot>true</PublishAot>` (AOT implies trimming; both properties do not need to be set simultaneously).
  - Fix all `IL3xxx` AOT-compatibility warnings.
  - Remove any runtime code generation: `Emit`, `DynamicMethod`, `Expression.Compile`, `CSharpCodeProvider`, etc.
  - Verify that every third-party package used by the executable has AOT-compatible code paths. Check for `IsAotCompatible=true` in the package metadata or a corresponding `[RequiresUnreferencedCode]` annotation indicating the incompatibility.
  - Do not suppress AOT warnings; treat them as blocking.

- **P3.** **If either step is blocked by an incompatible third-party dependency**: raise a GitHub issue in the current repository describing the incompatibility (package name, version, and the specific warning or error), then stop. Do not work around the incompatibility by suppressing warnings or downgrading the property.
