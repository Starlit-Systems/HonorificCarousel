# Honorific Carousel project

Honorific Carousel is a Starlit Systems companion plugin for Final Fantasy XIV. It gives each character a workspace to design, preview, save, and rotate custom titles. Caraxi's Honorific renders the live title through its public Dalamud inter-plugin communication (IPC) API. The plugin package and source use AGPL-3.0-or-later.

## Architecture

A single Windows x64 C# project targets `net10.0-windows` via `Dalamud.NET.Sdk` 15.0.0 (Dalamud API level 15). The SDK provides local Dalamud references, including the ImGui bindings for UI, Lumina for world lookup and SeString previews, and Newtonsoft.Json for title payloads. [packages.lock.json](HonorificCarousel/packages.lock.json) records the resolved DalamudPackager and DotNet.ReproducibleBuilds packages.

| Location | Responsibility |
| --- | --- |
| [HonorificCarousel.sln](HonorificCarousel.sln) and [project file](HonorificCarousel/HonorificCarousel.csproj) | Debug and Release builds, assembly version, and SDK settings |
| [Plugin.cs](HonorificCarousel/Plugin.cs) | Dalamud lifecycle, `/honocar` and `/honorcar`, framework updates, character matching, config migration, and library edits |
| [Configuration.cs](HonorificCarousel/Configuration.cs) | Dalamud-persisted character records, playback settings, sequences, and archives |
| [CarouselRunner.cs](HonorificCarousel/CarouselRunner.cs) | Timing, manual stepping, preview, title application and clearing, and IPC retry behavior |
| [HonorificIpc.cs](HonorificCarousel/HonorificIpc.cs), [HonorificTitleOption.cs](HonorificCarousel/HonorificTitleOption.cs), [TitleDesign.cs](HonorificCarousel/TitleDesign.cs) | Honorific calls, import records, and compatible title JSON parsing and serialization |
| [Windows/](HonorificCarousel/Windows) | Config and Help windows, shared dark ImGui theme with lavender and other status accents, and in-editor preview |
| [Plugin manifest](HonorificCarousel/HonorificCarousel.json), [plugin feed](pluginmaster.json), [build workflow](.github/workflows/build.yml) | Packaged metadata, versioned download entries, CI builds, and GitHub release assets |

## Current functionality and terminology

- A **source character** is identified by name and home-world row ID. The local login selects a matching source automatically. A different source remains editable, while live playback and try-on require the selected source to match the local character.
- A **rotation** is the ordered sequence for one character, with per-title durations and per-character Start/Stop and Loop. Previous and Next grant a full duration. The **archive** keeps titles with their saved durations and styles. Restoring appends to the rotation.
- The **title editor** supports text, above/below placement, color, glow, and Honorific two-color or preset gradients in Static, Pulse, or Wave mode. The editor draws an approximate SeString preview. **Try on character** sends a 10-second draft to Honorific and pauses the rotation timer.
- **Duplicate** appends an independent copy of a saved title to the same character's rotation or archive. The editor selects the copy and carries over any unsaved draft edits.
- A **linked import** has `FollowHonorific` enabled. Refresh updates unambiguous text-and-placement matches in the active sequence. A style edit makes the entry a local copy. Imported blank-title slots can hide the displayed title.

Keep the existing per-character isolation and public Honorific payload contract. Build on the shared dark theme and scaled controls. These design conventions are visible in the implementation. Earlier user approval for individual visual choices could not be reconstructed.

Future feature scope lives in [TASKS.md](TASKS.md). See [DECISIONS.md](DECISIONS.md) for compatibility rationale, [README.md](README.md) for setup, and [publishing notes](docs/PUBLISHING.md) for the project and public feed repositories.
