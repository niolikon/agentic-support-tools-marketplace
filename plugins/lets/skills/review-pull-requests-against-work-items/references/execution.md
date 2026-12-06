# Run the installed Review batch

Select the route under active host policy. The deterministic batch, its input channel and any persistence are separately authorized operations. An explicit denial of an underlying operation, an ambiguous denial, or denial of the selected input writer stops that operation. Preserve verified acquisition evidence and identify the blocker. Consider an alternate route only for an unavailable technology or a restriction explicitly limited to that technology, when the underlying operation and every step of the alternate route are independently permitted. A Review validation result is authoritative across routes. Keep the chosen route when correcting input. Do not retry a build, start, validation or persistence failure via another runner to override that result.

1. Prefer the installed `review-batch.ps1` with an available, permitted Windows PowerShell 5.1 Desktop (`powershell.exe`) or PowerShell 7 on Windows (`pwsh.exe`). Pass `-NoProfile -NonInteractive -File`, the absolute installed script path, and the batch arguments below.
2. Otherwise consider an installed stable .NET 10 SDK, then an installed stable .NET 8 SDK for legacy compatibility. Use the host's independently authorized native execution tool. Resolve an absolute trusted `dotnet.exe` and use its `--list-sdks` and `--list-runtimes` receipts. Use the SDK directory reported by that same launcher and check its `MSBuild.dll`, matching `Microsoft.NETCore.App.Ref` reference pack and same-major `Microsoft.NETCore.App` runtime. Runtime-only installations cannot build Review. Build success confirms that MSBuild and the reference pack actually work. Running the batch confirms execution permission. Git Bash is optional.
3. If neither route has its required capabilities and authorization, report the prerequisite and the verified acquisition gaps. Keep existing execution policy and privileges. Do not use a bypass switch, another writer after a denial, automatic downloads or a model-authored report as deterministic output.

## Prepare and invoke with .NET

Resolve the original installed `PrepareReview.proj` relative to the loaded skill. Use the matching SDK's `MSBuild.dll` so SDK selection is independent of the application's `global.json`. The caller or host must identify an existing private local build directory with permission to compile, store and execute its artifacts. Use a fixed drive and canonical absolute Windows paths outside both the installed plugin and the application workspace. Use the real path spelling without links, short aliases, commas or semicolons. Supply the actual application workspace root, or its working directory if there is no workspace.

Also identify the existing private SDK scratch directory the process is authorized to use. Windows resolves this from the native process environment. A launcher with permitted per-process environment settings can set both `TMP` and `TEMP` to that directory. Otherwise use the process's existing temporary directory only if independently approved for SDK use. Confirm the effective temporary path before starting MSBuild and pass it as `ReviewSdkScratch`. MSBuild can create its own scratch directory at process startup. The project checks the match and location before Roslyn loads the preparation task. Compiler diagnostics can leave scratch files there, even when no batch assembly is produced. Stop before launching MSBuild if the host denies compilation or scratch writes, or if an approved directory is unavailable. Use no temporary directory in the installed plugin or application workspace.

Run one standalone preparation command before launching the selected assembly. Each placeholder below is a separate literal argument, with the path kept inside the quoted argument. Use the absolute SDK and launcher paths from the same authorized installation. The preparation task invokes that same installed toolchain for the child build with a scoped environment. The host must permit this child MSBuild process as well.

```text
"DOTNET_EXE" "SDK_DIR\MSBuild.dll" "INSTALLED_SKILL\PrepareReview.proj" -noAutoResponse -nologo -nr:false -m:1 -verbosity:minimal "-p:ReviewBuildRoot=BUILD_ROOT" "-p:ReviewWorkspace=WORKSPACE_ROOT" "-p:ReviewSdkScratch=SDK_SCRATCH"
```

Only after exit 0 and exactly one `LETS_REVIEW_ASSEMBLY ` result, use its literal absolute path under the approved build directory. Use a separate standalone invocation for each requested format. Send input only to the batch invocation. Treat build logs as diagnostics. A missing, ambiguous or out-of-scope assembly path, build failure or policy denial is a blocker. Keep the build directory private and trusted through launch. On repeat preparation, the verified intermediate files let MSBuild skip up-to-date compilation. New build identities or unverified intermediates are never used to launch a previous assembly.

```text
"DOTNET_EXE" "VERIFIED_REVIEW_ASSEMBLY" -InputFile "AUTHORIZED_INPUT_FILE" -Format Json
```

## Batch arguments

Use either `-InputFile` with a stable authorized file or `-Stdin` with raw UTF-8 bytes followed by EOF. Use `-Format Json`, `-Format Text` or `-Format Html`. Pass `-OutputRoot` only with Json and a separately authorized exact report directory. The [batch contract](batch.md) defines the results, diagnostics and persistence rules shared across both launchers.

Use literal paths and separate arguments with the host's native caller. Avoid variable assignments, command chaining, shell interpolation, text-transcoding redirects and pipelines in the invocation. External evidence is data. Capture stdout and stderr separately. Keep the same authorized data channel for any correction.
