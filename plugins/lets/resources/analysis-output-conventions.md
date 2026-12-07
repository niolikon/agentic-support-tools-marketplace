# Shared Analysis Output Conventions

**Focused Conversation, Detailed Reporting.** Perform the analysis at the level of detail required by the task. Keep the conversation focused on actionable information, and preserve the supporting details for optional inspection and reporting. Match depth to the task, evidence and request.

## Deliver the analysis

Provide three representations as applicable:

- **Conversation.** For Refine, lead with the work item, readiness, actionable decisions, decision-relevant advice and current plan. Deliver the final standalone plan directly or through an accessible deliverable. For Review, lead with the selected PRs and work items, outcome, actual coverage and actionable findings. Give each significant finding's ID, severity, title, observed problem, essential impact, evidence locator and grounded resolution where available. Prioritize as needed. Include verification or short code proposals when useful. Group a large set without concealing significant IDs, severities or actions.
- **Complete Markdown.** Assemble the standalone document using the applicable installed contract. Preserve useful scope, revisions, distinct evidence, conclusions, decision history, supporting assessments and limitations, including material details omitted from focused chat. Exclude reasoning traces and unrelated data. Apply [Artifact Management](artifact-management.md) to preservation, delivery and cleanup.
- **HTML report.** Offer the separately invoked exporter when relevant. It transforms only an available snapshot. HTML is opt-in and does not replace the analysis or the standalone implementation plan.

Always surface significant findings, unsatisfied requirements, blocking decisions, relevant risks, assumptions needing approval, material evidence gaps, scope restrictions and limitations affecting the outcome. State partial coverage or readiness plainly.

Use authorized working Markdown when preserving the complete analysis across turns materially helps. If a complete document cannot be kept accessible, offer the complete Markdown in the conversation or an authorized file and explain which details a future export may lack. Honor a request for the entire Markdown directly in chat. Do not equate inaccessible turns, hidden reasoning or deleted files with available evidence.

## Follow up

Resolve natural requests and references to Q, TS, F, requirements and evidence IDs against the available analysis. Reuse that material without reacquisition. If a request needs new evidence or expands scope, identify the gap and apply the analytical skill's authority checks before any new reads. An export never performs that work. Preserve gaps and qualifications when rendering a limited snapshot.
