# LETS changelog

## 0.5.1

- Review recovers missing Bitbucket pull request revision IDs through a focused metadata read when the provider supports it.
- Review distinguishes the source head, destination tip, diff base and merge base. It reports whether the patch is bound to an exact or inferred revision pair and keeps findings from unbound patches scoped to the pull request.

## 0.5.0

- Refine uses atomic Actionable Questions, stable decision and solution IDs, and a standalone plan reconciled with accepted decisions.
- Refine and Review focus chat on decisions or findings while preserving supporting detail in complete Markdown.
- Export either analysis on request as a passive, standalone HTML snapshot. Both reports have visible summaries, internal navigation and expandable details.
- The individual LETS package and the Marketplace snapshot carry the same plugin payload.

## 0.4.0

- Refine accepts ordinary Jira URL aliases and produces a standalone Markdown plan.
- Review examines pull requests progressively and suggests proportionate resolutions grounded in evidence.
- Refine and Review use host-native capabilities without a LETS runner. Both can save an authorized Markdown copy.
- Export saves an existing review as a standalone static HTML report on request.
- Release archives include a full Marketplace snapshot and a standalone LETS catalog with the same plugin payload.

## 0.3.0

- Add source-only .NET execution for the Windows Review batch alongside authorized PowerShell.
- Clarify that Refine uses authorized native reads without a compiled or PowerShell dependency.

## 0.2.0

- Introduce LETS (Lean Engineering Tool Suite) with the native `lets` namespace.
- Invoke Refine and Review as `refine-a-work-item` and `review-pull-requests-against-work-items`.

## 0.1.0

Released as Engineering Assist.

- Added standalone work-item refinement for Jira, GitHub Issues and GitLab Issues.
- Added review with explicit Bitbucket and Jira pairings, inline findings and opt-in JSON and HTML reports.
