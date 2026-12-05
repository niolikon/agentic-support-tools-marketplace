# Agentic Support Tools Marketplace

This marketplace distributes Engineering Assist for Codex and Claude Code. The qualified configuration uses Windows 11 x64, Codex CLI 0.173.0 and Claude Code 2.1.332. See the [plugin guide](plugins/engineering-assist/README.md) for workflow prerequisites.

## Install

Use the reviewed Marketplace Git URL and publication ref for a pinned install. For an offline install use the absolute path of a verified, unpacked snapshot. Replace `SOURCE` below with the selected source. For a pinned Git source, add `--ref REF` to the Codex marketplace command and append `#REF` to the Claude Code source.

```text
codex plugin marketplace add SOURCE --json
codex plugin add engineering-assist@niolikon-agentic-support-tools --json

claude plugin marketplace add SOURCE --scope user --json
claude plugin install engineering-assist@niolikon-agentic-support-tools --scope user --json
```

Open a new session and check the installed plugin and its manifest version. Keep the Git ref or snapshot you validated available.

## Update or roll back an installation

Verify the intended snapshot first. For a pinned or local source, remove the installed plugin and its registration, then install from the selected snapshot in the same profile or scope. A previously verified snapshot can be selected in the same way. If the registration is shared by other installed plugins, record their identities and versions and plan their reinstalls before removing it.

## Remove

```text
codex plugin remove engineering-assist@niolikon-agentic-support-tools --json
claude plugin uninstall engineering-assist@niolikon-agentic-support-tools --scope user --json
```

If nothing else uses this registration, remove it from the same profile or scope.

```text
codex plugin marketplace remove niolikon-agentic-support-tools --json
claude plugin marketplace remove niolikon-agentic-support-tools --scope user --json
```

## Verify the download

Compare the ZIP SHA-256 with the checksum from the trusted release record. Unpack into a new directory. Compare every file against the SHA-256 entries in `release-integrity.json` and check for extra files. The checksum verifies the bytes relative to the trusted release record. Review the [release notes](RELEASE_NOTES.md).

## License

Original Agentic Support Tools material in this distribution is licensed under the [MIT License](LICENSE). Engineering Assist also includes original and adapted Refine and Review material under MIT. The [Engineering Assist license](plugins/engineering-assist/LICENSE) and [third-party notices](plugins/engineering-assist/THIRD_PARTY_NOTICES.md) preserve the applicable copyright and permission notice.
