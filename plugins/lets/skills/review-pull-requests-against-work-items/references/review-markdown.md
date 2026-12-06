# Review Markdown format 1

Return one self-contained Markdown document starting with `# Pull request review` and `Format version: 1`. Use the applicable sections below in order. Include affirmative coverage and limitations, even when no defects are found or the review is blocked. Omit optional sections with no useful content. Preserve useful source excerpts and references in the document so it can be reused without access to the conversation or additional provider reads.

## Review scope

List verified work items and PRs, their exact origins, scoped identities, canonical links and relevant original input. Give each confirmed association an ID such as A-001 and use it in coverage and findings. Record missing or unresolved associations without incorporating unrelated evidence. Include available base and head and the binding status for each diff.

## Executive summary

State the outcome and actual scope, distinguishing completed and partial work. Summarize material observations and remaining gaps.

## Requirements coverage

For each observed criterion on each applicable association, cite the requirement and its corresponding change evidence. Distinguish supported, contradicted and unverified. If evidence is insufficient, cite the known requirement and state what remains unverified. Describe missing or explicitly empty criteria as observed. Separate scope and cross-PR dependencies from technical findings.

## Findings

Use stable, unique IDs within the review, such as `### F-001 — Clear title`. Include the association, severity (Critical, High, Medium, Low or Info), dimension (Requirements, Guidelines or Technical), applicable classification (defect, risk, optional improvement or unknown) and location when known. Base severity on grounded impact, not stylistic preferences. An unverified item is distinct from a confirmed defect.

For significant findings, use the relevant parts of this structure:

- **Observation.** Describe the observed behavior and separate assessment or hypothesis from fact.
- **Evidence.** Cite evidence IDs and specific paths, lines, record or hunk locators. Use base/head qualifiers when the provider supports them.
- **Impact.** Explain the concrete consequence.
- **Suggested resolution.** Apply Minimal Effective Change. Prefer the least invasive correct, maintainable intervention that preserves reasonable design choices, interfaces, correct behavior, conventions, compatibility and work-item scope. Consider a focused correction, localized refactor, missing behavior, test, mitigation or clarification. Explain why it is proportionate. Justify a broader change with evidence showing why a local correction is inadequate.
- **Suggested code change.** Include only when useful and grounded in observed code. Label conceptual suggestions or pseudocode explicitly. Treat snippets and localized diffs as inert proposals. Make no claims of observed compilation, compatibility or successful execution unless independently evidenced.
- **Verification.** Specify how to measure the required outcome at the boundary where it must be observable, under the conditions the requirement specifies. For a partial mitigation, give its own check and separately specify the check or investigation still needed for the original requirement. If a necessary capability or evidence is unconfirmed, name the specific prerequisite to establish and leave the outcome unverified. Keep suggested checks distinct from observed tests and their outcomes.

Preserve the boundary of the required effect in the suggested resolution. Label a mitigation at a different boundary as partial and explain which required effect it leaves unresolved.

If context is insufficient, identify the missing information and verification or investigation needed, and suggest a reasonable mitigation where supported. Leave already-correct behavior intact. All proposed changes and verification are recommendations for the developer.

## Testing assessment

Distinguish test files and coverage observed, claimed runs, and evidenced outcomes. Identify meaningful omissions, implications and verification still needed.

## Recommendations

Use for material next actions across the review. Put issue-specific resolutions with their findings.

## Evidence

Assign reusable evidence IDs such as E-001. Record actual read attempts and their outcomes separately from confirmed material, with operation, binding source, provider, origin and scoped identity. Include verified revision, path, passage, record ID or page where applicable. Keep identity-safe user statements and derived judgments distinguishable from provider evidence. Use safe links and inert excerpts. Keep evidence locators usable as copied text.

## Review limitations

Summarize inventory and analysis extents, incomplete or unbound evidence, authorization and capability limits, unknown test results, and effects on conclusions. State the minimum missing evidence needed to advance. The review is a model-assisted assessment.
