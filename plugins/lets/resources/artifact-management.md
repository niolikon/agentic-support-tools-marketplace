# Artifact Management

Refine and Review default to inline Markdown. Temporary working files are optional and justified by the task, such as a large inventory, coverage ledger or working notes. A retained deliverable and temporary working files have separate lifecycles.

## Choose a destination

Use the first applicable option:

1. The user's explicit destination, when the requested write and target are authorized.
2. An applicable artifact area designated by host workspace instructions, when both write purpose and destination are authorized.
3. A specific proposed path under the workspace root, with the user's approval.
4. An alternative destination requested from the user.

Resolve the effective path and verify containment, allowed destination, permission for the operation and naming safety. Check each relevant path component for aliases, links, junctions or ambiguity. Use fresh, recognizable names chosen from trusted task context. Use an operation that refuses collisions and overwrites. When the path or its permissions cannot be verified or a write is denied, keep the inline result, explain the limitation and request a permitted destination if a file is wanted. A writable path, directory presence or a prior read grants no write authority. Never switch tools or paths to evade a denial.

## Manage temporary files

- Establish authority up front for the target, working purpose, scope and later deletion. Use only bounded, necessary data in simple working files. Omit secrets and avoid raw provider envelopes.
- Keep a ledger in the conversation or current context of each exact path actually created and the file identity when available. After a partial error or uncertain write, reconcile the specific authorized target before recording or retrying. Make intermediate notes disposable and keep source files and retained deliverables outside the cleanup set.
- On completion, a recoverable failure or resumption of interrupted work, verify the paths still refer to the files created by this invocation and delete only those temporary files within the authorized lifecycle. Confirm the result. If the file changed or deletion fails, preserve it and disclose the exact residual path and cause. Forced process termination may prevent cleanup.
- Clean up scratch before waiting for a retention decision. Do not delete preexisting files, other tasks' files, application sources, configurations, submitted documents or retained deliverables. Keep host instructions, ignore files and settings intact. Artifact creation never authorizes VCS writes or remote publication.

## Retain deliverables

At intake, record the user's retention intent from the meaning of the invocation and prior relevant turns. Carry it through analysis, follow-ups and cleanup. Update it when the user changes that intent. An instruction to keep the work or result in the conversation establishes inline-only retention in ordinary language. Permission to create temporary files does not establish a preference for a saved deliverable.

Return the final standalone Markdown inline, then apply the recorded intent:

- **Inline only.** Check the final response for any save offer, retention question or request for a destination and remove it. Create no retained file. Report actual artifact disposition if relevant.
- **Save requested.** Apply the destination rules above and keep the final standalone Markdown as the comparison source. After a successful write, use an authorized file reader on the exact new deliverable before giving the final response. Read back the entire document and compare it with the final Markdown, using bounded sequential reads if one result is incomplete and the reader supports continuation. Exclude reader metadata such as line numbers from the comparison. A write receipt or a sample of the file cannot establish that the full document matches. If reading is unavailable, denied, incomplete or shows a mismatch, distinguish the write outcome from the verification outcome and state the specific limitation. Keep the inline result and do not read other paths or bypass permission or tool restrictions. Ask only for missing destination or authorization information needed to complete the requested write.
- **No preference expressed.** Offer once to save an identical Markdown copy. Write only if the user requests it.

If a later skill's explicit invocation requests a file deliverable, apply the same destination and verification rules.

Report the disposition of material files created, cleaned up, retained or left over. Preserve deliverables unless the user specifically authorizes their deletion.
