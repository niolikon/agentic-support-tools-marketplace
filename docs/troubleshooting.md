# Troubleshooting

## The plugin or skill is missing

Check that the Marketplace registration and plugin installation succeeded in the profile you are using. In Claude Code, confirm the applicable installation scope. Open a new session after installing or updating, then check the [native skill selectors](../plugins/lets/README.md#getting-started). If the installed plugin is still Engineering Assist, see [migration](installation.md#migrate-from-engineering-assist-v010).

## The Marketplace still shows an old version

If you used the quick start, run the [native update commands](../README.md#update) and start a new session. Claude Code updates the catalog first and the installed plugin in a separate step. For a pinned Git ref or a local directory, follow [update or rollback for a pinned or local installation](installation.md#update-or-roll-back-a-pinned-or-local-installation).

## LETS cannot read a work item or pull request

Check the HTTPS URL, authorize an existing read-only integration in the active runtime, and confirm the integration has permission to read that exact resource. Review also needs each PR to be explicitly associated with a Jira work item. The report distinguishes unavailable sources, permission denials and incomplete evidence. See [integration requirements](compatibility.md#integrations-and-scope).

## The review is partial or a copy cannot be saved

Check the limitations in the Markdown for missing pages, patches, revision bindings or analysis gaps, and verify that the bound integration exposes the required read capability. Review preserves verified partial evidence in the complete Markdown and surfaces material limitations in chat. To retain a Markdown copy, use an authorized destination and follow [Artifact Management](../plugins/lets/resources/artifact-management.md).

## Export cannot create the HTML report

Identify the refinement or review snapshot to export and use a fresh filename in an authorized destination. If the host denies the write, use an expressly permitted destination. Export preserves the original snapshot and reports any missing output verification.

## A linked entry or print preview leaves out details

If a fragment link lands in a closed group, open the named section and then its question, solution or finding. Expand every section and nested entry you want before opening print preview and check the preview. The report uses native browser disclosure controls.
