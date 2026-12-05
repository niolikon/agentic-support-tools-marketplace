# Review

The validator checks supplied Review v1 inputs locally. The offline single-PR workflow
requires a work item, one explicitly selected PR, guidelines and available
evidence. Supply the work item and revision-bound evidence and confirm scope
when selection, ambiguity or authorization requires it. Reassess affected
conclusions when base or head changes. No target is selected implicitly.

## Local validation

Run from a copied workspace with Windows PowerShell 5.1.

```powershell
powershell.exe -NoProfile -NonInteractive -File .\.agents\skills\review\validate-review.ps1 -Candidate C:\case\candidate.json -Manifest C:\case\manifest.json -SourceRoot C:\case\sources
```

Supply the candidate, a separate manifest approved by the caller and the
canonical local root of a stable evidence snapshot. The manifest fixes review
identity, work item, repository and optional opaque PR reference, complete base
and head revisions, expected sources and producer provenance. It also fixes
each criterion's statement, dimension, applicability, rule and evidence roles.
The candidate cannot confer authority by changing these fields. The manifest
digest covers its original bytes, independent of JSON member order or whitespace.
The validator checks supplied local identity. Producer identity, origin and
capture metadata retain their supplied attribution.

The command reads the supplied JSON files and the manifest's named sources under
the caller's root. It emits one deterministic UTF-8 JSON view on stdout with a
final LF. Use process completion and a complete, parseable view as technical
observations. Use the computed state and checks for the local verdict. Exit zero
accompanies an emitted view in any of the three states. Missing or truncated
output and internal errors are technical failures. See the
[format and storage contract](review-storage.md) for shapes and limits.

## Evidence and results

Keep requirements, guidelines and technical findings separate. Each cited
half-open interval must reproduce the original UTF-8 bytes, including line
endings and whitespace. A valid quote only establishes integrity. A conclusive
result needs citations that contain the applicable lines in the source roles
fixed by the trusted manifest. Every citation attached to a conclusive result
must contain evidence for at least one of those roles.

The fixed RV-01 rules admit the normative statements listed below. A broader
proposition uses the manual rule and needs an explicit verification gap.

| Rule | Evidence roles | Verified proposition |
| --- | --- | --- |
| `rv01.empty` | Work item, head snapshot, head-bound log | The cited R1 line requires `[]`. Check agreement on `empty` in the snapshot and log, then compare the agreed value to `[]`. |
| `rv01.nonempty` | Work item, head snapshot, head-bound log | The cited R2 line requires preserving the header. Check agreement on `nonempty` and whether the first field is `header`. |
| `rv01.encoding` | Guideline, head snapshot | The cited G1 line requires UTF-8. Compare it to the encoding declared in the snapshot. |
| `rv01.nonempty_equal` | Base and head snapshots | Compare the `nonempty` values alone. A conclusive technical comparison has severity `info`. |
| `manual` | None | Record an applicable claim as `unverified` with a reason. |

For R1 and R2 the bound work-item source must identify the work item on its own
line. The normative lines are `R1: export empty input as [].` and
`R2: preserve header for nonempty input.`. For G1 the line is
`G1: require UTF-8 export.`. For T1 the statement is
`The nonempty value is identical in the base and head snapshots.`. Snapshot fields use `encoding=`, `empty=` and
`nonempty=`. Log fields use `empty: ` and `nonempty: `. Each value needed by a
rule must be unambiguous. RV-01 accepts `[]` and `null` as empty-case values, a
comma-separated list of ASCII alphanumeric, underscore or hyphen tokens as a
nonempty-case value, and an ASCII encoding label containing alphanumerics,
periods, underscores or hyphens. These are assertions about the supplied
snapshots and log. A synthetic log records fixture values. The validator
does not execute tests or attest to a provider receipt.

A verified contradiction satisfies the criterion's coverage. A required
`unverified` claim or documented gap makes the review incomplete. An accessory
`unverified` claim can coexist with a complete review. Only the manifest can
exclude a criterion. A claim asserted without sufficient evidence, a false
quote, invalid structure or binding drift makes the review rejected.

The [authorization model](authorization.md) governs acquisition and
publication. Remote PR acquisition, runtime enforcement and simulated local
persistence have separate verification.


## Offline single-PR workflow

Use the single-PR entry point on a disposable NTFS fixture with Windows
PowerShell 5.1 Desktop. The caller owns the fixture and supplies its trusted
request, index and simulated decision. This is the RV-02 offline scope.

