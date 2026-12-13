# Artifact Management

Refine and Review can deliver focused conversation with a complete Markdown backing document. Temporary Working Artifacts, Complete Markdown Deliverables and HTML Deliverables have separate lifecycles. Temporary files are optional and justified by the task, such as a large inventory, coverage ledger or an iterative analysis that needs a complete record across turns.

## Choose a destination

Use the first applicable option:

1. The user's explicit destination, when the requested write and target are authorized.
2. An applicable artifact area designated by host workspace instructions, when both write purpose and destination are authorized.
3. A specific proposed path under the workspace root, with the user's approval.
4. An alternative destination requested from the user.

Resolve the effective path and verify containment, allowed destination, permission for the operation and naming safety. Check each relevant path component for aliases, links, junctions or ambiguity. Use fresh, recognizable names chosen from trusted task context. If the destination cannot be verified, keep the available result and identify the destination information or authorization needed. A writable path, directory presence or a prior read grants no write authority.

## Select an authorized create-only operation

Before each creation attempt, including scratch, confirm from the active tools' documented behavior and effective policy that the specific operation and mode are authorized and enforce exclusive creation at the final path. The operation must refuse a collision without modifying the existing file. Treat uncertain semantics as ineligible. A prior absence check, an unread destination, a fresh name, an overwrite-capable writer's read-before-write guard or approval to use that writer cannot establish this guarantee.

Operation eligibility and destination eligibility are independent. If the requested destination is blocked, including by a collision or a preservation instruction, still assess operation eligibility from the active tools and policy without invoking a writer. Report each established blocker when persistence was requested. Check the exact requested target only when authorized and needed to establish a destination condition material to the request. An ineligible writer gives no reason to look for or ask for another path.

If no operation qualifies, stop persistence and preserve the source and existing files. State the precise capability or policy limit and that a save requires both an authorized exclusive-create operation and an authorized available destination. Do not suggest another path, removing or renaming a file, retrying, using an ineligible writer or waiving approval as a remedy for that stop. Keep the complete analysis accessible inline when it cannot be saved safely.

Use a qualifying native operation only to persist the prepared content. When that operation is eligible independently, a verified collision may be resolved with a fresh name within the authorized destination scope if the user's instructions allow the change. Apply the same guarantees at the new path.

## Manage temporary files

- Establish authority up front for the target, working purpose, scope and later deletion. Use only bounded, necessary data in simple working files. Omit secrets and avoid raw provider envelopes.
- Keep a ledger in the conversation or current context of each exact path actually created and the file identity when available. After a partial error or uncertain write, reconcile the specific authorized target before recording or retrying. Make intermediate notes disposable and keep source files and retained deliverables outside the cleanup set.
- Preserve working files still needed in an active iteration, including while awaiting an answer. When recording a revised complete snapshot, use a fresh path and verify it before retiring a superseded temporary snapshot. Treat waits for clarification as part of the task.
- On completion, recoverable failure or resumption of interrupted work, reconcile the ledger and remove authorized scratch that is no longer needed. Keep the sole complete representation accessible until the user can make an informed retention decision. Identify any temporary file still retained, why it is needed and what will trigger cleanup.
- Before cleanup, verify each exact path still refers to the file created by this invocation. Delete only authorized temporary files and confirm the result. If a file changed or deletion fails, preserve it and disclose the exact residual path and cause. Forced termination may prevent cleanup. Never delete preexisting files, files from other tasks, application sources, configuration, submitted documents or retained deliverables under temporary cleanup authority.
- Keep host instructions, ignore files and settings intact. Artifact creation never authorizes VCS writes or remote publication.

## Retain deliverables

At intake, record the user's retention intent from the meaning of the invocation and prior relevant turns. Carry it through analysis, follow-ups and cleanup. Update it when the user changes that intent. An instruction to keep the work or result in the conversation establishes inline-only retention in ordinary language. Permission to create temporary files does not establish a preference for a saved deliverable.

Keep a complete standalone Markdown comparison source. Deliver the focused result and provide the complete Markdown in the conversation whenever a verified, accessible copy is unavailable. Report persistence separately from analysis readiness or coverage. Apply the recorded intent:

- **Inline only.** Check the final response for any save offer, retention question or request for a destination and remove it. Create no retained file. Report actual artifact disposition if relevant.
- **Save requested.** Apply the destination rules above and keep the final standalone Markdown as the comparison source. After a successful write, use an authorized file reader on the exact new deliverable before giving the final response. Read back the entire document and compare it with the final Markdown, using bounded sequential reads if one result is incomplete and the reader supports continuation. Exclude reader metadata such as line numbers from the comparison. A write receipt or a sample of the file cannot establish that the full document matches. If reading is unavailable, denied, incomplete or shows a mismatch, distinguish the write outcome from the verification outcome and state the specific limitation. Keep the complete inline result and do not read other paths or bypass permission or tool restrictions. Ask only for missing destination information or authorization for an otherwise eligible operation.
- **No preference expressed.** Offer once at closure to save a complete Markdown copy for reuse or later export if a create-only operation is available and policy permits it. Write a retained copy only on request. After a successful save, or after the user declines retention and has had the opportunity to inspect the available representation, clean up the temporary copy within the authorized lifecycle. Disclose pending disposition and keep a complete accessible representation before cleanup.

If a later skill's explicit invocation requests a file deliverable, apply the same destination and verification rules.

Report the disposition of material files created, cleaned up, retained or left over. Preserve deliverables unless the user specifically authorizes their deletion.
