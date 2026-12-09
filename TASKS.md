# Tasks

## User-requested

| Priority | Status | Work |
| --- | --- | --- |
| Current | Complete | Establish provider-independent project memory and preserve the verified baseline. See [HANDOFF.md](HANDOFF.md). |
| Current | Implemented | Duplicate saved titles in Rotation and Archive and add `/honorcar` as an alias for `/honocar`. In-game smoke test pending. |
| Ongoing | Required | Update the handoff and affected documents during and before completing each meaningful development task. See [AGENTS.md](AGENTS.md). |

## Agent proposals

| Suggested priority | Status | Work and dependencies |
| --- | --- | --- |
| First verification opportunity | Proposed | Run the [in-game smoke test](README.md#testing) against 0.0.0.2. Requires FFXIV, XIVLauncher/Dalamud, and Honorific. Use two configured characters to exercise selection and isolation. |
| Backlog | Proposed technical debt | Consider automated coverage for title JSON compatibility, import matching, and runner timing when those areas next change. The solution currently has no test project. |
| Future feature | Deferred | Revisit arbitrary gradient stops if upstream Honorific exposes them in public IPC and the user wants the feature. See [DECISIONS.md](DECISIONS.md). |

No application defect was confirmed during the documentation review. The local restore access issue is recorded in [HANDOFF.md](HANDOFF.md). The earlier feed version mismatch is a resolved issue in [DECISIONS.md](DECISIONS.md).
