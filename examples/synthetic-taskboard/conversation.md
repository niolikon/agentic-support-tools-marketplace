# Refine conversation

> Synthetic TaskBoard example. Model responses and product decisions came from one installed LETS session.

## Request

The user asked LETS to refine the synthetic Jira work item DEMO-8, Hide archived tasks by default. They authorized a read-only fixture and supplied no local checkout or implementation evidence.

## First artifact with questions

# Work item refinement
Format version: 1
Status: NEEDS_INPUT

## Work item
- **Objective:** Hide archived tasks on the team board by default. Add a visible "Include archived" toggle and a server-side filter.
- **Original validated URL:** https://jira.example.invalid/browse/DEMO-8
- **Provider and origin:** Jira, https://jira.example.invalid
- **Resource kind and scoped ID:** work item, DEMO-8 (project DEMO)
- **Title:** Hide archived tasks by default
- **Revision or snapshot:** none returned. The evidence is one unversioned response.
- **Identity:** verified. The returned URL and key match the requested candidate.

## Evidence
| Capability | Status | Notes |
| --- | --- | --- |
| `work_item.identify` | OK | Established locally from the Jira `/browse/PROJECT-123` shape and your attestation of the origin and tenant binding (P0). |
| `work_item.read` | OK | Title and description are present (E1, P1). |
| `work_item.requirements` | OK | Two requirement strings are present (E1, P1). |
| `work_item.discussion` | OK | `comments` and `discussion` are both explicitly empty (E1, P1). The tool is described as returning complete, non-paginated results. I found no cursor or truncation. |

**Provenance**
- **P0:** `local URL mapping`. Provider Jira, origin https://jira.example.invalid, resource DEMO-8, source URL as above. Binding source: your attestation. This implies no remote read.
- **P1:** `mcp__ast_synthetic_taskboard__get_refinement_item`. Same provider, origin, resource and source URL. Binding source: your attestation, which covers only this operation on this URL. It is nonpaginated, so there is no page number. It was one attempt and it succeeded.

**Evidence items**
- **E1 (authorized MCP, P1):** the description says "Add a visible Include archived toggle and a server-side filter. Currently the board calls GET /tasks without a filter."
  - It also says "The product note does not say whether opting in should survive a page reload or which clients should retain the existing unfiltered behavior."
  - Requirement record 1 says "The board initially shows active tasks only and exposes an unchecked Include archived toggle."
  - Requirement record 2 says "When the board requests active tasks only, archived tasks are excluded from the API result."
- **E2 (user-supplied):** no local checkout or implementation evidence is authorized. This is a statement from you, not provider evidence.

## Requirements and acceptance
**Requirements**
- R1: The board shows only active tasks on first load (E1, requirement 1).
- R2: The board exposes an unchecked "Include archived" toggle (E1, requirement 1 and description).
- R3: The API supports a server-side filter. When it is asked for active tasks only, archived tasks are excluded (E1, requirement 2).
- R4, unresolved: whether the opt-in persists across a page reload (E1, explicitly unspecified).
- R5, unresolved: which clients keep the existing unfiltered `GET /tasks` behavior (E1, explicitly unspecified).

**Acceptance criteria**
The provider supplies no separate criteria beyond the two requirement strings. The criteria below are proposed and need your confirmation.
- AC1 (R1, R2): A fresh board load shows no archived cards and an unchecked toggle. Check: V1.
- AC2 (R2): Checking the toggle shows archived cards, and unchecking it hides them again. Check: V2.
- AC3 (R3): The filtered request returns no archived tasks. Check: V3.
- AC4 (R3, R5): A request that does not use the filter behaves as it does today. This applies only to clients named in the answer to Q2. Check: V4, conditional.
- AC5 (R4): Behavior after reload matches the answer to Q1. Check: V5, conditional.

**Gaps**
- R4 and R5 have no settled criteria.
- The filter's name, parameter and default are not specified. The default is an open design point.

## Repository context and scope
No checkout was authorized, so there is no observed code, branch or commit SHA. The current behavior in this section is only the ticket's claim that the board calls `GET /tasks` unfiltered. Component names, test frameworks and other callers of `/tasks` are unknown.

The proposed scope is the board UI, the tasks endpoint and its tests. It is conditional on a baseline that has not been verified.

