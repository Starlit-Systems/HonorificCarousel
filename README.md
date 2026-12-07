# Honorific Carousel

Honorific Carousel lets you design, preview, and rotate custom FFXIV titles. Each character has a timed rotation and an archive. Caraxi’s Honorific renders the in-game titles through its public plugin API.

## Custom Plugin Repository

Add the Starlit Systems repository URL in Dalamud. It lists every Starlit Systems plugin:

```text
https://raw.githubusercontent.com/starlit-systems/DalamudPlugins/main/pluginmaster.json
```

Install and enable Honorific from the official Dalamud plugin list for import and nameplate playback.

## In Game

Enable Honorific Carousel and open it with `/honocar`. Add your character under **Characters**.

- **Rotation** lets you design a title with text color, glow, above/below-name placement, and Honorific’s two-color and preset gradients in Static, Pulse, or Wave mode. Drag a title by its handle to reorder it.
- **Try on character** shows the draft through Honorific for 10 seconds and pauses the rotation timer during the preview. The editor preview approximates preset colors. The in-game title uses Honorific’s color, animation, and quote settings.
- **Import** loads saved Honorific titles for the selected character. Refresh updates linked imports with an unambiguous text and placement match. Editing the style in Carousel makes it a local copy. Archived copies keep their saved styling.
- **Archive** keeps a title and its duration out of playback. Restore puts it at the end of the rotation. Delete removes it from that character’s Carousel library.
- **Previous** and **Next** switch immediately and give the selected title its full duration. The controls wrap with **Loop** enabled. Playback applies to the matching logged-in character.

Honorific’s public API exposes saved title effects, including its two-color gradient and preset palettes. Honorific’s development gradient builder can preview arbitrary color-stop layouts inside Honorific. Those layouts have no field in the public title payload.
