# Troubleshooting

## The plugin or skill is missing

Check that the Marketplace registration and plugin installation succeeded in the profile you are using. In Claude Code, confirm the applicable installation scope. Open a new session after installing or updating, then check the [native skill selectors](../plugins/lets/README.md#getting-started). If the installed plugin is still Engineering Assist, see [migration](installation.md#migrate-from-engineering-assist-v010).

## The Marketplace still shows an old version

If you used the quick start, run the [native update commands](../README.md#update) and start a new session. Claude Code updates the catalog first and the installed plugin in a separate step. For a pinned Git ref or a local directory, follow [update or rollback for a pinned or local installation](installation.md#update-or-roll-back-a-pinned-or-local-installation).

## LETS cannot read a work item or pull request

Check the HTTPS URL, authorize an existing read-only integration in the active runtime, and confirm the integration has permission to read that exact resource. Review also needs each PR to be explicitly associated with a Jira work item. The report distinguishes unavailable sources, permission denials and incomplete evidence. See [integration requirements](compatibility.md#integrations-and-scope).

## Review cannot run or save a report

Check your [Review toolchain](compatibility.md#review-toolchains) and the permitted input channel. With .NET, check for the SDK, matching reference pack and runtime, and an approved local build root. A runtime alone cannot compile Review. If the build receipt cannot be verified, keep the artifacts out of use and ask the workspace administrator to resolve the build directory issue. If the host denies compilation, execution or a write, respect that decision and consult the environment administrator. To save JSON and HTML, explicitly authorize an exact existing output directory that the host allows the skill to write to. The batch must be complete to save the pair.
