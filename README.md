# Agentic Support Tools Marketplace

Agentic Support Tools is a collection of plugins for software engineering in Codex and Claude Code.

## Plugins

| Plugin | What it does |
| --- | --- |
| [LETS](plugins/lets/README.md) | Clarify requirements, review pull requests and export shareable HTML reports. |

## Let's install

Use the commands for your client to install LETS from the stable Marketplace catalog. For a selected catalog or local snapshot, follow the [installation guide](docs/installation.md). If you have Engineering Assist v0.1.0, see the [migration guide](docs/installation.md#migrate-from-engineering-assist-v010).

### Codex

~~~sh
codex plugin marketplace add niolikon/agentic-support-tools-marketplace
codex plugin add lets@niolikon-agentic-support-tools
~~~

### Claude Code

~~~sh
claude plugin marketplace add niolikon/agentic-support-tools-marketplace
claude plugin install lets@niolikon-agentic-support-tools
~~~

Open a new session and choose a [LETS skill](plugins/lets/README.md#getting-started).

### Let's refine

Clarify requirements, ask meaningful questions and make informed technical decisions. Use [Refine a work item or Export a refinement report as HTML](plugins/lets/README.md#lets-refine).

### Let's review

Find issues and suggest focused, practical solutions. Use [Review pull requests against work items or Export a review report as HTML](plugins/lets/README.md#lets-review).

LETS focuses the chat on decisions and findings. Keep a complete Markdown record when useful, ask for more detail by ID, or export the available snapshot on request. The reports use expandable sections and run locally in a browser. LETS requires no compiler or bundled executable.

**Let's build better software.**

## Update

If you installed LETS using the quick start, run the commands for your client.

**Codex**

~~~sh
codex plugin marketplace upgrade niolikon-agentic-support-tools
~~~

**Claude Code**

~~~sh
claude plugin marketplace update niolikon-agentic-support-tools
claude plugin update lets@niolikon-agentic-support-tools
~~~

Open a new session to use the updated plugin. For a pinned or local installation, follow [update or rollback for a pinned or local installation](docs/installation.md#update-or-roll-back-a-pinned-or-local-installation).

[Compatibility](docs/compatibility.md) · [Troubleshooting](docs/troubleshooting.md) · [Release notes](RELEASE_NOTES.md)

## License

Original Agentic Support Tools material in this distribution is licensed under the [MIT License](LICENSE). The [LETS license](plugins/lets/LICENSE) and [third-party notices](plugins/lets/THIRD_PARTY_NOTICES.md) preserve the applicable copyright and permission notice for included Refine and Review material.
