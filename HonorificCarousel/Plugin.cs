using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using HonorificCarousel.Windows;
using Lumina.Excel.Sheets;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;

namespace HonorificCarousel;

public sealed class Plugin : IDalamudPlugin
{
    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IPlayerState PlayerState { get; private set; } = null!;
    [PluginService] internal static IObjectTable ObjectTable { get; private set; } = null!;
    [PluginService] internal static IDataManager DataManager { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    private const string CommandName = "/honocar";
    private const string CommandAlias = "/honorcar";

    private List<HonorificTitleOption> availableTitles = [];
    private string lastObservedCharacterKey = string.Empty;
    private readonly bool commandAliasRegistered;

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        if (NormalizeConfiguration())
        {
            Configuration.Save();
        }

        HonorificIpc = new HonorificIpc(PluginInterface, Log);
        CarouselRunner = new CarouselRunner(Configuration, HonorificIpc, ClientState, ObjectTable, GetActiveSourceCharacterForLocalPlayer);

        ConfigWindow = new ConfigWindow(this);
        HelpWindow = new HelpWindow();
        WindowSystem.AddWindow(ConfigWindow);
        WindowSystem.AddWindow(HelpWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open the Honorific Carousel configuration window.",
        });
        commandAliasRegistered = CommandManager.AddHandler(CommandAlias, new CommandInfo(OnCommand)
        {
            HelpMessage = $"Alias for {CommandName}.",
        });

        PluginInterface.UiBuilder.Draw += WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleConfigUi;
        PluginInterface.UiBuilder.OpenMainUi += ToggleConfigUi;
        Framework.Update += OnFrameworkUpdate;

