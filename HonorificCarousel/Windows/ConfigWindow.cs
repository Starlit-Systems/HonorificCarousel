using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using static HonorificCarousel.Windows.CarouselTheme;

namespace HonorificCarousel.Windows;

public sealed class ConfigWindow : Window, IDisposable
{
    private enum Page { Rotation, Archive, Import, Characters }

    private const string ReorderPayload = "HONOCAR_TITLE";
    private readonly Plugin plugin;
    private Page page;
    private HonorificSourceCharacter? observedSource;
    private CarouselSequenceItem? selected;
    private CarouselSequenceItem? dragging;
    private CarouselSequenceItem? deleteTarget;
    private TitleDesign? draft;
    private int duration;

    public ConfigWindow(Plugin plugin) : base("Honorific Carousel###HonorificCarouselConfig")
    {
        this.plugin = plugin;
        Size = S(930, 630);
        SizeCondition = ImGuiCond.FirstUseEver;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = S(760, 480),
            MaximumSize = new Vector2(float.MaxValue),
        };
        Flags = ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse;
    }

    public void Dispose() { }
    public override void PreDraw() => Push();
    public override void PostDraw() => Pop();
    public override void OnClose() => plugin.CarouselRunner.EndPreview();

    public override void Draw()
    {
        var source = plugin.SelectedSource;
        if (source != observedSource)
        {
            observedSource = source;
            selected = null;
            draft = null;
            dragging = null;
            deleteTarget = null;
        }

        DrawHeader(source);
        var childFlags = ImGuiWindowFlags.AlwaysUseWindowPadding;
        if (ImGui.BeginChild("##navigation", new Vector2(S(150), 0), true, childFlags))
            DrawNavigation(source);
        ImGui.EndChild();
        ImGui.SameLine();

        if (ImGui.BeginChild("##workspace", Vector2.Zero, false, childFlags))
        {
            if (page == Page.Characters || source == null)
                DrawCharacters();
            else if (page == Page.Import)
                DrawImport();
            else
                DrawLibrary(source, page == Page.Archive);
        }
        ImGui.EndChild();
    }

    private void DrawHeader(HonorificSourceCharacter? source)
    {
        var origin = ImGui.GetCursorScreenPos();
        var list = ImGui.GetWindowDrawList();
        var center = origin + S(16, 16);
        list.AddCircleFilled(center, S(15), U32(Frame));
        list.AddCircle(center, S(15), U32(Lavender), 32, S(1));
        list.AddCircle(center, S(8), U32(Blue), 24, S(1.5f));
        list.AddCircleFilled(center + S(6, -5), S(3), U32(Pink));
        ImGui.Dummy(S(32, 33));
        ImGui.SameLine();
        ImGui.BeginGroup();
        ImGui.TextColored(Lavender, "Honorific Carousel");
        ImGui.TextDisabled(source?.Name ?? "Select a character to begin");
        ImGui.EndGroup();
        GradientLine();

        if (source == null)
            return;

        var enabled = source.Enabled;
        if (ImGui.Button(enabled ? "Stop" : "Start"))
            plugin.SetEnabled(!enabled);
        ImGui.SameLine();

        var runner = plugin.CarouselRunner;
        DrawStep("Previous", -1);
        ImGui.SameLine();
        DrawStep("Next", 1);
        ImGui.SameLine();

        var loop = source.Loop;
        if (ImGui.Checkbox("Loop", ref loop))
            plugin.SetLoop(loop);

        if (!plugin.HonorificIpc.IsAvailable)
            ImGui.TextColored(Pink, "Waiting for Honorific");
        else if (!plugin.IsSelectedSourceLocal)
            ImGui.TextDisabled("Log into this character for playback.");
        else if (!source.Enabled && !runner.IsPreviewing)
            ImGui.TextDisabled(runner.StatusText);
        else
            ImGui.TextColored(Mint, runner.StatusText);
    }

    private void DrawStep(string label, int direction)
    {
        var runner = plugin.CarouselRunner;
        ImGui.BeginDisabled(!runner.CanStep(direction));
        if (ImGui.Button(label))
            runner.Step(direction);
        ImGui.EndDisabled();
    }

    private void DrawNavigation(HonorificSourceCharacter? source)
    {
        var position = ImGui.GetWindowPos() + S(1, 1);
        var end = ImGui.GetWindowPos() + ImGui.GetWindowSize() - S(1, 1);
        ImGui.GetWindowDrawList().AddRectFilledMultiColor(position, end,
            U32(new Vector4(.22f, .34f, .60f, .32f)), U32(new Vector4(.30f, .22f, .53f, .19f)),
            U32(new Vector4(.63f, .24f, .51f, .25f)), U32(new Vector4(.28f, .20f, .44f, .14f)));

        ImGui.BeginDisabled(source == null);
        NavigationItem(source == null ? "Rotation" : $"Rotation  {source.Sequence.Count}", Page.Rotation);
        NavigationItem(source == null ? "Archive" : $"Archive  {source.Archive.Count}", Page.Archive);
        NavigationItem("Import", Page.Import);
        ImGui.EndDisabled();
        ImGui.Separator();
        NavigationItem("Characters", Page.Characters);
        if (ImGui.Selectable("Help"))
            plugin.ToggleHelpUi();
    }

    private void NavigationItem(string label, Page target)
    {
        if (!ImGui.Selectable($"{label}###nav{target}", page == target, ImGuiSelectableFlags.None, new Vector2(0, S(25))))
            return;

        if (target is Page.Rotation or Page.Archive && page != target)
        {
            if (selected != null)
            {
                var source = plugin.SelectedSource;
                var titles = target == Page.Archive ? source?.Archive : source?.Sequence;
                if (titles?.Contains(selected) != true)
                {
                    selected = null;
                    draft = null;
                }
            }
            else if (target == Page.Archive)
            {
                draft = null;
            }
        }

        page = target;
    }

    private void DrawLibrary(HonorificSourceCharacter source, bool archived)
    {
        var width = ImGui.GetContentRegionAvail().X;
        if (ImGui.BeginChild("##titleList", new Vector2(width * .45f, 0), true, ImGuiWindowFlags.AlwaysUseWindowPadding))
            DrawTitleList(source, archived);
        ImGui.EndChild();
        ImGui.SameLine();
        if (ImGui.BeginChild("##editor", Vector2.Zero, true, ImGuiWindowFlags.AlwaysUseWindowPadding))
        {
            if (draft != null)
                DrawEditor(source, archived, draft);
            else
                ImGui.TextDisabled(archived ? "Select a title to edit or restore it." : "Select a title or create one.");
            DrawDeleteConfirmation(source);
        }
        ImGui.EndChild();
    }

    private void DrawTitleList(HonorificSourceCharacter source, bool archived)
    {
        ImGui.TextColored(Lavender, archived ? "Archive" : "Rotation");
        if (!archived)
        {
            if (ImGui.Button("+ New title", new Vector2(-1, 0)))
                OpenEditor(null);
            if (source.Sequence.Count > 1)
                ImGui.TextDisabled("Drag the handle to reorder.");
        }

        ImGui.Separator();
        var titles = archived ? source.Archive : source.Sequence;
        if (titles.Count == 0)
            ImGui.TextDisabled(archived ? "No archived titles." : "No titles in rotation.");

        var moveFrom = -1;
        var moveTo = -1;
        for (var i = 0; i < titles.Count; i++)
        {
            var item = titles[i];
            ImGui.PushID(i);
            if (!archived)
            {
                ImGui.SmallButton("::");
                if (ImGui.IsItemHovered())
                    ImGui.SetTooltip("Drag to reorder");
                if (ImGui.BeginDragDropSource())
                {
                    dragging = item;
                    ImGui.SetDragDropPayload(ReorderPayload, [1], ImGuiCond.Always);
                    ImGui.TextUnformatted(item.DisplayName);
                    ImGui.EndDragDropSource();
                }
                ImGui.SameLine();
            }

            var playing = item == plugin.CarouselRunner.CurrentItem;
            ImGui.BeginGroup();
            ImGui.TextColored(playing ? Mint : Lavender, playing ? "Playing" : $"{item.DurationSeconds}s");
            if (ImGui.Selectable("##title", selected == item, ImGuiSelectableFlags.None, new Vector2(0, S(25))))
                OpenEditor(item);
            var min = ImGui.GetItemRectMin();
            var max = ImGui.GetItemRectMax();
            var hovered = ImGui.IsItemHovered();
            if (!archived && dragging != null && dragging != item && ImGui.BeginDragDropTarget())
            {
                var payload = ImGui.AcceptDragDropPayload(ReorderPayload, ImGuiDragDropFlags.AcceptBeforeDelivery);
                if (!payload.IsNull && payload.IsDelivery())
                {
                    moveFrom = titles.IndexOf(dragging);
                    moveTo = i;
                }

                ImGui.EndDragDropTarget();
            }

            var list = ImGui.GetWindowDrawList();
            list.PushClipRect(min, max, true);
            list.AddText(min + S(4, 4), U32(new Vector4(.93f, .92f, .98f, 1)), item.DisplayName);
            list.PopClipRect();
            if (hovered)
            {
                ImGui.BeginTooltip();
                ImGui.TextUnformatted(item.DisplayName);
                ImGui.EndTooltip();
            }
            ImGui.EndGroup();

            ImGui.Separator();
            ImGui.PopID();
        }

        if (moveFrom >= 0)
            plugin.MoveTitle(source, moveFrom, moveTo);
        if (!ImGui.IsMouseDown(ImGuiMouseButton.Left))
            dragging = null;
    }

    private void OpenEditor(CarouselSequenceItem? item)
    {
        selected = item;
        draft = item == null ? new TitleDesign { IsPrefix = true } : TitleDesign.Read(item.TitleDataJson);
        duration = item?.DurationSeconds ?? 10;
    }

    private void DrawEditor(HonorificSourceCharacter source, bool archived, TitleDesign design)
    {
        ImGui.TextColored(Lavender, selected == null ? "New title" : "Title editor");
        ImGui.TextDisabled("Preview");
        var characterName = source.Name;
        if (!design.IsPrefix)
            ImGui.TextUnformatted(characterName);
        TitlePreview.Draw(design, ImGui.GetContentRegionAvail().X);
        if (design.IsPrefix)
            ImGui.TextUnformatted(characterName);
        ImGui.Separator();

        ImGui.TextUnformatted("Title text");
        ImGui.SetNextItemWidth(-1);
        // Honorific validates UTF-16 length. Give ImGui space for multibyte input.
        ImGui.InputText("##titleText", ref design.Title, 129);
        var valid = TitleDesign.IsValidText(design.Title);
        ImGui.TextDisabled($"{design.Title.Length} / {TitleDesign.MaxLength} characters");
        ImGui.Checkbox("Above character name", ref design.IsPrefix);

        ImGui.TextUnformatted("Duration (seconds)");
        ImGui.SetNextItemWidth(-1);
        ImGui.InputInt("##duration", ref duration);

        DrawColor("Text color", ref design.Color, new Vector3(.9f, .85f, 1));
        DrawEffects(design);

        ImGui.Separator();
        ImGui.BeginDisabled(!valid || duration < 1);
        if (ImGui.Button("Save"))
            OpenEditor(plugin.SaveTitle(source, selected, design, duration));
        ImGui.EndDisabled();
        ImGui.SameLine();
        if (ImGui.Button("Discard edits"))
        {
            plugin.CarouselRunner.EndPreview();
            if (selected == null)
                draft = null;
            else
                OpenEditor(selected);
        }

        var runner = plugin.CarouselRunner;
        if (runner.IsPreviewing)
        {
            if (ImGui.Button("End nameplate preview"))
                runner.EndPreview();
        }
        else
        {
            ImGui.BeginDisabled(!valid || !runner.CanPreview);
            if (ImGui.Button("Try on character"))
                runner.Preview(design.ToJson(selected?.TitleDataJson));
            ImGui.EndDisabled();
        }

        if (selected == null)
            return;

        ImGui.Separator();
        if (ImGui.Button(archived ? "Restore to rotation" : "Archive title"))
        {
            if (archived)
            {
                plugin.RestoreTitle(source, selected);
                page = Page.Rotation;
            }
            else
            {
                plugin.ArchiveTitle(source, selected);
                page = Page.Archive;
            }

            OpenEditor(selected);
        }
        ImGui.SameLine();
        if (ImGui.Button("Duplicate"))
            selected = plugin.DuplicateTitle(source, selected, archived);
        if (ImGui.IsItemHovered())
            ImGui.SetTooltip("Duplicate the saved title. Any unsaved edits carry over to the copy's editor.");
        ImGui.SameLine();
        if (ImGui.Button("Delete"))
        {
            deleteTarget = selected;
            ImGui.OpenPopup("Delete title?");
        }
    }

    private void DrawDeleteConfirmation(HonorificSourceCharacter source)
    {
        if (deleteTarget == null || !ImGui.BeginPopupModal("Delete title?", ImGuiWindowFlags.AlwaysAutoResize))
            return;

        ImGui.TextUnformatted($"Permanently delete {deleteTarget.DisplayName}?");
        if (ImGui.Button("Delete title"))
        {
            plugin.DeleteTitle(source, deleteTarget);
            if (selected == deleteTarget)
            {
                plugin.CarouselRunner.EndPreview();
                selected = null;
                draft = null;
            }
            deleteTarget = null;
            ImGui.CloseCurrentPopup();
        }
        ImGui.SameLine();
        if (ImGui.Button("Cancel"))
        {
            deleteTarget = null;
            ImGui.CloseCurrentPopup();
        }
        ImGui.EndPopup();
    }

    private static void DrawEffects(TitleDesign design)
    {
        ImGui.TextUnformatted("Glow effect");
        ImGui.SetNextItemWidth(-1);
        if (ImGui.BeginCombo("##palette", TitlePreview.PaletteName(design.GradientColourSet)))
        {
            SelectPalette(design, null);
            SelectPalette(design, TitleDesign.TwoColorGradient);
            for (var i = 0; i < TitlePreview.Palettes.Length; i++)
                SelectPalette(design, i);
            ImGui.EndCombo();
        }

        if (design.GradientColourSet == null)
        {
            DrawColor("Glow color", ref design.Glow, new Vector3(.65f, .45f, 1));
            return;
        }

        if (design.GradientColourSet == TitleDesign.TwoColorGradient)
        {
            DrawColor("First glow color", ref design.Glow, new Vector3(.55f, .67f, 1), true);
            DrawColor("Second glow color", ref design.Color3, new Vector3(1, .47f, .76f), true);
        }

        ImGui.TextUnformatted("Animation");
        ImGui.SetNextItemWidth(-1);
        var mode = design.GradientAnimationStyle ?? TitleAnimation.Static;
        if (ImGui.BeginCombo("##animation", mode.ToString()))
        {
            foreach (var option in Enum.GetValues<TitleAnimation>())
            {
                if (ImGui.Selectable(option.ToString(), mode == option))
                    design.GradientAnimationStyle = option;
            }

            ImGui.EndCombo();
        }
    }

    private static void SelectPalette(TitleDesign design, int? palette)
    {
        if (!ImGui.Selectable(TitlePreview.PaletteName(palette), design.GradientColourSet == palette))
            return;

        design.GradientColourSet = palette;
        if (palette == null)
            design.GradientAnimationStyle = null;
        else if (palette == TitleDesign.TwoColorGradient)
        {
            design.Glow ??= new Vector3(.55f, .67f, 1);
            design.Color3 ??= new Vector3(1, .47f, .76f);
        }
    }

    private static void DrawColor(string label, ref Vector3? color, Vector3 fallback, bool required = false)
    {
        ImGui.PushID(label);
        var enabled = color.HasValue || required;
        if (required)
            ImGui.TextUnformatted(label);
        else if (ImGui.Checkbox(label, ref enabled))
            color = enabled ? fallback : null;

        if (enabled)
        {
            var value = color ?? fallback;
            ImGui.SameLine();
            ImGui.SetNextItemWidth(MathF.Max(S(25), ImGui.GetContentRegionAvail().X));
            if (ImGui.ColorEdit3("##color", ref value, ImGuiColorEditFlags.NoInputs))
                color = value;
        }
        ImGui.PopID();
    }

    private void DrawImport()
    {
        ImGui.TextColored(Lavender, "Import from Honorific");
        if (ImGui.Button("Load / refresh saved titles"))
            plugin.RefreshHonorificTitles();
        ImGui.TextWrapped(plugin.RefreshStatus);
        var available = plugin.AvailableTitles;
        if (available.Count == 0)
            return;

        var selectedIndex = plugin.SelectedAvailableTitleIndex;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.BeginCombo("##savedTitles", available[selectedIndex].DisplayName))
        {
            for (var i = 0; i < available.Count; i++)
            {
                var design = TitleDesign.Read(available[i].TitleDataJson);
                var placement = design.IsPrefix ? "Above name" : "Below name";
                ImGui.PushID(i);
                if (ImGui.Selectable("##importOption", i == selectedIndex, ImGuiSelectableFlags.None,
                    new Vector2(0, ImGui.GetTextLineHeightWithSpacing())))
                    plugin.SelectedAvailableTitleIndex = i;
                ImGui.GetWindowDrawList().AddText(ImGui.GetItemRectMin() + S(4, 0),
                    ImGui.GetColorU32(ImGuiCol.Text),
                    $"{available[i].DisplayName}  /  {placement}  /  {TitlePreview.PaletteName(design.GradientColourSet)}");
                ImGui.PopID();
            }
            ImGui.EndCombo();
        }

        var preview = TitleDesign.Read(available[plugin.SelectedAvailableTitleIndex].TitleDataJson);
        if (preview.Title.Length == 0)
            ImGui.TextDisabled("This slot hides the title.");
        else
            TitlePreview.Draw(preview, ImGui.GetContentRegionAvail().X);
        if (ImGui.Button("Add to rotation") && plugin.ImportSelectedTitle() is { } imported)
        {
            page = Page.Rotation;
            OpenEditor(imported);
        }
    }

    private void DrawCharacters()
    {
        ImGui.TextColored(Lavender, "Characters");
        var sources = plugin.Configuration.SourceCharacters;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.BeginCombo("##characters", plugin.SelectedSource?.Name ?? "Select a saved character"))
        {
            for (var i = 0; i < sources.Count; i++)
            {
                var source = sources[i];
                if (ImGui.Selectable($"{source.Name} ({source.HomeWorldId})###source{i}", source == plugin.SelectedSource))
                    plugin.SelectSourceCharacter(i);
            }
            ImGui.EndCombo();
        }

        if (ImGui.Button("Add current character"))
        {
            plugin.AddCurrentCharacterSource();
            if (plugin.SelectedSource != null && plugin.IsSelectedSourceLocal)
                page = Page.Rotation;
        }
        ImGui.TextWrapped(plugin.RefreshStatus);
        ImGui.Separator();

        ImGui.TextUnformatted("Add another character");
        var name = plugin.PendingSourceCharacterName;
        var world = plugin.PendingSourceHomeWorld;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.InputTextWithHint("##characterName", "Character name", ref name, 96))
            plugin.PendingSourceCharacterName = name;
        ImGui.SetNextItemWidth(-1);
        if (ImGui.InputTextWithHint("##homeWorld", "Home world name or ID", ref world, 64))
            plugin.PendingSourceHomeWorld = world;
        if (ImGui.Button("Add character"))
            plugin.AddPendingSourceCharacter();

        if (plugin.SelectedSource is not { } selectedSource)
            return;

        ImGui.Separator();
        if (ImGui.Button("Remove selected character"))
            ImGui.OpenPopup("Remove character?");
        if (ImGui.BeginPopupModal("Remove character?", ImGuiWindowFlags.AlwaysAutoResize))
        {
            ImGui.TextUnformatted($"Remove {selectedSource.Name} and their rotation and archive?");
            if (ImGui.Button("Remove character"))
            {
                plugin.RemoveSelectedSourceCharacter();
                ImGui.CloseCurrentPopup();
            }
            ImGui.SameLine();
            if (ImGui.Button("Cancel"))
                ImGui.CloseCurrentPopup();
            ImGui.EndPopup();
        }
    }
}
