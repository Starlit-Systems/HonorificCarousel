# Current handoff

- **Last updated** 2026-12-08 by OpenAI Codex
- **Branch and HEAD** `main`, at the feed publication commit containing this handoff. The release source commit `7fd7db8` is tagged `v0.0.0.3`.
- **Phase** 0.0.0.3 is published. Both feeds pin the install, update, and testing URLs to the tagged ZIP. [GitHub release](https://github.com/Starlit-Systems/HonorificCarousel/releases/tag/v0.0.0.3) · [Public feed update](https://github.com/Starlit-Systems/DalamudPlugins/commit/9bd8a15b526fbf38de9fb47e75be093a6fda651b)

## Worktree and resume points

The release source includes the title duplication and command alias changes in `Plugin.cs`, `Windows/ConfigWindow.cs`, and `Windows/HelpWindow.cs`, with corresponding updates to the shared documents and README. This follow-up commit updates the source repository feed and publication records. No additional working changes are expected.

For duplication, start at `ConfigWindow.DrawEditor` and `Plugin.DuplicateTitle`. The editor keeps the current draft when it selects the new saved copy. The `Plugin` constructor registers `/honorcar` alongside `/honocar`, and `Dispose` removes the alias when registration succeeded. See [PROJECT.md](PROJECT.md) for the full file map.

## Verification and open items

- GitHub Actions succeeded for [build #23](https://github.com/Starlit-Systems/HonorificCarousel/actions/runs/48205199701) and [build #24](https://github.com/Starlit-Systems/HonorificCarousel/actions/runs/48205199840) on the tagged source commit. Verified the published ZIP at the exact download URL contains `HonorificCarousel.dll` and its manifest declares assembly version 0.0.0.3 and Dalamud API 15. Verified the raw shared feed serves 0.0.0.3 with all three matching download links.
- Local Debug and Release builds for the title duplication and alias passed with zero warnings and errors using .NET SDK 10.0.303, installed Dalamud dev assemblies, and fresh temporary output. An initial parallel build collided while the packager accessed the shared source manifest. Running the builds sequentially resolved it. The earlier documentation session encountered an `obj/project.assets.json` access error and unavailable NuGet audit endpoint. The isolated build commands use cached dependencies and a command-scoped audit override:

  ```powershell
  $carouselBuild = Join-Path ([System.IO.Path]::GetTempPath()) ('honorific-carousel-' + [guid]::NewGuid().ToString('N'))
  dotnet build .\HonorificCarousel.sln --configuration Debug --artifacts-path $carouselBuild -p:NuGetAudit=false
  dotnet build .\HonorificCarousel.sln --configuration Release --artifacts-path $carouselBuild -p:NuGetAudit=false
  ```

- A temporary smoke check called `Plugin.DuplicateTitle` in the compiled Release DLL with a fake Dalamud configuration saver. It verified playlist order, character isolation, independent copies, exact payloads including unknown fields and blank titles, durations, and a configuration serialization round trip. The solution has no automated test project.
- The local 0.0.0.3 Release build succeeded with zero warnings and errors. Its packaged manifest reports assembly version 0.0.0.3 and Dalamud API 15.
- The in-game Duplicate button, draft carryover, Honorific refresh, and both slash commands still need a live pass.

## Next steps

1. Verify both slash commands and duplication in Rotation and Archive after updating to 0.0.0.3 through Dalamud. Use the [in-game smoke test](README.md#testing) and record the results here and in [TASKS.md](TASKS.md).

## Recent history

| Date | Author or agent | Work |
| --- | --- | --- |
| 2026-11-26 | Starlit Systems and Claude Opus 5.5, per Git | Updated install documentation and pinned feed download links to release tags (`81ae5d7`, `0211f98`). |
| 2026-12-07 | Starlit Systems, per Git | Released 0.0.0.2 with the title editor, previews, archive, and playback improvements, then updated the feed (`7d43660`, `e64268b`). |
| 2026-12-07 | OpenAI Codex | Initialized shared project memory, verified the public release and feed, and reproduced a successful isolated local build. |
| 2026-12-08 | OpenAI Codex | Added saved title duplication and `/honorcar`. Verified sequential Debug and Release builds and exercised duplication against the compiled DLL with a fake config saver. |
| 2026-12-08 | OpenAI Codex | Published 0.0.0.3 and verified the release ZIP and shared raw feed. The GitHub integration returned 403 for the feed edit. A normal Git push from an isolated clone succeeded with the Starlit Systems account. |
