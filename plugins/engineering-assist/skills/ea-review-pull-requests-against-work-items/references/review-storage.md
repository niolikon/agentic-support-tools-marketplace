# Review v1 format and storage

The read-only local validator computes the JSON view used by the offline renderer. The installed `review` skill contains `review.schema.json` and
`manifest.schema.json`. Both are self-contained schemas with local references.
The validator uses them for field shape and applies additional parsing, identity,
file integrity, semantic and coverage checks.

## Inputs and authority

The manifest defines `schema_version`, `review_id`, `scope`, `sources`,
`provenance` and `criteria`. Scope binds the work-item ID, source ID and digest
to the target repository, optional opaque PR, and full base and head IDs.
The target algorithm is `sha1`, `sha256` or `synthetic`. Synthetic IDs explicitly
begin with `snapshot:`. A work item can retain its expected metadata during an
acquisition gap. Source identity includes kind, revision, path, byte length,
digest, origin and UTC capture reference. Work-item and guideline revisions are
their content hashes. Snapshot and test-evidence revisions are bound to the target
repository and applicable revision. Code snapshots have an explicit side.

The candidate supplies the same review identity and scope, acquired sources,
producer attribution, exact citations, results, coverage and limitations.
Its provenance includes the SHA-256 of the original manifest bytes and mode
`offline`. The reported producer and normative versions are caller-supplied
metadata. Optional candidate `state` and `validation` must match their v1
shapes. The validator independently computes both fields and its own version.

Each result ID names a manifest criterion and uses its statement and dimension.
A limitation names a source, criterion, citation or input reference and carries a
reason and the affected criterion IDs. Include one coverage row for each manifest
criterion. Link that row to the matching result, or use a null result reference
with a reason for a documented gap or exclusion. Applicability is `required`,
`optional` or `excluded` and belongs to the manifest.

## Parsing and evidence boundaries

Each JSON input and each source has a 1 MiB byte ceiling. Sources share an 8 MiB
read budget. The emitted view is bounded to 1 MiB, including the final LF.
JSON requires a single object in strict UTF-8 without BOM, a maximum depth of
32 with the root at 1, a maximum of 256 items or keys per collection, and at
most 32,768 total values. Decoded strings and keys may occupy at most 16,384
UTF-8 bytes. Only signed 32-bit JSON integer tokens are accepted as numbers.
Keys are case-sensitive and duplicate decoded keys are rejected. Stable IDs
use `[A-Za-z0-9][A-Za-z0-9._-]{0,63}` and ordinal uniqueness in their
collections. Digests are lowercase hexadecimal SHA-256.

The evidence root is an absolute local Windows drive path with exact component
spelling. Manifest paths are relative, use slash separators and spell every
component exactly as stored. Traversal, absolute names, ADS, reserved devices,
aliases, case-folded collisions, reparse points and multiply linked source
files are refused. The validator inspects root ancestors and source
components before reading, then checks file identity and metadata again after
reading. The caller must supply a stable local snapshot with no concurrent
writers. Use a single bounded buffer for each source's size, digest, UTF-8
check and excerpts. Citations use a nonempty `[start_byte,end_byte)` interval
on UTF-8 boundaries and exact decoded text. The view derives one-based line
coordinates from the original LF bytes. It preserves CRLF and Unicode in quotes.

## Computed views

| State | Meaning |
| --- | --- |
| `complete` | Each required criterion has verified coverage. Proven contradictions remain visible. |
| `incomplete` | At least one required input or verification is missing, with no established violation. |
| `rejected` | At least one violation is established. This takes precedence over gaps. |

`validation.checks` orders checks by phase, code and stable reference order.
Check statuses are `pass`, `fail`, `blocked` and `not_run`. A full view
contains verified source and citation bindings, derived line numbers and
validator-generated reasons for conclusive claims. Reasons for unresolved
claims and limitations are supplied by the candidate. When evaluation cannot
safely project those fields, the diagnostic envelope carries only the computed
state, validation, a trusted review ID when available and complete original
input digests acquired within bounds. Rejected views carry no projected claims.
Output serialization uses ordinal object key ordering and UTF-8 without BOM.

The offline qualification budget is 30 seconds per case, 10 minutes per
session, 1 MiB per stream and zero automatic retries. Process supervision and
its enforcement are separate from this validator and its bounded reads.

## Local persistence

On explicit authorization, reserve a fresh confined destination below the
Git-ignored `session_data/` directory. Initialization leaves it absent.

```text
session_data/reviews/<work-item-slug>--<timestamp-UTC>/
  review.json
  report.html
```

Use a sanitized work-item slug, reject traversal and symlink escapes, and preserve
existing reviews. Prepare the pair in owned staging and publish it together
with a same-volume rename. Keep bounded partial evidence under the authorized
results root on technical failure. Avoid retaining secrets, unrelated personal
information or duplicate source trees.

The renderer projects the validated view deterministically, escapes untrusted
content and presents scope, provenance, coverage and gaps. See the
[offline single-PR workflow](review.md#offline-single-pr-workflow) for the
simulated decision and local persistence flow.
