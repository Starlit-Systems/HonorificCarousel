# Current handoff

- **Last updated** 2026-12-08 by OpenAI Codex
- **Branch and HEAD** `main` at `e64268b92a8f20e8b2cc18fd34bcdd8db6919812`, matching the local `origin/main` tracking ref when inspected
- **Phase** Early public release. `v0.0.0.2` tags `7d43660`. The following commit, `e64268b`, updates this repository's feed. The separate public feed also lists 0.0.0.2. [GitHub release](https://github.com/starlit-systems/HonorificCarousel/releases/tag/v0.0.0.2) · [Public feed update](https://github.com/starlit-systems/DalamudPlugins/commit/eb5e73ad0683ab2e80a15a03259de88e1c683595)

## Worktree and resume points

The worktree already contained the uncommitted shared project documents and edits to `README.md` and `docs/PUBLISHING.md`. The title duplication and command alias changes are uncommitted in `Plugin.cs`, `Windows/ConfigWindow.cs`, and `Windows/HelpWindow.cs`, with corresponding updates to the shared documents and README.

For duplication, start at `ConfigWindow.DrawEditor` and `Plugin.DuplicateTitle`. The editor keeps the current draft when it selects the new saved copy. The `Plugin` constructor registers `/honorcar` alongside `/honocar`, and `Dispose` removes the alias when registration succeeded. See [PROJECT.md](PROJECT.md) for the full file map.

## Verification and open items

- GitHub Actions succeeded for [main build #22](https://github.com/starlit-systems/HonorificCarousel/actions/runs/47918957260) and [tag build #21](https://github.com/starlit-systems/HonorificCarousel/actions/runs/47918621780). GitHub lists `HonorificCarousel.zip` on the release, and the public feed points to that exact tag.
- Local Debug and Release builds for the title duplication and alias passed with zero warnings and errors using .NET SDK 10.0.303, installed Dalamud dev assemblies, and fresh temporary output. An initial parallel build collided while the packager accessed the shared source manifest. Running the builds sequentially resolved it. The earlier documentation session encountered an `obj/project.assets.json` access error and unavailable NuGet audit endpoint. The isolated build commands use cached dependencies and a command-scoped audit override:

  ```powershell
  $carouselBuild = Join-Path ([System.IO.Path]::GetTempPath()) ('honorific-carousel-' + [guid]::NewGuid().ToString('N'))
  dotnet build .\HonorificCarousel.sln --configuration Debug --artifacts-path $carouselBuild -p:NuGetAudit=false
  dotnet build .\HonorificCarousel.sln --configuration Release --artifacts-path $carouselBuild -p:NuGetAudit=false
  ```

- A temporary smoke check called `Plugin.DuplicateTitle` in the compiled Release DLL with a fake Dalamud configuration saver. It verified playlist order, character isolation, independent copies, exact payloads including unknown fields and blank titles, durations, and a configuration serialization round trip. The solution has no automated test project.
- The in-game Duplicate button, draft carryover, Honorific refresh, and both slash commands still need a live pass. The changes have not been released.

## Next steps

1. Publish `v0.0.0.3` and verify the release asset before updating both Dalamud feeds, following [publishing notes](docs/PUBLISHING.md). The maintainer requested GitHub as the update and testing path.
2. Verify both slash commands and duplication in Rotation and Archive using the [in-game smoke test](README.md#testing). Record the results here and in [TASKS.md](TASKS.md).

## Recent history

| Date | Author or agent | Work |
| --- | --- | --- |
| 2026-11-26 | Starlit Systems and Claude Opus 5.5, per Git | Updated install documentation and pinned feed download links to release tags (`81ae5d7`, `0211f98`). |
| 2026-12-07 | Starlit Systems, per Git | Released 0.0.0.2 with the title editor, previews, archive, and playback improvements, then updated the feed (`7d43660`, `e64268b`). |
| 2026-12-07 | OpenAI Codex | Initialized shared project memory, verified the public release and feed, and reproduced a successful isolated local build. |
| 2026-12-08 | OpenAI Codex | Added saved title duplication and `/honorcar`. Verified sequential Debug and Release builds and exercised duplication against the compiled DLL with a fake config saver. |
