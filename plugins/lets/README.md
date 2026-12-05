# LETS

![LETS — Lean Engineering Tool Suite. Let's build better software. Agentic Support Tools.](../../docs/assets/lets-banner.svg)

LETS (Lean Engineering Tool Suite) helps you turn work items into implementation plans and check whether pull requests deliver the requirements you associate with them. Use it in Codex or Claude Code.

## Capabilities

- **Refine** surfaces ambiguities, missing information and open decisions, then produces a standalone Markdown plan.
- **Review** traces requirements to the implementation and tests across one or more pull requests and reports findings, coverage and gaps.

## Getting started

Follow [Let's install](../../README.md#lets-install), then open a new session with your authorized read-only integrations available. Select the skill for your client and supply the URLs in the same message.

| Workflow | Codex | Claude Code |
| --- | --- | --- |
| Refine | `$lets:refine-a-work-item` | `/lets:refine-a-work-item` |
| Review | `$lets:review-pull-requests-against-work-items` | `/lets:review-pull-requests-against-work-items` |

## Let's refine

Give the skill one Jira work item, GitHub Issue or GitLab Issue HTTPS URL. LETS reads the item, its requirements or acceptance criteria, and the discussion. It identifies ambiguities and missing context and asks targeted questions where your answers can resolve an open decision. You can also authorize read-only inspection of a relevant checkout.

The result is a standalone Markdown plan in the conversation. It records the requirements, proposed implementation and verification steps, and any open decisions or evidence gaps. You can hand the plan to a developer or save it for later. [Refinement plan format](skills/refine-a-work-item/references/refinement-artifact.md)

## Let's review

Give the skill a Bitbucket pull request URL and the URL of the Jira work item it implements. For multiple PRs or work items, spell out which PR implements which item. You can review PRs from different repositories in the same session.

LETS checks each explicit association against the available requirements, diffs, revision-bound source context and test evidence. The report shows implemented coverage, findings with traceable citations and gaps where the evidence is incomplete. Text is shown inline. Request HTML for a navigable report, or explicitly authorize an existing output directory to save the JSON and HTML for a complete review. [Batch review contract](skills/review-pull-requests-against-work-items/references/batch.md)

## See LETS in action

The [synthetic TaskBoard demonstration](../../examples/synthetic-taskboard/README.md) follows one work item through Refine and Review of two related pull requests. Browse the conversation, the plan with its open decisions, and the incomplete Review report with its evidence gaps and rendered preview.

## Requirements and compatibility

Use a supported Codex CLI or Claude Code version and configure authorized read-only integrations in the same runtime. Refine uses Jira, GitHub Issues or GitLab Issues. Review uses Bitbucket pull requests and Jira work items. The plugin uses your runtime's existing provider access.

Review requires Windows and either Windows PowerShell 5.1 Desktop or PowerShell 7 on Windows. Allow the installed Review entry point under your runtime policy and provide an authorized input channel. Use permitted standard input or authorize a specific scratch file and a permitted writer. The offline Review v1 workflow requires Windows PowerShell 5.1 Desktop. Refine requires no PowerShell. See the [qualified versions, evidence scope and platform limits](../../docs/compatibility.md).

## License

See the [MIT license](LICENSE) and [third-party notices](THIRD_PARTY_NOTICES.md). Original Agentic Support Tools material is covered by the [Marketplace license](../../LICENSE).
