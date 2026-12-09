using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using static HonorificCarousel.Windows.CarouselTheme;

namespace HonorificCarousel.Windows;

public sealed class HelpWindow : Window, IDisposable
{
    public HelpWindow() : base("Honorific Carousel Help###HonorificCarouselHelp")
    {
        Size = S(545, 400);
        SizeCondition = ImGuiCond.FirstUseEver;
    }

    public void Dispose() { }
    public override void PreDraw() => Push();
    public override void PostDraw() => Pop();

    public override void Draw()
    {
        Section("Create and import",
            "Add your character under Characters. In Rotation, choose New title to design a title. Select a saved title and choose Duplicate to open an independent copy in the same list. Under Import, load saved Honorific titles and add one to your rotation. Refresh updates linked imports when Honorific has a single matching title. Saving a style edit makes that copy yours.");
        Section("Preview and play",
            "Install and load Honorific for nameplate playback. Try on character sends the current draft to Honorific for 10 seconds, then resumes the rotation where you left off. The editor preview approximates preset colors. Honorific applies your nameplate color and animation settings in game.");
        Section("Reorder and archive",
            "Drag a rotation handle onto another title to move it there. Archive keeps the title and duration in this character’s library. Restore adds it to the end of the rotation. Delete permanently removes the title from Carousel.");
        Section("Playback controls",
            "Start plays the selected character’s rotation when you are logged into that character. Next and Previous play the chosen title immediately for its full duration. They wrap when Loop is enabled.");
    }

    private static void Section(string heading, string text)
    {
        ImGui.TextColored(Lavender, heading);
        ImGui.TextWrapped(text);
        ImGui.Spacing();
    }
}