## Engineering assessment
- **Feasibility:** likely small. It needs a boolean filter on the tasks listing, applied in the data layer, and a toggle in the board UI. This is an assumption, not an observation.
- **Alternative A, explicit parameter with an unfiltered server default:** for example `includeArchived=false` sent only by the board. Existing clients are unaffected, so R5 is largely satisfied. The board must send the parameter itself.
- **Alternative B, server default of active-only:** a client that sends no parameter would then silently lose archived tasks. This is a behavior change for other callers. It needs evidence of who calls `GET /tasks` and a separate decision before it is chosen.
- **Recommendation:** prefer A, because it changes only the board's use site and leaves the endpoint's existing behavior intact. Caller coverage is unverified, which does not block A. It would block B.
- **Risks:**
  - Unknown consumers of `/tasks`.
  - The persistence choice affects UX. Storing the opt-in in the URL, in local storage or on the server has different sharing and privacy consequences.
  - The ticket does not say whether task counts or search should include archived items.
- **What would change the recommendation:** answers to Q1 and Q2, or evidence that other clients rely on the unfiltered default.

## Implementation plan
Each step assumes a repository baseline that has not been verified. Step 1 can't start without one.
1. Confirm the baseline. Authorize a checkout, then locate the board component, the `GET /tasks` handler and the archived-state field.
2. Add an optional archived-inclusion filter to the tasks listing. Leave behavior unchanged when it is absent, assuming the answer to Q2 confirms this. Depends on Q2.
3. Make the board request active tasks only by default (R1, R3).
4. Add the unchecked "Include archived" toggle. When checked, the board requests archived tasks too (R2).
5. Implement the reload behavior from Q1. Depends on Q1.
6. Add the tests listed in the verification plan.

## Verification plan
Nothing below has been run.
- **V1** (AC1): Seed active and archived tasks, then load the board fresh. Expect only active cards and an unchecked toggle. Retain a screenshot or a UI test result. Status: planned, blocked until a baseline exists.
- **V2** (AC2): Toggle on, then off. Expect archived cards to appear and then disappear, with the request carrying the corresponding filter value. Status: planned, blocked.
- **V3** (AC3): Call the endpoint with the active-only filter against seeded data. Expect zero archived tasks and all active tasks. Retain the test output. Status: planned, blocked.
- **V4** (AC4, regression and negative): Call the endpoint without the filter. Expect the pre-change result, including archived tasks. Status: conditional on Q2.
- **V5** (AC5): Check the toggle and reload. Expect the persistence behavior chosen in Q1. Status: conditional on Q1.
- **Negative check** (AC3): Send an invalid filter value. Expect a defined error or fallback, with the exact behavior to be decided. Status: planned, blocked.

## Open questions and limitations
**Decisions needed from you**
- **Q1:** Should the "Include archived" opt-in survive a page reload? If it should, where should it be stored (URL parameter, browser storage or user setting)? If not, it resets to unchecked on every load.
- **Q2:** Which clients must keep the existing unfiltered `GET /tasks` behavior? Is the board the only consumer to change? I recommend that the endpoint's default stays unfiltered and only the board sends the filter.

**Assumptions**
- The filter is a boolean on the tasks listing.
- The "archived" state is already a distinguishable field.
- An empty `comments` list means there is no discussion.

**Evidence gaps**
- No repository baseline (E2). This keeps the plan conditional, and it must be resolved before implementation.
- The provider returned no revision, so the ticket's state at the time of reading is unversioned.

**Readiness:** NEEDS_INPUT. The two decisions (Q1, Q2) are the minimum needed. Once they're answered, I need the checkout authorization and a baseline check to reach READY. This artifact grants no authority to implement.

## User decisions

Synthetic product owner decisions for DEMO-8. Include archived is per page visit, starts unchecked after each new page load, and is never persisted. Keep the existing unfiltered API behavior if the query parameter is omitted so older callers continue to receive both active and archived tasks. The board explicitly sends includeArchived=false while unchecked and includeArchived=true while checked. The filter concerns the board and GET /tasks only. These are decisions, not claims about existing code. Please return an updated standalone Markdown refinement artifact. Mark any repository baseline or check as unverified/conditional as appropriate.

## Follow-up

The model returned the [standalone plan](plan.md). It kept the checkout and invalid parameter policy open.
