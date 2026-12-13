# Compatibility

LETS uses native file and integration capabilities in Codex and Claude Code. The current qualification targets Windows 11 x64, Codex CLI 0.173.0 and Claude Code 2.1.332. Consult the release record for verified versions and installation scenarios. Production-provider connectivity, Linux, macOS and OS-level path isolation are outside this qualification scope.

## Integrations and scope

| Workflow | Read-only sources |
| --- | --- |
| Refine | A Jira work item, GitHub Issue or GitLab Issue |
| Review | Bitbucket pull requests and explicitly associated Jira work items |
| Refinement Export | An existing refinement snapshot in the conversation, supplied content or an authorized Markdown file |
| Review Export | An existing review snapshot in the conversation, supplied content or an authorized Markdown file |

For Refine and Review, the runtime must expose authorized read-only capabilities for the exact resource and provider instance. Refine reads item details, requirements or acceptance criteria, and discussion. Review also uses PR metadata, available revisions, changes, discussion and any eligible focused source context. Missing evidence and review coverage limits are reported in the Markdown. Saving Markdown or exporting HTML requires an authorized native file operation that refuses to overwrite an existing destination.

[Resource identity](../plugins/lets/resources/resource-identity.md) · [Read-only acquisition](../plugins/lets/resources/mcp-capability.md)
