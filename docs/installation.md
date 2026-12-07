# Installation and lifecycle

For a regular install, start with [Let's install](../README.md#lets-install). This guide covers updating, installing from a selected Git ref or local snapshot, migrating from Engineering Assist, and removal.

## Update a regular installation

Use the [native update commands](../README.md#update) for an unpinned Marketplace registration. On Codex, the marketplace upgrade refreshes the installed LETS plugin. On Claude Code, refresh the marketplace first, then run the plugin update from the same installation scope. Start a new session and check the installed version.

## Install from a pinned Git ref

Choose a Marketplace release and check that its tag points to the desired full commit. Run the commands in your normal runtime profile. The Claude Code examples use user scope.

~~~powershell
$catalogUri = 'https://github.com/niolikon/agentic-support-tools-marketplace'
$catalogRef = Read-Host 'Verified Marketplace release tag'
~~~

### Codex

~~~powershell
codex plugin marketplace add "$catalogUri" --ref "$catalogRef" --json
codex plugin add lets@niolikon-agentic-support-tools --json
~~~

### Claude Code

~~~powershell
claude plugin marketplace add "${catalogUri}#${catalogRef}" --scope user --json
claude plugin install lets@niolikon-agentic-support-tools --scope user --json
~~~

Open a new session. Check the plugin version and confirm the four native selectors for your LETS snapshot are available (Refine, Review and both HTML exporters in 0.5.0). Both clients keep using the selected ref when you refresh a pinned registration. To change versions, follow [the snapshot replacement procedure](#update-or-roll-back-a-pinned-or-local-installation).

## Install from a local snapshot

Verify the archive and unpack it to a new directory. Use either the full `agentic-support-tools-vX.Y.Z.zip` snapshot or the individual `lets-vX.Y.Z.zip` package. Both provide an extracted catalog root containing `.agents/plugins/marketplace.json` and `.claude-plugin/marketplace.json`. Use the directory as the source for these commands and keep it available to the runtime. The two catalogs share an identifier. Use the pinned or local replacement procedure when switching sources in the same profile.

~~~powershell
$snapshot = Read-Host 'Absolute path to the verified snapshot root'
~~~

### Codex

~~~powershell
codex plugin marketplace add "$snapshot" --json
codex plugin add lets@niolikon-agentic-support-tools --json
~~~

### Claude Code

~~~powershell
claude plugin marketplace add "$snapshot" --scope user --json
claude plugin install lets@niolikon-agentic-support-tools --scope user --json
~~~

## Migrate from Engineering Assist v0.1.0

LETS uses a new plugin ID. Uninstall Engineering Assist before installing LETS. Follow the steps for your registration and use the same runtime profile and installation scope. The Claude Code commands were verified at user scope. Run one command at a time and stop if a command fails.

### Unpinned catalog

Keep the Marketplace registered. Uninstall Engineering Assist, refresh the catalog and install LETS once the refreshed catalog offers it.

#### Codex unpinned migration

~~~powershell
codex plugin remove engineering-assist@niolikon-agentic-support-tools --json
codex plugin marketplace upgrade niolikon-agentic-support-tools --json
codex plugin add lets@niolikon-agentic-support-tools --json
codex plugin list --marketplace niolikon-agentic-support-tools --json
~~~

#### Claude Code unpinned migration

~~~powershell
claude --bare plugin uninstall engineering-assist@niolikon-agentic-support-tools --scope user --json
claude --bare plugin marketplace update niolikon-agentic-support-tools --json
claude --bare plugin install lets@niolikon-agentic-support-tools --scope user --json
claude --bare plugin list --json
~~~

### Pinned catalog

Uninstall Engineering Assist, remove the old Marketplace registration and register the verified successor ref before installing LETS. If you use other plugins from this Marketplace, plan their reinstalls before removing the registration.

Set `$catalogUri` and `$catalogRef` as in the [pinned installation](#install-from-a-pinned-git-ref). Stop on any error and check the active registration before continuing.

#### Codex pinned migration

~~~powershell
codex plugin remove engineering-assist@niolikon-agentic-support-tools --json
codex plugin marketplace remove niolikon-agentic-support-tools --json
codex plugin marketplace add "$catalogUri" --ref "$catalogRef" --json
codex plugin add lets@niolikon-agentic-support-tools --json
codex plugin list --marketplace niolikon-agentic-support-tools --json
~~~

#### Claude Code pinned migration

~~~powershell
claude --bare plugin uninstall engineering-assist@niolikon-agentic-support-tools --scope user --json
claude --bare plugin marketplace remove niolikon-agentic-support-tools --scope user --json
claude --bare plugin marketplace add "${catalogUri}#${catalogRef}" --scope user --json
claude --bare plugin install lets@niolikon-agentic-support-tools --scope user --json
claude --bare plugin details lets@niolikon-agentic-support-tools
claude --bare plugin list --json
~~~

Check that LETS is active and Engineering Assist has been removed from the active registry. Open a new session to use the LETS selectors.

## Update or roll back a pinned or local installation

Verify the snapshot you intend to use, then [remove the current plugin and registration](#remove). Follow the [pinned Git instructions](#install-from-a-pinned-git-ref) or the [local snapshot instructions](#install-from-a-local-snapshot) with the selected source. For a rollback across the v0.1.0 rename, use the historical plugin ID and instructions from that release's snapshot. Open a new session and check the installed version.

## Remove

Run the command for your client in the same runtime profile and installation scope.

~~~sh
codex plugin remove lets@niolikon-agentic-support-tools --json
~~~

~~~sh
claude plugin uninstall lets@niolikon-agentic-support-tools --scope user --json
~~~

If nothing else uses this registration, remove it too.

~~~sh
codex plugin marketplace remove niolikon-agentic-support-tools --json
~~~

~~~sh
claude plugin marketplace remove niolikon-agentic-support-tools --scope user --json
~~~

## Verify a downloaded snapshot

Compare the archive SHA-256 with the checksum in the trusted release record before unpacking it.

~~~powershell
Get-FileHash -Algorithm SHA256 -LiteralPath 'ARCHIVE.zip'
~~~

After extraction, compare every file's SHA-256 with the `files` entries in `release-integrity.json` for the Marketplace snapshot or `component-integrity.json` for the individual LETS package. Check for extra files in addition to the manifest itself. The two manifests carry the same LETS payload SHA-256. See the [release notes](../RELEASE_NOTES.md).
