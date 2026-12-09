# Honorific Carousel

Honorific Carousel lets you design, preview, and rotate custom FFXIV titles. Each character has a timed rotation and an archive. Caraxi’s Honorific renders the in-game titles through its public plugin API.

## Custom Plugin Repository

Add the Starlit Systems repository URL in Dalamud. It lists every Starlit Systems plugin:

```text
https://raw.githubusercontent.com/starlit-systems/DalamudPlugins/main/pluginmaster.json
```

Install and enable Honorific from the official Dalamud plugin list for import and nameplate playback.

## In Game

Enable Honorific Carousel and open it with `/honocar` or `/honorcar`. Add your character under **Characters**.

- **Rotation** lets you design a title with text color, glow, above/below-name placement, and Honorific’s two-color and preset gradients in Static, Pulse, or Wave mode. Drag a title by its handle to reorder it.
- **Try on character** shows the draft through Honorific for 10 seconds and pauses the rotation timer during the preview. The editor preview approximates preset colors. The in-game title uses Honorific’s color, animation, and quote settings.
- **Import** loads saved Honorific titles for the selected character. Refresh updates linked imports with an unambiguous text and placement match. Editing the style in Carousel makes it a local copy. Archived copies keep their saved styling.
- **Duplicate** appears when you select a saved title. It adds an independent copy with the same text, styling, and duration to the end of the same list and selects it for editing. Any unsaved edits carry over to the copy's editor. Click **Save** to apply those edits to the copy.
- **Archive** keeps a title and its duration out of playback. Restore puts it at the end of the rotation. Delete removes it from that character’s Carousel library.
- **Previous** and **Next** switch immediately and give the selected title its full duration. The controls wrap with **Loop** enabled. Playback applies to the matching logged-in character.

Honorific’s public API exposes saved title effects, including its two-color gradient and preset palettes. Honorific’s development gradient builder can preview arbitrary color-stop layouts inside Honorific. Those layouts have no field in the public title payload.

## Building from Source

Use Windows x64, the .NET 10 SDK, and API 15-compatible Dalamud development assemblies. On Windows, the SDK looks for `Dalamud.dll` in `%AppData%\XIVLauncher\addon\Hooks\dev`. Set `DALAMUD_HOME` to the directory containing the assemblies if they are installed elsewhere. The [CI workflow](.github/workflows/build.yml) shows how to download and unpack the Dalamud development distribution on a fresh machine.

Run from the repository root:

```powershell
dotnet build .\HonorificCarousel.sln --configuration Debug
dotnet build .\HonorificCarousel.sln --configuration Release
```

The Debug DLL is `HonorificCarousel/bin/x64/Debug/HonorificCarousel.dll`. The Release build produces `HonorificCarousel/bin/x64/Release/HonorificCarousel/latest.zip`. To run a local build, add the Debug DLL as a Dalamud dev plugin, enable Honorific and Honorific Carousel, and open `/honocar`. Dalamud saves character and playback settings through its plugin configuration system.

## Testing

The solution has no automated test project. CI builds and packages the plugin. To smoke-test runtime behavior with FFXIV, Dalamud, and Honorific:

1. Open and close the config window with both `/honocar` and `/honorcar`. Add the current character. Create a title, try it on, and check text placement and effects. Start a rotation, try on an edited draft, and verify playback resumes after 10 seconds.
2. Import a saved title. Change its style in Honorific and refresh in Carousel to check the linked update. Edit the imported style in Carousel and verify a subsequent refresh preserves the local style.
3. Reorder titles, archive and restore one, and exercise Previous, Next, and Loop. Restart the plugin and check that each character's order, duration, and archive persist.
4. Change characters and verify the selected source follows the matching login. Select a different source and verify playback does not apply to the current character.
5. Duplicate a title in Rotation and another in Archive. Check that the copies appear at the end of their lists with the original styling and duration. Make an unsaved edit to a title, duplicate it, and save the carried-over draft on the copy. Verify the original is unchanged. Duplicate a linked import and verify a refresh changes only the linked original. Restart the plugin and check that the copies persist.

See the [publishing notes](docs/PUBLISHING.md) for releases. For project continuity and the latest verification results, start with [AGENTS.md](AGENTS.md) and [HANDOFF.md](HANDOFF.md).
