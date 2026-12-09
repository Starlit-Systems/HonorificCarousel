# Decisions and lessons

## User-approved

- **2026-12-08 · Test through GitHub releases.** The maintainer installs updates through the Dalamud feed. When asked to push changes for testing, follow the tagged release and feed workflow in [publishing notes](docs/PUBLISHING.md).
- **2026-12-07 · Repository-owned project memory.** The user requested a permanent handoff usable across AI providers. Keep agent instructions and current handoff in separate root files. Update the shared memory during and after meaningful work. Use the repository as the source for continuity.

## Established in code or Git history

These choices are supported by the cited evidence. Prior user approval and rejected alternatives are recorded only where they can be established.

| Decision | Rationale and evidence |
| --- | --- |
| Use Honorific's public IPC for game-facing behavior | `Honorific.GetCharacterTitleList` looks up saved JSON by character name and home-world ID. `Honorific.SetCharacterTitle` and `Honorific.ClearCharacterTitle` act on the local object index. The runner tracks the assigned entity ID so it can avoid clearing a different entity. [HonorificIpc.cs](HonorificCarousel/HonorificIpc.cs), [CarouselRunner.cs](HonorificCarousel/CarouselRunner.cs) |
| Keep the title payload compatible with Honorific | `TitleDesign` models Honorific IPC 3.x fields, preserves unknown JSON on edit, and keeps palette IDs, null defaults, and the Pulse/Wave/Static numeric values compatible. The public payload can represent the two-color gradient and preset IDs. Arbitrary gradient stops are available inside Honorific's development builder and have no public payload field. The editor uses approximations and delegates actual rendering to Honorific. [TitleDesign.cs](HonorificCarousel/TitleDesign.cs), [TitlePreview.cs](HonorificCarousel/Windows/TitlePreview.cs) |
| Refresh linked rotation entries conservatively | Honorific's list has no preset IDs. Refresh uses title text and above/below placement and skips ambiguous matches. Style edits detach the copy, duration-only edits retain linkage, and refresh leaves archived styling intact. [Plugin.cs](HonorificCarousel/Plugin.cs), `RefreshSequenceItemsFromAvailableTitles` and `SaveTitle` |
| Duplicate the saved payload as an independent local title | Copy the JSON verbatim to preserve unknown Honorific fields and blank-title slots. Appending within the current list preserves the existing rotation order and keeps archived copies out of playback. Leave the draft in the editor so it can be saved to the copy. [Plugin.cs](HonorificCarousel/Plugin.cs), `DuplicateTitle`, and [ConfigWindow.cs](HonorificCarousel/Windows/ConfigWindow.cs), `DrawEditor` |
| Retain older saved rotations | `MoveLegacySequence` migrates an old top-level sequence to the first configured source. When that destination is empty, it inherits the legacy Enabled and Loop values. Preserve the fallback for incomplete legacy title JSON in the runner. [Plugin.cs](HonorificCarousel/Plugin.cs), [CarouselRunner.cs](HonorificCarousel/CarouselRunner.cs) |
| Pin each feed entry to its exact release tag | `0211f98` documents the failed `releases/latest` approach. A cached feed could still list an older version, while the URL delivered the newer ZIP. Dalamud rejected that version mismatch. Keep the entry's assembly version aligned with all three download URLs. [Historical fix](https://github.com/starlit-systems/HonorificCarousel/commit/0211f980a90eeb6f34d9eee0aafcbe9d2122c652) |
| Inspect staged changes before publication | `ceef44a` included a stale staged README while updating SubLedger. `b6ee0ae` restored the intended README. Inspect `git diff --cached` to catch unrelated changes. |

## Verification lessons and open assumptions

- **2026-12-07 · Local build.** The default Release build failed during restore because it could not write the existing `obj/project.assets.json`. NuGet audit access also failed. A fresh temporary artifacts directory with `NuGetAudit=false` restored, compiled, and packaged successfully. The root cause of the existing file's access failure was not established. Use the scoped workaround in [HANDOFF.md](HANDOFF.md) if the environment reproduces both issues.
- Historical discussions about broader architecture, visual alternatives, and future feature approval were unavailable. Treat the proposals in [TASKS.md](TASKS.md) as agent suggestions until approved.