        Log.Information($"{PluginInterface.Manifest.Name} loaded.");
    }

    public Configuration Configuration { get; init; }
    public HonorificIpc HonorificIpc { get; init; }
    public CarouselRunner CarouselRunner { get; init; }
    public IReadOnlyList<HonorificTitleOption> AvailableTitles => availableTitles;
    public HonorificSourceCharacter? SelectedSource => GetActiveSourceCharacter();
    public bool IsSelectedSourceLocal => GetActiveSourceCharacterForLocalPlayer() != null;
    public int SelectedAvailableTitleIndex { get; set; }
    public string PendingSourceCharacterName { get; set; } = string.Empty;
    public string PendingSourceHomeWorld { get; set; } = string.Empty;
    public string RefreshStatus { get; private set; } = "Load saved titles from Honorific to import them.";

    public readonly WindowSystem WindowSystem = new("HonorificCarousel");
    private ConfigWindow ConfigWindow { get; init; }
    private HelpWindow HelpWindow { get; init; }

    public void Dispose()
    {
        Framework.Update -= OnFrameworkUpdate;
        CarouselRunner.StopAndClear("Carousel unloaded.");

        PluginInterface.UiBuilder.Draw -= WindowSystem.Draw;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleConfigUi;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleConfigUi;

        WindowSystem.RemoveAllWindows();
        ConfigWindow.Dispose();
        HelpWindow.Dispose();
        CommandManager.RemoveHandler(CommandName);
        if (commandAliasRegistered)
            CommandManager.RemoveHandler(CommandAlias);
    }

    public void RefreshHonorificTitles()
    {
        if (!TryGetSelectedSourceCharacter(out var characterName, out var homeWorldId, out var sourceError))
        {
            RefreshStatus = sourceError;
            return;
        }

        if (!HonorificIpc.TryGetTitles(characterName, homeWorldId, out var titles, out var error))
        {
            RefreshStatus = error;
            return;
        }

        availableTitles = titles.Where(title => TitleDesign.IsPlayable(title.TitleDataJson)).ToList();
        if (SelectedAvailableTitleIndex >= availableTitles.Count)
        {
            SelectedAvailableTitleIndex = availableTitles.Count == 0 ? 0 : availableTitles.Count - 1;
        }

        var updatedCount = RefreshSequenceItemsFromAvailableTitles();

        RefreshStatus = availableTitles.Count == 0
            ? $"Honorific returned no saved titles for {characterName} ({homeWorldId})."
            : $"Loaded {availableTitles.Count} Honorific title(s) for {characterName} ({homeWorldId}). Updated {updatedCount} sequence item(s).";
    }

    public void AddCurrentCharacterSource()
    {
        if (!PlayerState.IsLoaded)
        {
            RefreshStatus = "Local player data is not available yet.";
            return;
        }

        AddOrSelectSourceCharacter(PlayerState.CharacterName, PlayerState.HomeWorld.RowId);
    }

    public void AddPendingSourceCharacter()
    {
        if (!TryResolveWorldId(PendingSourceHomeWorld, out var homeWorldId))
        {
            RefreshStatus = "Enter a valid home world name or id before adding a source character.";
            return;
        }

        AddOrSelectSourceCharacter(PendingSourceCharacterName, homeWorldId);
    }

    public void RemoveSelectedSourceCharacter()
    {
        var index = Configuration.SelectedSourceCharacterIndex;
        if (index < 0 || index >= Configuration.SourceCharacters.Count)
        {
            return;
        }

        var removed = Configuration.SourceCharacters[index];
        Configuration.SourceCharacters.RemoveAt(index);
        Configuration.SelectedSourceCharacterIndex = Math.Clamp(index, 0, Math.Max(0, Configuration.SourceCharacters.Count - 1));
        Configuration.Save();
        availableTitles = [];
        SelectedAvailableTitleIndex = 0;
        CarouselRunner.StopAndClear("Carousel is idle.");
        RefreshStatus = $"Removed source character {removed.Name} ({removed.HomeWorldId}).";
    }

    public void SelectSourceCharacter(int index)
    {
        if (index < 0 || index >= Configuration.SourceCharacters.Count)
        {
            return;
        }

        var previousSource = GetActiveSourceCharacter();
        Configuration.SelectedSourceCharacterIndex = index;
        Configuration.Save();
        availableTitles = [];
        SelectedAvailableTitleIndex = 0;
        if (previousSource != Configuration.SourceCharacters[index])
            CarouselRunner.StopAndClear("Carousel is idle.");
        var source = Configuration.SourceCharacters[index];
        RefreshStatus = $"Selected source character {source.Name} ({source.HomeWorldId}).";
    }

    public void SetEnabled(bool enabled)
    {
        var source = GetActiveSourceCharacter();
        if (source == null)
        {
            RefreshStatus = "Add or select a source character before enabling the carousel.";
            return;
        }

        if (source.Enabled == enabled)
        {
            return;
        }

        source.Enabled = enabled;
        Configuration.Save();

        if (enabled)
        {
            RefreshStatus = $"Carousel enabled for {source.Name} ({source.HomeWorldId}).";
            return;
        }

        CarouselRunner.StopAndClear("Carousel stopped.");
    }

    public void SetLoop(bool loop)
    {
        var source = GetActiveSourceCharacter();
        if (source == null)
        {
            RefreshStatus = "Add or select a source character before changing loop.";
            return;
        }

        source.Loop = loop;
        Configuration.Save();
    }

    public CarouselSequenceItem? ImportSelectedTitle()
    {
        var source = SelectedSource;
        if (source == null || SelectedAvailableTitleIndex < 0 || SelectedAvailableTitleIndex >= availableTitles.Count)
            return null;

        var title = availableTitles[SelectedAvailableTitleIndex];
        var item = new CarouselSequenceItem
        {
            DisplayName = title.DisplayName,
            TitleDataJson = title.TitleDataJson,
        };
        source.Sequence.Add(item);
        Configuration.Save();
        return item;
    }

    internal CarouselSequenceItem SaveTitle(HonorificSourceCharacter source, CarouselSequenceItem? item,
        TitleDesign design, int duration)
    {
        var titleData = design.ToJson(item?.TitleDataJson);
        if (item == null)
        {
            item = new CarouselSequenceItem();
            source.Sequence.Add(item);
        }

        var changed = !JToken.DeepEquals(JObject.FromObject(design),
            JObject.FromObject(TitleDesign.Read(item.TitleDataJson)));
        item.DurationSeconds = Math.Max(1, duration);
        if (changed)
        {
            item.DisplayName = design.Title;
            item.TitleDataJson = titleData;
            item.FollowHonorific = false;
            CarouselRunner.ItemEdited(item);
        }

        Configuration.Save();
        return item;
    }

    internal CarouselSequenceItem DuplicateTitle(HonorificSourceCharacter source, CarouselSequenceItem item, bool archived)
    {
        var copy = new CarouselSequenceItem
        {
            DisplayName = item.DisplayName,
            TitleDataJson = item.TitleDataJson,
            DurationSeconds = item.DurationSeconds,
            FollowHonorific = false,
        };
        var titles = archived ? source.Archive : source.Sequence;
        titles.Add(copy);
        Configuration.Save();
        return copy;
    }

    internal void MoveTitle(HonorificSourceCharacter source, int from, int to)
    {
        var sequence = source.Sequence;
        if (from == to || (uint)from >= sequence.Count || (uint)to >= sequence.Count)
            return;

        var item = sequence[from];
        sequence.RemoveAt(from);
        sequence.Insert(to, item);
        Configuration.Save();
    }

    internal void ArchiveTitle(HonorificSourceCharacter source, CarouselSequenceItem item)
    {
        if (RemoveRotationItem(source, item))
        {
            source.Archive.Add(item);
            Configuration.Save();
        }
    }

    internal void RestoreTitle(HonorificSourceCharacter source, CarouselSequenceItem item)
    {
        if (source.Archive.Remove(item))
        {
            source.Sequence.Add(item);
            Configuration.Save();
        }
    }

    internal void DeleteTitle(HonorificSourceCharacter source, CarouselSequenceItem item)
    {
        if (source.Archive.Remove(item) || RemoveRotationItem(source, item))
            Configuration.Save();
    }

    private bool RemoveRotationItem(HonorificSourceCharacter source, CarouselSequenceItem item)
    {
        var index = source.Sequence.IndexOf(item);
        if (index < 0)
            return false;

        source.Sequence.RemoveAt(index);
        CarouselRunner.ItemRemoved(item, index, source);
        return true;
    }

    public void ToggleConfigUi() => ConfigWindow.Toggle();
    public void ToggleHelpUi() => HelpWindow.Toggle();

    private void OnCommand(string command, string args)
    {
        ConfigWindow.Toggle();
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        SyncSourceCharacterToLocalPlayer();
        CarouselRunner.Update();
    }

    private bool NormalizeConfiguration()
    {
        var changed = false;
        Configuration.SourceCharacters ??= [];
        changed |= Configuration.SourceCharacters.RemoveAll(character =>
            string.IsNullOrWhiteSpace(character.Name) || character.HomeWorldId == 0) > 0;
        foreach (var sourceCharacter in Configuration.SourceCharacters)
        {
            sourceCharacter.Sequence ??= [];
            sourceCharacter.Archive ??= [];
            NormalizeSequence(sourceCharacter.Sequence);
            NormalizeSequence(sourceCharacter.Archive);
        }

        Configuration.SelectedSourceCharacterIndex = Math.Clamp(
            Configuration.SelectedSourceCharacterIndex,
            0,
            Math.Max(0, Configuration.SourceCharacters.Count - 1));

        Configuration.Sequence ??= [];
        NormalizeSequence(Configuration.Sequence);
        return MoveLegacySequence() || changed;
    }

    private bool MoveLegacySequence()
    {
        if (Configuration.Sequence.Count == 0 || Configuration.SourceCharacters.Count == 0)
            return false;

        var first = Configuration.SourceCharacters[0];
        if (first.Sequence.Count == 0)
        {
            first.Enabled = Configuration.Enabled;
            first.Loop = Configuration.Loop;
        }
        first.Sequence.AddRange(Configuration.Sequence);
        Configuration.Sequence.Clear();
        Configuration.Enabled = false;
        Configuration.Loop = true;
        return true;
    }

    private bool TryGetSelectedSourceCharacter(out string characterName, out uint homeWorldId, out string error)
    {
        characterName = string.Empty;
        homeWorldId = 0;
        error = string.Empty;

        var index = Configuration.SelectedSourceCharacterIndex;
        if (index >= 0 && index < Configuration.SourceCharacters.Count)
        {
            var source = Configuration.SourceCharacters[index];
            characterName = source.Name.Trim();
            homeWorldId = source.HomeWorldId;
        }
        else if (PlayerState.IsLoaded)
        {
            characterName = PlayerState.CharacterName;
            homeWorldId = PlayerState.HomeWorld.RowId;
        }

        if (string.IsNullOrWhiteSpace(characterName) || homeWorldId == 0)
        {
            error = "Add or select a source character before refreshing Honorific titles.";
            return false;
        }

        return true;
    }

    private void AddOrSelectSourceCharacter(string characterName, uint homeWorldId)
    {
        characterName = characterName.Trim();
        if (string.IsNullOrWhiteSpace(characterName) || homeWorldId == 0)
        {
            RefreshStatus = "Enter a character name and home world id before adding a source character.";
            return;
        }

        var existingIndex = Configuration.SourceCharacters.FindIndex(character =>
            character.HomeWorldId == homeWorldId &&
            string.Equals(character.Name, characterName, StringComparison.OrdinalIgnoreCase));

        if (existingIndex >= 0)
        {
            Configuration.SelectedSourceCharacterIndex = existingIndex;
            RefreshStatus = $"Selected source character {characterName} ({homeWorldId}).";
        }
        else
        {
            Configuration.SourceCharacters.Add(new HonorificSourceCharacter
            {
                Name = characterName,
                HomeWorldId = homeWorldId,
            });
            Configuration.SelectedSourceCharacterIndex = Configuration.SourceCharacters.Count - 1;
            RefreshStatus = $"Added source character {characterName} ({homeWorldId}).";
        }

        MoveLegacySequence();
        PendingSourceCharacterName = string.Empty;
        PendingSourceHomeWorld = string.Empty;
        availableTitles = [];
        SelectedAvailableTitleIndex = 0;
        Configuration.Save();
        CarouselRunner.StopAndClear("Carousel is idle.");
    }

    private int RefreshSequenceItemsFromAvailableTitles()
    {
        if (SelectedSource is not { } source)
            return 0;

        // Honorific's list does not expose preset IDs. Skip ambiguous text/placement matches.
        var imports = availableTitles.ToLookup(title => TitleIdentity(title.TitleDataJson));
        var linkedGroups = source.Sequence.Where(item => item.FollowHonorific)
            .GroupBy(item => TitleIdentity(item.TitleDataJson));
        var updatedCount = 0;
        foreach (var group in linkedGroups)
        {
            var matches = imports[group.Key];
            if (group.Key == null || matches.Count() != 1 ||
                group.Select(item => item.TitleDataJson).Distinct().Skip(1).Any())
                continue;

            var match = matches.Single();
            foreach (var item in group)
            {
                if (match.TitleDataJson == item.TitleDataJson)
                    continue;

                item.DisplayName = match.DisplayName;
                item.TitleDataJson = match.TitleDataJson;
                CarouselRunner.ItemEdited(item);
                updatedCount++;
            }
        }

        if (updatedCount > 0)
            Configuration.Save();

        return updatedCount;
    }

    private static (string Title, bool Prefix)? TitleIdentity(string json)
    {
        var title = TitleDesign.Read(json);
        return TitleDesign.IsValidText(title.Title) ? (title.Title, title.IsPrefix) : null;
    }

    private static bool TryResolveWorldId(string homeWorld, out uint homeWorldId)
    {
        homeWorldId = 0;
        homeWorld = homeWorld.Trim();

        if (uint.TryParse(homeWorld, out homeWorldId) && homeWorldId > 0)
        {
            return true;
        }

        foreach (var world in DataManager.GetExcelSheet<World>())
        {
            if (string.Equals(world.Name.ToString(), homeWorld, StringComparison.OrdinalIgnoreCase))
            {
                homeWorldId = world.RowId;
                return true;
            }
        }

        return false;
    }

    private HonorificSourceCharacter? GetActiveSourceCharacter()
    {
        var index = Configuration.SelectedSourceCharacterIndex;
        if (index >= 0 && index < Configuration.SourceCharacters.Count)
        {
            return Configuration.SourceCharacters[index];
        }

        return null;
    }

    private HonorificSourceCharacter? GetActiveSourceCharacterForLocalPlayer()
    {
        if (!TryGetLocalCharacterIdentity(out var characterName, out var homeWorldId))
        {
            return null;
        }

        var source = GetActiveSourceCharacter();
        if (source == null ||
            source.HomeWorldId != homeWorldId ||
            !string.Equals(source.Name, characterName, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return source;
    }

    private void SyncSourceCharacterToLocalPlayer()
    {
        if (!TryGetLocalCharacterIdentity(out var characterName, out var homeWorldId))
        {
            if (!string.IsNullOrEmpty(lastObservedCharacterKey))
            {
                lastObservedCharacterKey = string.Empty;
                availableTitles = [];
                SelectedAvailableTitleIndex = 0;
                CarouselRunner.StopAndClear("Waiting for your character.");
                RefreshStatus = "Waiting for local character data.";
            }

            return;
        }

        var characterKey = $"{characterName}\u001f{homeWorldId}";
        if (characterKey == lastObservedCharacterKey)
        {
            return;
        }

        lastObservedCharacterKey = characterKey;
        var matchingIndex = Configuration.SourceCharacters.FindIndex(source =>
            source.HomeWorldId == homeWorldId &&
            string.Equals(source.Name, characterName, StringComparison.OrdinalIgnoreCase));

        availableTitles = [];
        SelectedAvailableTitleIndex = 0;
        CarouselRunner.StopAndClear("Carousel is idle.");

        if (matchingIndex < 0)
        {
            RefreshStatus = $"No Honorific Carousel source is configured for {characterName} ({homeWorldId}). Carousel is inactive.";
            return;
        }

        Configuration.SelectedSourceCharacterIndex = matchingIndex;
        Configuration.Save();
        var selected = Configuration.SourceCharacters[matchingIndex];
        RefreshStatus = $"Auto-selected {selected.Name} ({selected.HomeWorldId}).";
    }

    private static bool TryGetLocalCharacterIdentity(out string characterName, out uint homeWorldId)
    {
        characterName = string.Empty;
        homeWorldId = 0;

        if (!PlayerState.IsLoaded)
        {
            return false;
        }

        characterName = PlayerState.CharacterName.Trim();
        homeWorldId = PlayerState.HomeWorld.RowId;
        return !string.IsNullOrWhiteSpace(characterName) && homeWorldId != 0;
    }

    private static void NormalizeSequence(List<CarouselSequenceItem> sequence)
    {
        foreach (var item in sequence)
        {
            item.DurationSeconds = item.DurationSeconds < 1 ? 1 : item.DurationSeconds;
        }
    }
}
