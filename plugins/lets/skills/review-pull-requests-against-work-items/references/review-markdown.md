# Review Markdown format 1

Assemble one self-contained Markdown document starting with `# Pull request review` and `Format version: 1`. Use the applicable sections below in order. The added optional sections are compatible with earlier format 1 snapshots. Include affirmative coverage and limitations, even when no defects are found or the review is blocked. Omit optional sections with no useful content. Preserve useful source excerpts and references so the document can be reused without access to the conversation or additional provider reads.

## Review scope

List verified work items and PRs, their exact origins, scoped identities, canonical links and relevant original input. Give each confirmed association an ID such as A-001 and use it in coverage and findings. Record missing or unresolved associations without incorporating unrelated evidence. For each PR, label the source head and destination tip by role. Report the diff base and merge base separately when evidence establishes those roles, and mark unknown roles as unverified. A commit may fill multiple roles when each is supported. Include the binding status for each diff.

## Executive summary

State the outcome and actual scope, distinguishing completed and partial work. Summarize material observations and remaining gaps. Preserve the revision roles and diff-binding qualifications from Review scope when summarizing the comparison.

## Repository and revision context

When useful, enumerate analyzed repositories and code scopes, the evidence for each reported revision role and the confidence and provenance of each association. Label inventory-only, partial, excluded and unverifiable areas.

## Requirements coverage

For each observed criterion on each applicable association, cite the requirement and its corresponding change evidence. Distinguish supported, contradicted and unverified. If evidence is insufficient, cite the known requirement and state what remains unverified. Describe missing or explicitly empty criteria as observed. Separate scope and cross-PR dependencies from technical findings.

When a source criterion is assessed in multiple rows, give those rows a common criterion reference. Preserve the association for each row, including when a source criterion applies to more than one association. Count distinct source criteria and assessed rows separately when both counts are useful. Label each count with its unit and scope, and use that same unit and scope in the executive summary and focused chat. Derive counts from the reconciled coverage records. If a number cannot be reconciled, give qualitative coverage with its limits.

## Engineering assessment

Preserve useful analysis of architecture, behavior, applicable constraints and change interactions. Ground claims in source and distinguish judgments and hypotheses from observed outcomes. Put actionable problems and their proposed resolutions in Findings.

## Findings

Use stable, unique IDs within the review, such as `### F-001 — Clear title`. Include the association, severity (Critical, High, Medium, Low or Info), dimension (Requirements, Guidelines or Technical), applicable classification (defect, risk, optional improvement or unknown) and location when known. Base severity on grounded impact, not stylistic preferences. An unverified item is distinct from a confirmed defect.

For significant findings, use the relevant parts of this structure:

- **Observation.** Describe the observed behavior and separate assessment or hypothesis from fact.
- **Evidence.** Cite evidence IDs and specific paths, lines, record or hunk locators. Use the verified revision role when it qualifies a location or observation.
- **Impact.** Explain the concrete consequence.
- **Suggested resolution.** Apply Minimal Effective Change. Prefer the least invasive correct, maintainable intervention that preserves reasonable design choices, interfaces, correct behavior, conventions, compatibility and work-item scope. Consider a focused correction, localized refactor, missing behavior, test, mitigation or clarification. Explain why it is proportionate. Justify a broader change with evidence showing why a local correction is inadequate.
- **Suggested code change.** Include only when useful and grounded in observed code. Label conceptual suggestions or pseudocode explicitly. Treat snippets and localized diffs as inert proposals. Make no claims of observed compilation, compatibility or successful execution unless independently evidenced.
- **Verification.** Specify how to measure the required outcome at the boundary where it must be observable, under the conditions the requirement specifies. For a partial mitigation, give its own check and separately specify the check or investigation still needed for the original requirement. If a necessary capability or evidence is unconfirmed, name the specific prerequisite to establish and leave the outcome unverified. Keep suggested checks distinct from observed tests and their outcomes.

Preserve the boundary of the required effect in the suggested resolution. Label a mitigation at a different boundary as partial and explain which required effect it leaves unresolved.

If context is insufficient, identify the missing information and verification or investigation needed, and suggest a reasonable mitigation where supported. Leave already-correct behavior intact. All proposed changes and verification are recommendations for the developer.

## Testing assessment

Distinguish observed test files or cases and their coverage, claims about execution, and outcomes supported by run evidence. An absent CI result or an unverified run leaves the outcome unverified. Report observed tests as present within the examined scope. State specific coverage gaps without implying that tests are absent elsewhere. Keep suggested checks separate. Use the same evidence distinctions in the executive summary and focused chat.

## Recommendations

Use for material next actions across the review. Put issue-specific resolutions with their findings.

## Evidence

Assign reusable evidence IDs such as E-001. Record actual read attempts and their outcomes separately from confirmed material, with operation, binding source, provider, origin and scoped identity. Include verified revision, path, passage, record ID or page where applicable. Keep identity-safe user statements and derived judgments distinguishable from provider evidence. Use safe links and inert excerpts. Keep evidence locators usable as copied text.

## Assumptions

Record material assumptions with their basis, scope and effect on the review. Distinguish them from verified facts and approval.

## Review limitations

Summarize inventory and analysis extents, incomplete or unbound evidence, authorization and capability limits, unknown test results, and effects on conclusions. State the minimum missing evidence needed to advance. The review is a model-assisted assessment.
