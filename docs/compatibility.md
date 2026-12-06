# Compatibility

| Component | Qualification baseline |
| --- | --- |
| Windows | Windows 11 x64 |
| Codex | CLI 0.173.0 |
| Claude Code | 2.1.332 |
| Review batch on Windows | Windows PowerShell 5.1 Desktop or PowerShell 7 |
| Offline Review v1 | Windows PowerShell 5.1 Desktop |

Native installation and same-ID LETS updates were checked on both CLI versions against a controlled Git catalog. The test covered pinned and unpinned registration. The [Engineering Assist v0.1.0 migration](installation.md#migrate-from-engineering-assist-v010) was checked separately from same-ID updates, using both a pinned catalog and an unpinned controlled Git catalog.

Refine requires neither PowerShell nor .NET. Installed use on Linux and macOS is unqualified. Review execution is supported on Windows only.

## Review toolchains

Use an authorized Windows PowerShell 5.1 Desktop or PowerShell 7 on Windows. If that technology is unavailable or specifically restricted, the ordinary batch can use an independently permitted .NET 10 LTS SDK or .NET 8 SDK. The route requires the matching reference pack and runtime, and permission to compile and execute the result. A runtime installation alone is insufficient. .NET 8 is legacy compatibility. Microsoft ended its support on November 10, 2026. [Microsoft .NET lifecycle](https://dotnet.microsoft.com/en-us/platform/support/policy/dotnet-core)

Product checked the .NET path on Windows with SDK 8.0.406, reference pack 8.0.13 and runtime 8.0.13. .NET 10 is the preferred target and remains unverified in this environment. The offline Review v1 and separately authorized simulated single-PR modes use Windows PowerShell 5.1 Desktop.

The Marketplace installs the sources. The local .NET preparation command uses ordinary MSBuild and restores only from installed SDK assets. For first use, identify an existing private local build directory authorized for compilation, artifact storage and execution, and the existing private directory authorized for SDK scratch. Keep both outside the installed plugin and the application workspace on a fixed drive. The build uses a scoped process environment that excludes user and workspace build imports. Completed artifacts are tied to the installed manifest, build inputs, selected SDK, framework and configuration. MSBuild uses verified intermediate files to skip up-to-date work on repeat preparation. A failed build never selects an assembly. Untrusted or altered artifacts require the environment administrator to resolve the storage issue before reuse. See the [installed execution contract](../plugins/lets/skills/review-pull-requests-against-work-items/references/execution.md) for the exact commands and paths.

## Integrations and scope

| Workflow | Read-only sources |
| --- | --- |
| Refine | A Jira work item, GitHub Issue or GitLab Issue |
| Review | Bitbucket pull requests and explicitly associated Jira work items |

The runtime must expose authorized read-only capabilities for the exact resource and provider instance. Refine needs item details, requirements or acceptance criteria, and discussion. Review also needs PR metadata with exact base and head revisions, a matching diff, discussion and any available revision-bound source context needed for the assessment.

The qualification baseline covers installed Windows workflows with public or synthetic inputs, configured read-only integrations and bounded tool access. Production-provider connectivity and OS-level path isolation remain unverified. Keep the workflow environment limited to sources you authorize. The [MCP capability contract](../plugins/lets/resources/mcp-capability.md) describes how LETS verifies provider bindings and read capabilities.
