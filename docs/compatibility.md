# Compatibility

| Component | Qualification baseline |
| --- | --- |
| Windows | Windows 11 x64 |
| Codex | CLI 0.173.0 |
| Claude Code | 2.1.332 |
| Review batch on Windows | Windows PowerShell 5.1 Desktop or PowerShell 7 |
| Offline Review v1 | Windows PowerShell 5.1 Desktop |

Native installation and same-ID LETS updates were checked on both CLI versions against a controlled Git catalog. The test covered pinned and unpinned registration. The [Engineering Assist v0.1.0 migration](installation.md#migrate-from-engineering-assist-v010) was checked separately from same-ID updates, using both a pinned catalog and an unpinned controlled Git catalog.

Refine runs without PowerShell. Installed use on Linux and macOS is unqualified. Review execution is supported on Windows only.

## Integrations and scope

| Workflow | Read-only sources |
| --- | --- |
| Refine | A Jira work item, GitHub Issue or GitLab Issue |
| Review | Bitbucket pull requests and explicitly associated Jira work items |

The runtime must expose authorized read-only capabilities for the exact resource and provider instance. Refine needs item details, requirements or acceptance criteria, and discussion. Review also needs PR metadata with exact base and head revisions, a matching diff, discussion and any available revision-bound source context needed for the assessment.

The qualification baseline covers installed Windows workflows with public or synthetic inputs, configured read-only integrations and bounded tool access. Production-provider connectivity and OS-level path isolation remain unverified. Keep the workflow environment limited to sources you authorize. The [MCP capability contract](../plugins/lets/resources/mcp-capability.md) describes how LETS verifies provider bindings and read capabilities.
