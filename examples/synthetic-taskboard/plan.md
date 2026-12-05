# Work item refinement
Format version: 1
Status: NEEDS_INPUT

This revises my earlier artifact. Q1 and Q2 are now settled by your decisions. The one remaining item is the repository baseline, described below.

## Work item
- **Objective:** Hide archived tasks on the team board by default. Add a visible "Include archived" toggle and a server-side filter.
- **Original validated URL:** https://jira.example.invalid/browse/DEMO-8
- **Provider and origin:** Jira, https://jira.example.invalid
- **Resource kind and scoped ID:** work item, DEMO-8 (project DEMO)
- **Title:** Hide archived tasks by default
- **Revision or snapshot:** none returned. The evidence is one unversioned response.
- **Identity:** verified. The returned key and URL match the requested candidate.
- **Change from the earlier artifact:** the ticket's open points (persistence and which clients keep the unfiltered behavior) are now answered by H1 to H4 below. The ticket text itself is unchanged.

## Evidence
| Capability | Status | Notes |
| --- | --- | --- |
| `work_item.identify` | OK | Established locally from the Jira `/browse/PROJECT-123` shape and your attestation of the origin and tenant binding (P0). |
| `work_item.read` | OK | Title and description are present (E1, P1). |
| `work_item.requirements` | OK | Two requirement strings are present (E1, P1). |
| `work_item.discussion` | OK | `comments` and `discussion` are both explicitly empty (E1, P1). The tool is described as returning complete, non-paginated results, and I saw no cursor or truncation. |

**Provenance**
- **P0:** `local URL mapping`. Provider Jira, origin https://jira.example.invalid, resource DEMO-8, source URL as above. Binding source: your attestation. This implies no remote read.
- **P1:** `mcp__ast_synthetic_taskboard__get_refinement_item`. Same provider, origin, resource and source URL. Binding source: your attestation, which covers only this operation on this URL. It is nonpaginated, so there is no page number. It was one attempt and it succeeded. It was made in the earlier turn and not repeated.

**Evidence items**
- **E1 (authorized MCP, P1):**
  - The description says "Add a visible Include archived toggle and a server-side filter. Currently the board calls GET /tasks without a filter."
  - It also says "The product note does not say whether opting in should survive a page reload or which clients should retain the existing unfiltered behavior."
  - Requirement record 1 says "The board initially shows active tasks only and exposes an unchecked Include archived toggle."
  - Requirement record 2 says "When the board requests active tasks only, archived tasks are excluded from the API result."
- **E2 (user-supplied statement):** no local checkout or implementation evidence is authorized. This is not provider evidence.
- **E3 (human decisions, user-supplied):**
  - H1: "Include archived" is per page visit and starts unchecked after each new page load.
  - H2: The toggle state is never persisted.
  - H3: If the `includeArchived` query parameter is omitted, `GET /tasks` keeps its existing unfiltered behavior, returning both active and archived tasks, so older callers are unaffected.
  - H4: The board sends `includeArchived=false` while the toggle is unchecked and `includeArchived=true` while it is checked.
  - H5: The change concerns the board and `GET /tasks` only.
  - The decisions are product-owner statements, not claims about existing code.

## Requirements and acceptance
**Requirements**
- R1: The board shows only active tasks on first load (E1, requirement 1; H1).
- R2: The board exposes an "Include archived" toggle that starts unchecked on every page load (E1; H1).
- R3: `GET /tasks` supports an `includeArchived` query parameter. With `false`, archived tasks are excluded (E1, requirement 2; H4).
- R4: The toggle state is not persisted in any form (H2).
- R5: A request without the parameter returns the existing unfiltered result (H3).
- R6: The change is limited to the board and `GET /tasks` (H5).

**Acceptance criteria**
These are proposed observable criteria. The provider's two requirement strings are the only stated criteria. The H-decisions are confirmed decisions, so AC2 to AC5 follow them directly.
- AC1 (R1, R2): A fresh load shows no archived cards and an unchecked toggle. The initial request carries `includeArchived=false`. Check: V1.
- AC2 (R2, R3): Checking the toggle sends `includeArchived=true` and archived cards appear. Unchecking sends `includeArchived=false` and they disappear. Check: V2.
- AC3 (R3): `GET /tasks?includeArchived=false` returns no archived tasks and all active tasks. `includeArchived=true` returns both. Check: V3.
- AC4 (R5): `GET /tasks` with no parameter returns both active and archived tasks, as before. Check: V4.
- AC5 (R1, R4): Check the toggle, then reload. The toggle is unchecked, archived cards are hidden, and nothing was stored in the URL, browser storage or user settings. Check: V5.
- AC6 (R6): No other endpoint or screen changes behavior. Check: V6.

