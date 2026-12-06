# LETS

![LETS — Lean Engineering Tool Suite. Let's build better software. Agentic Support Tools.](../../docs/assets/lets-banner.svg)

LETS (Lean Engineering Tool Suite) helps you turn work items into implementation plans and check whether pull requests deliver the requirements you associate with them. Use it in Codex or Claude Code.

## Capabilities

- **Refine** surfaces ambiguities, missing information and open decisions, then produces a standalone Markdown plan.
- **Review** traces requirements to the implementation and tests across one or more pull requests and reports findings, coverage, gaps and focused suggested resolutions.
- **Export** turns an existing review into a standalone HTML report on request.

## Getting started

Follow [Let's install](../../README.md#lets-install), then open a new session. For Refine or Review, supply the relevant URLs with your invocation and make the required read-only integrations available. For Export, identify an existing review.

| Workflow | Codex | Claude Code |
| --- | --- | --- |
| Refine | `$lets:refine-a-work-item` | `/lets:refine-a-work-item` |
| Review | `$lets:review-pull-requests-against-work-items` | `/lets:review-pull-requests-against-work-items` |
| Export | `$lets:export-a-review-report-as-html` | `/lets:export-a-review-report-as-html` |

## Let's refine

Give the skill one Jira work item, GitHub Issue or GitLab Issue HTTPS URL. Jira links can use either `/browse/PROJECT-123` or `/jira/browse/PROJECT-123`. LETS reads the item, its requirements or acceptance criteria, and the discussion. It identifies ambiguities and missing context and asks targeted questions where your answers can resolve an open decision. You can also authorize read-only inspection of a relevant checkout.

The result is a standalone Markdown plan in the conversation. It records the requirements, proposed implementation and verification steps, and any open decisions or evidence gaps. You can hand the plan to a developer or save it for later. [Refinement plan format](skills/refine-a-work-item/references/refinement-artifact.md)

## Let's review

Give the skill a Bitbucket pull request URL and the URL of the Jira work item it implements. For multiple PRs or work items, spell out which PR implements which item. You can review PRs from different repositories in the same session.

LETS inventories changes and examines them in coherent batches. The standalone Markdown review describes actual coverage and limitations, cites evidence, and suggests focused, practical solutions that preserve correct behavior. Suggested changes and verification steps are for the developer to apply. [Review Markdown format](skills/review-pull-requests-against-work-items/references/review-markdown.md)

## Let's export

Select Export after you have a review. Use the review in the current conversation, supply it in a message, or point to its saved Markdown file. Choose an authorized output destination. LETS preserves the review's findings, code proposals, suggested checks and limitations in a retained HTML file. The report opens locally in a browser and uses only embedded styling. Export uses the existing review and needs only authorized file access.

## Local artifacts

Refine and Review return Markdown in the conversation. You can ask to save a copy to an authorized path. Review may use temporary working files to keep track of a large analysis. LETS cleans up the temporary files it created when host permissions and runtime state allow. Export keeps the HTML and its source. [Artifact Management](resources/artifact-management.md)

## Requirements and compatibility

Use a supported Codex CLI or Claude Code version. Refine uses authorized read-only access to Jira, GitHub Issues or GitLab Issues. Review uses authorized read-only access to Bitbucket pull requests and Jira work items.

LETS uses native host capabilities and requires no PowerShell, .NET SDK, compiler or LETS executable. See [runtime compatibility and evidence scope](../../docs/compatibility.md).

## License

See the [MIT license](LICENSE) and [third-party notices](THIRD_PARTY_NOTICES.md). Original Agentic Support Tools material is covered by the [Marketplace license](../../LICENSE).