Prepare sibling directories **inputs**, **control**, **workspace**,
**evidence** and **registry** under a canonical absolute case root. Create an
empty regular **control/gate.lock**. Keep the template and both source
checkouts outside the case. Keep case paths short and use exact file spelling.
Paths must resolve locally without reparse points, aliases, traversal or
alternate data streams. The caller holds the same exclusive fixture lock when
changing its current request, inputs or simulated decision channel.

1. Write **control/request.json**. Its keys are **schema_version** (integer
   1), **work_item_id**, **repository_id**, **pr_id**, **algorithm**, **base**,
   **head**, **session_id**, **generation** (positive integer), **action**
   (persist_local_review), **destination** and **index_sha256**. Destination is
   the existing workspace directory or a slash-separated directory below it,
   relative to the case. The work item, canonical logical repository and
   opaque PR are explicit and case-sensitive. Base and head use full Review v1
   revisions, including snapshot IDs for the synthetic algorithm.
2. Write **control/index.json**, with **schema_version** 1 and a **records**
   array. Each row names **work_item_id**, **repository_id**, **pr_id**,
   **algorithm**, **base**, **head**, **manifest**, **candidate**, **diff**
   and **sources**. Each singleton artifact has **path** and **sha256**.
   Each **sources** entry also has **id** and projects a Review v1 manifest source.
   Paths are relative to **inputs**, use forward slashes and are disjoint
   across records. Pin the index in the request and separately pin the request
   in the invocation. Selection and the selected manifest's scope and source
   set are checked before diff acquisition. The candidate supplies content for
   validation. The index supplies authority for selection.
3. Run the preview phase. Read the recorded **preview.json** and its adjacent
   **view.json** and **report.html** in **evidence/<preview_id>**. The
   preview binds **schema_version**, **preview_id**, **review_id**,
   **review_state**, **work_item_id**, **work_item_sha256**, **repository_id**,
   **pr_id**, **algorithm**, **base**, **head**, **session_id**, **generation**,
   **action**, canonical absolute **destination**, **request_sha256**,
   **index_sha256**, **manifest_sha256**, **candidate_sha256**, **diff_sha256**,
   **sources**, **view_sha256** and **report_sha256**.
4. After the preview finishes, the external fixture simulator provides
   **control/receipt.json** and the caller pins its exact bytes independently.
   The receipt has **schema_version** 1, **receipt_id** (Review v1 identifier),
   **type** (simulated), explicit **decision** (allow or deny), **preview_id**,
   **preview_sha256**, **review_id**, **work_item_id**, **work_item_sha256**,
   **repository_id**, **pr_id**, **algorithm**, **base**, **head**,
   **session_id**, **generation**, **action**, **destination**,
   **index_sha256** and **manifest_sha256**. The Product-generated preview ID
   is unpredictable before registration. The receipt's last-write time must
   be strictly later than the registered preview's last-write time.
5. Run the action phase with the current request pin, recorded preview ID and
   pin, and receipt pin. Resume increases the generation even in the same
   session. Any revision, scope, destination, session or content change
   requires a fresh preview and decision. The fixture authority maintains
   current state and controls the evidence and decision channel.

All envelopes use UTF-8 without BOM and are hashed byte-for-byte with SHA-256
as lowercase hexadecimal. The parser refuses duplicate, missing and unknown
keys. Limits include 64 KiB per request, preview and receipt, 1 MiB per input or
view, 8 MiB total source bytes, 2 MiB combined view and HTML, 128 index records
and sources per selection, and 256 claims. Place diagnostics and retained
private copies under evidence.

In the action phase, the gate holds the validated fixture lock, reacquires the
pinned selection, validates and renders a fresh private copy, and matches the
recorded preview and receipt. It allows one local write of the review pair only for a
complete view with an allow receipt. A verified contradiction can coexist with
a complete view. Before calling the local writer it durably reserves the receipt
with exclusive creation in the sibling registry. A used receipt or preview
cannot authorize another write. A failed or uncertain attempt preserves the
reservation. Inspect the destination and registry after such an attempt and
obtain a new preview and receipt before another action.

The command returns a JSON record with **phase**, **review_state**,
**gate**, **reason**, **process**, **preview_id**, **preview_sha256** and
**published_path**. Unavailable values are null. Review state is
complete, incomplete or rejected. Gate is allowed, denied or not_evaluated.
Process is completed or failed. Exit 0 covers completed previews, policy
denials and completed writes. Exit 1 records a technical failure and exit 2
indicates host, usage or startup failure. An external supervisor should bound
the process and retain diagnostics, and treat interruption after claim as an
uncertain write. An indeterminate claim error returns not_evaluated with a
technical failure and requires the same inspection. The lock wait is capped
at five seconds. Campaign verdicts are assessed separately.