**Gaps**
- A request with an invalid `includeArchived` value, such as `maybe`, is unspecified. Proposed default: respond with a validation error (HTTP 400). This needs confirmation. See Q1 below.
- Every check is conditional on an unverified baseline.

## Repository context and scope
No checkout is authorized, so I observed no code, branch, commit SHA or working-tree state. Everything below is unverified.

The current behavior is only the ticket's claim that the board calls `GET /tasks` without a filter (E1). I know of no component names, test frameworks or other callers.

The proposed scope is the board UI, the `GET /tasks` handler and its tests (H5). Everything else is excluded. Existing no-parameter behavior must be preserved (H3).

## Engineering assessment
- **Feasibility:** likely small. It needs an optional boolean query parameter on the listing and a toggle in the board. This is an assumption until the code is inspected.
- **Chosen approach:** the explicit-parameter design with an unfiltered default, which you chose in H3 and H4.
  - Only the board's use site changes. Older callers are unaffected by design.
  - I need no evidence about other callers for this approach. Caller coverage is an unverified nonblocking gap. A wider default change is out of scope under H3 and H5.
- **Risks:**
  - The parameter might be parsed loosely, for example `false` read as truthy when treated as a string. The tests in V3 and V7 guard against this.
  - A cached or memoized list response could ignore the parameter. This is a risk to check once the code is visible.
  - The board might hold archived items in client state after unchecking. V2 covers this.
- **What would change the recommendation:** evidence that the board and `/tasks` share code paths with other callers in a way that makes a parameter-specific change unsafe, or a new decision to change the default.

## Implementation plan
Every step is proposed and depends on the repository baseline, which is unverified.
1. Prerequisite: authorize a checkout so I can verify the baseline. Locate the board component, the `GET /tasks` handler and the archived-state field, and record the commit SHA and working-tree state.
2. Add an optional `includeArchived` boolean parameter to the `GET /tasks` handler and its data query. When it is `false`, exclude archived tasks. When it is `true` or absent, preserve the current unfiltered result (H3). Reject invalid values as in Q1.
3. In the board, hold the toggle in in-memory component state only, initialized to unchecked on each load. Do not write it to the URL, storage or settings (H1, H2).
4. Make the board always send `includeArchived=false` or `true` to match the toggle (H4). Re-fetch when it changes.
5. Add the tests in the verification plan. Leave other endpoints and screens untouched (H5).

## Verification plan
Nothing below has been run. Every check is conditional on the unverified baseline.
- **V1** (AC1): Seed active and archived tasks, then load the board fresh. Expect only active cards, an unchecked toggle and a request with `includeArchived=false`. Retain a UI test result or a request log. Status: conditional.
- **V2** (AC2): Toggle on and then off. Expect `includeArchived=true` then `false` on the requests, with archived cards appearing and then disappearing. Status: conditional.
- **V3** (AC3): Call the endpoint with `includeArchived=false` and with `true` against seeded data. Expect only active tasks for `false` and all tasks for `true`. Retain the test output. Status: conditional.
- **V4** (AC4, regression): Call `GET /tasks` with no parameter. Expect the pre-change result, including archived tasks. Compare with a response captured before the change if one exists. Status: conditional.
- **V5** (AC5): Check the toggle, then reload, in a browser or UI test. Expect an unchecked toggle and hidden archived cards. Inspect URL, local storage, session storage and cookies for any stored state. Status: conditional.
- **V6** (AC6): Run the existing tests for other task endpoints and screens, with no expected differences. Status: conditional.
- **V7** (negative): Call `GET /tasks?includeArchived=maybe`. Expect the outcome from the answer to Q1. Status: conditional on Q1 and the baseline.

## Open questions and limitations
**Decisions needed from you**
- **Q1:** For an invalid `includeArchived` value, may I propose a validation error (HTTP 400), rather than treating it as omitted and returning unfiltered results? This is a small decision and I'll use 400 unless you object.
- **Q2, the remaining blocker:** can you authorize a specific local checkout for read-only inspection? Alternatively, you can accept that the plan stays conditional and unverified. Without a checkout, I can't verify the baseline, and READY requires one.

**Assumptions**
- The "archived" state is already a distinguishable field on tasks.
- The `includeArchived` parameter name and its `true`/`false` values are final (H4).
- Empty `comments` means there is no discussion.

**Evidence gaps**
- No repository baseline (E2). This affects the whole plan.
- The provider returned no revision.
- Callers of `GET /tasks` beyond the board were not examined. This is nonblocking because of H3 and H5.

**Readiness:** NEEDS_INPUT. The product decisions are settled. The remaining items are Q2, the checkout authorization or an explicit acceptance of an unverified baseline, and the minor Q1. This artifact grants no authority to implement.