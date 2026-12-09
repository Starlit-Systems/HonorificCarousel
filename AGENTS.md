# Working on Honorific Carousel

These instructions apply to every coding agent, including Codex, Gemini, Claude, and other tools. This repository is the durable project memory. A handoff must be usable from a fresh checkout without any previous chat or provider-specific memory. Use this file as the shared source for agent instructions. If a tool needs its own instruction file, have it point here and flag any conflicting guidance.

## Start each development session

1. Read this file, [HANDOFF.md](HANDOFF.md), and [PROJECT.md](PROJECT.md) before changing anything. Read [TASKS.md](TASKS.md) for scope, [DECISIONS.md](DECISIONS.md) for relevant constraints, and [README.md](README.md) or [publishing notes](docs/PUBLISHING.md) when working in those areas.
2. Inspect `git status --short --branch`, the current commit, relevant diffs, and the code that implements the behavior. Reconcile stale documentation against the current tree. Ask about conflicting edits when necessary to avoid overwriting someone else's work.
3. Preserve existing unrelated changes, established preferences, and intentional decisions. Document the reasoning for any proposed reversal and obtain approval when appropriate. Destructive Git operations require explicit authorization.

## Development rules

- Follow [.editorconfig](.editorconfig) and the surrounding C# style. Keep changes scoped and reuse the existing plugin, runner, IPC, and window boundaries.
- Use the public Honorific IPC for title import and nameplate playback. Keep playback scoped to the matching local character. Preserve existing saved configurations and Honorific payload compatibility when changing those paths. See [DECISIONS.md](DECISIONS.md) for the recorded rationale.
- For relevant UI changes, reuse the shared ImGui theme, scaling, and preview helpers. Keep player-facing instructions consistent with the in-game Help window.
- Verify affected paths using the build and runtime checks in [README.md](README.md). Follow the [publishing notes](docs/PUBLISHING.md) for release work and preserve the version-pinned download URLs.

## Leave a usable handoff

1. At meaningful checkpoints during long tasks, update [HANDOFF.md](HANDOFF.md) with recoverable progress, including partial changes, relevant file or symbol names, and what to do next.
2. Before the final response for every meaningful development task, update [HANDOFF.md](HANDOFF.md) and every affected shared document. This is part of completing the task and also applies when the work ends with a blocker. Keep the current status, date, known agent identity, branch, checked-out commit, uncommitted changes, verification, and ordered next steps current.
3. Keep a concise dated handoff history with agent attribution when known. Record useful failed attempts, unexpected findings, compatibility issues, unsuccessful tests, and unresolved questions or disagreements. State which results were verified, which work remains untested, and which items are assumptions or proposals.
4. Keep [PROJECT.md](PROJECT.md) accurate, record enduring rationale and lessons in [DECISIONS.md](DECISIONS.md), track scope and approval in [TASKS.md](TASKS.md), and record meaningful changes in [CHANGELOG.md](CHANGELOG.md). Update setup and usage in [README.md](README.md) as needed. Remove stale current-state notes while preserving useful history.
5. Use concise notes and links to files, symbols, commits, and evidence. Avoid duplicate explanations and chat transcripts. Never record passwords, API keys, tokens, private credentials, or other secrets.
