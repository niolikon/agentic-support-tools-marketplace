# Synthetic TaskBoard demonstration

This example uses fictional Jira and Bitbucket records provided by a read-only fixture. The links identify those records. You can read every artifact here without a repository, Jira account, or provider connection.

- [Refine conversation](conversation.md) and [standalone plan](plan.md) capture the actual Claude Code session. The user resolved two product decisions about the archive toggle. The plan retains the model's NEEDS_INPUT status because it had no authorized repository checkout or confirmed invalid parameter policy.
- [Review report](review.md), [canonical JSON](review.json), and [standalone HTML](review.html) cover two explicitly associated PRs against DEMO-8. Review assessed the patches and visible test code. The report retains its incomplete state because the combined frontend and backend behavior was unverified. The pull requests were read-only evidence.
- [Rendered HTML screenshot](../../docs/assets/synthetic-taskboard-review.png) shows the first viewport of the generated report.

The two installed LETS skills ran on Claude Code 2.1.332 for Windows. The Review renderer ran on Windows PowerShell 5.1. Refine finished before Review could access the implementation fixture.
