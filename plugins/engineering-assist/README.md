# Engineering Assist

Engineering Assist refines work items and reviews pull requests against work items. It uses existing authorized, read-only integrations.

## Refine a work item

Use `$engineering-assist:ea-refine-a-work-item` in Codex or `/engineering-assist:ea-refine-a-work-item` in Claude Code. Provide one Jira, GitHub Issue or GitLab Issue URL. The result is a standalone Markdown plan returned inline.

## Review pull requests against work items

Use `$engineering-assist:ea-review-pull-requests-against-work-items` in Codex or `/engineering-assist:ea-review-pull-requests-against-work-items` in Claude Code. Supply Bitbucket pull request URLs, Jira work item URLs and their explicit pairings. Review runs with authorized Windows PowerShell 5.1 Desktop or an existing PowerShell 7 on Windows. The inline review can also save JSON and HTML when you authorize an existing output directory. See the [batch contract](skills/ea-review-pull-requests-against-work-items/references/batch.md).

## Compatibility

The functional qualification covered synthetic and public inputs on Windows 11 x64 with Codex CLI 0.173.0 and Claude Code 2.1.332. It used configured read-only integrations and a workflow environment limited to public or synthetic inputs. Production-provider connectivity and operating-system path isolation are unverified. Installed use on Linux and macOS is unqualified, and Review execution on those platforms is unsupported.
