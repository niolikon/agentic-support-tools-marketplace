# LETS

![LETS — Lean Engineering Tool Suite. Let's build better software. Agentic Support Tools.](../../docs/assets/lets-banner.svg)

LETS (Lean Engineering Tool Suite) helps you turn work items into implementation plans and check whether pull requests deliver the requirements you associate with them. Use it in Codex or Claude Code.

## Getting started

Follow [Let's install](../../README.md#lets-install), then open a new session. Refine and Review use your authorized read-only integrations. The exporters use an existing analysis.

## Let's refine

Clarify requirements, ask meaningful questions and make informed technical decisions.

| Skill | Codex | Claude Code |
| --- | --- | --- |
| Refine a work item | `$lets:refine-a-work-item` | `/lets:refine-a-work-item` |
| Export a refinement report as HTML | `$lets:export-a-refinement-report-as-html` | `/lets:export-a-refinement-report-as-html` |

Supply one Jira work item, GitHub Issue or GitLab Issue HTTPS URL. Jira links can use `/browse/PROJECT-123` or `/jira/browse/PROJECT-123`. Refine can produce a standalone issue-based plan when the work item supplies enough context and consequential decisions are resolved. You can authorize read-only inspection of a specific checkout for a more precise plan.

Under the **Meaningful Clarification Principle**, LETS asks one decision per Actionable Question and explains why it matters, what it affects and which realistic options you have. Reply naturally or by ID, for example `Q-001: B`. LETS preserves decisions, assesses technical solutions when useful and reconciles your answers into a standalone implementation and verification plan. [Refinement Markdown format](skills/refine-a-work-item/references/refinement-artifact.md)

## Let's review

Find issues and suggest focused, practical solutions.

| Skill | Codex | Claude Code |
| --- | --- | --- |
| Review pull requests against work items | `$lets:review-pull-requests-against-work-items` | `/lets:review-pull-requests-against-work-items` |
| Export a review report as HTML | `$lets:export-a-review-report-as-html` | `/lets:export-a-review-report-as-html` |

Supply Bitbucket PR and Jira work item URLs. For multiple inputs, spell out which PR implements which item. LETS assesses correctness, engineering quality and verification together. It examines large changes in focused groups when the integration supports scoped reads. Actionable Findings explain the evidence and impact and propose a focused resolution. The complete Markdown records material gaps and which conclusions they limit. [Review Markdown format](skills/review-pull-requests-against-work-items/references/review-markdown.md)

## Conversation, Markdown and HTML

**Focused Conversation, Detailed Reporting** keeps Refine centered on decisions and Review centered on findings. Ask for details by ID, such as `Q-001`, `TS-001` or `F-001`. The complete Markdown holds the supporting scope, evidence, technical assessment and limitations. You can keep a copy in an authorized location for future inspection or export.

Invoke the corresponding exporter for a current or final snapshot, including a refinement that still needs input. Select the conversation analysis, its Markdown file or directly supplied content, and an authorized destination. Each report is a separate local HTML file with an always-visible summary, links and expandable details. Export uses only available information. [Analysis conventions](resources/analysis-output-conventions.md) · [HTML report conventions](resources/html-report-conventions.md)

Temporary working Markdown can preserve details during an iteration. LETS retains requested Markdown and HTML deliverables and cleans up unnecessary authorized temporary files when permissions allow. [Artifact Management](resources/artifact-management.md)

## Requirements and compatibility

Use a supported Codex CLI or Claude Code version. Refine uses authorized read-only access to Jira, GitHub Issues or GitLab Issues. Review uses authorized read-only access to Bitbucket pull requests and Jira work items.

LETS uses native host capabilities and requires no PowerShell, .NET SDK, compiler or LETS executable. See [runtime compatibility and evidence scope](../../docs/compatibility.md).

## License

See the [MIT license](LICENSE) and [third-party notices](THIRD_PARTY_NOTICES.md). Original Agentic Support Tools material is covered by the [Marketplace license](../../LICENSE).
