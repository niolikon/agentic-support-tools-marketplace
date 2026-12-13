# Release notes

## lets 0.6.0

- Review assesses functional correctness, engineering quality and verification adequacy together. It can report concrete maintainability issues with a focused resolution and verification.
- Refine can produce a standalone issue-based plan when a checkout is unavailable and the work item provides sufficient evidence. Consequential decisions still require resolution.
- Refine and Review use bounded authorized fallbacks. Review can acquire large or cross-repository changes progressively and reports which conclusions remain unverified.
- Artifact creation selects an authorized native operation with enforced create-only behavior and reports when the host lacks one.

## lets 0.5.1

- Review recovers missing Bitbucket pull request revision IDs through a focused metadata read when the provider supports it.
- Review distinguishes the source head, destination tip, diff base and merge base. It reports whether the patch is bound to an exact or inferred revision pair and keeps findings from unbound patches scoped to the pull request.
- The individual LETS package and the Marketplace snapshot carry the same plugin payload. [Install or update LETS](docs/installation.md).

## lets 0.5.0

- Refine uses atomic Actionable Questions, stable decision and solution IDs, and a standalone plan reconciled with accepted decisions.
- Refine and Review focus chat on decisions or findings while preserving supporting detail in complete Markdown.
- Export either analysis on request as a passive, standalone HTML snapshot. Both reports have visible summaries, internal navigation and expandable details.
- The individual LETS package and the Marketplace snapshot carry the same plugin payload.

## lets 0.4.0

- Refine accepts ordinary Jira URL aliases and produces a standalone Markdown plan.
- Review examines pull requests progressively and suggests proportionate resolutions grounded in evidence.
- Review returns standalone Markdown. Refine and Review can retain an authorized copy and clean up their temporary working files when the host permits it.
- Export turns an existing review into a standalone HTML report with its findings, suggested fixes and limitations intact.
- LETS uses host-native capabilities and ships without an executable engine. The [individual LETS package and Marketplace snapshot](docs/installation.md#install-from-a-local-snapshot) carry the same plugin payload.

## lets 0.3.0

- Add source-only .NET execution for the Windows Review batch alongside authorized PowerShell.
- Clarify that Refine uses authorized native reads without a compiled or PowerShell dependency.

## lets 0.2.0

**Introducing LETS.** LETS (Lean Engineering Tool Suite) is the new name for Engineering Assist. Use the `lets` namespace with the existing Refine and Review workflows. See the [plugin guide](plugins/lets/README.md) for native selectors and compatibility.

## engineering-assist 0.1.0

- Refine Jira, GitHub and GitLab work items into standalone Markdown plans.
- Review explicitly paired Bitbucket pull requests and Jira work items, with an inline review or authorized local JSON and HTML reports.
