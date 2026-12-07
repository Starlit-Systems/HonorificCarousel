using System;
using Dalamud.Plugin.Services;

namespace HonorificCarousel;

public sealed class CarouselRunner(
    Configuration configuration,
    HonorificIpc honorificIpc,
    IClientState clientState,
    IObjectTable objectTable,
    Func<HonorificSourceCharacter?> getPlaybackSource)
{
    private long advanceAt;
    private long retryAt;
    private long previewUntil;
    private long pauseStarted;
    private uint? assignedEntity;
    private bool needsReapply;

    public string StatusText { get; private set; } = "Carousel is idle.";
    public CarouselSequenceItem? CurrentItem { get; private set; }
    public bool IsPreviewing => previewUntil != 0;
    public bool CanPreview => getPlaybackSource() != null && CanApply;

    private bool CanApply => honorificIpc.IsAvailable && clientState.IsLoggedIn && objectTable.LocalPlayer != null;

    public void Update()
    {
        var now = Environment.TickCount64;
        var source = getPlaybackSource();
        if (IsPreviewing)
        {
            if (source != null && CanApply && assignedEntity == objectTable.LocalPlayer?.EntityId && now < previewUntil)
                return;

            EndPreview();
        }

        if (source is not { Enabled: true })
        {
            if (assignedEntity.HasValue && now >= retryAt)
                ClearTitle();
            return;
        }

        if (!CanApply)
        {
            needsReapply = CurrentItem != null;
            StatusText = honorificIpc.IsAvailable ? "Waiting for your character." : "Waiting for Honorific.";
            return;
        }

        if (now < retryAt)
            return;

        var sequence = source.Sequence;
        if (sequence.Count == 0)
        {
            StopAndClear("Add or restore a title to start playback.");
            return;
        }

        var index = CurrentItem == null ? -1 : sequence.IndexOf(CurrentItem);
        if (index >= 0)
        {
            if (needsReapply || (assignedEntity.HasValue && assignedEntity != objectTable.LocalPlayer?.EntityId))
            {
                Apply(sequence[index]);
                return;
            }

            if (now < advanceAt)
                return;
        }

        if (index + 1 < sequence.Count || source.Loop)
        {
            Apply(sequence[(index + 1) % sequence.Count]);
            return;
        }

        source.Enabled = false;
        configuration.Save();
        StopAndClear("Carousel finished.");
    }

    public bool CanStep(int direction) => GetStep(direction) != null;

    public void Step(int direction)
    {
        var item = GetStep(direction);
        if (item != null)
            Apply(item);
    }

    public void Preview(string titleDataJson)
    {
        if (!CanPreview || !SetTitle(titleDataJson))
            return;

        var now = Environment.TickCount64;
        if (!IsPreviewing)
            pauseStarted = now;

        previewUntil = now + 10_000;
        StatusText = "Previewing on your character for 10 seconds.";
    }

    public void EndPreview()
    {
        if (!IsPreviewing)
            return;

        previewUntil = 0;
        if (getPlaybackSource() is { Enabled: true } && CurrentItem != null &&
            TitleDesign.IsPlayable(CurrentItem.TitleDataJson) && CanApply &&
            assignedEntity == objectTable.LocalPlayer?.EntityId)
        {
            advanceAt += Environment.TickCount64 - pauseStarted;
            needsReapply = !SetTitle(CurrentItem.TitleDataJson);
            if (!needsReapply)
                StatusText = $"Showing {CurrentItem.DisplayName}.";
            return;
        }

        needsReapply = CurrentItem != null;
        if (ClearTitle())
            StatusText = "Preview ended.";
    }

    public void ItemRemoved(CarouselSequenceItem item, int index, HonorificSourceCharacter source)
    {
        if (item != CurrentItem)
            return;

        CurrentItem = null;
        needsReapply = false;
        if (IsPreviewing)
            EndPreview();

        // Continue at the removed item's position in the reordered sequence.
        if (source == getPlaybackSource() && source.Enabled && source.Sequence.Count > 0 && CanApply &&
            Apply(source.Sequence[index % source.Sequence.Count]))
            return;

        if (ClearTitle())
            StatusText = "Carousel is idle.";
    }

    public void ItemEdited(CarouselSequenceItem item)
    {
        if (item == CurrentItem && !IsPreviewing)
            needsReapply = true;
    }

    public void StopAndClear(string status)
    {
        CurrentItem = null;
        advanceAt = 0;
        retryAt = 0;
        previewUntil = 0;
        needsReapply = false;
        if (ClearTitle())
            StatusText = status;
    }

    private CarouselSequenceItem? GetStep(int direction)
    {
        if (IsPreviewing || !CanApply || getPlaybackSource() is not { Enabled: true } source ||
            source.Sequence.Count == 0)
            return null;

        var sequence = source.Sequence;
        var index = CurrentItem == null ? -1 : sequence.IndexOf(CurrentItem);
        var target = index < 0 && direction > 0 ? 0 : index + direction;
        if (source.Loop)
            target = index < 0 && direction < 0 ? sequence.Count - 1 : (target + sequence.Count) % sequence.Count;

        return target >= 0 && target < sequence.Count && target != index ? sequence[target] : null;
    }

    private bool Apply(CarouselSequenceItem item)
    {
        if (!TitleDesign.IsPlayable(item.TitleDataJson))
        {
            // A legacy entry can be incomplete. Give it a short slot so playback can continue.
            if (!ClearTitle())
                return false;

            CurrentItem = item;
            needsReapply = false;
            advanceAt = Environment.TickCount64 + 1000;
            StatusText = $"Skipping {item.DisplayName}. Open it in the editor to repair its title data.";
            return true;
        }

        if (!SetTitle(item.TitleDataJson))
            return false;

        CurrentItem = item;
        needsReapply = false;
        advanceAt = Environment.TickCount64 + Math.Max(1, item.DurationSeconds) * 1000L;
        StatusText = $"Showing {item.DisplayName}.";
        return true;
    }

    private bool SetTitle(string data)
    {
        var player = objectTable.LocalPlayer;
        if (player == null)
            return false;

        if (!honorificIpc.TrySetCharacterTitle(player.ObjectIndex, data, out var error))
        {
            StatusText = error;
            retryAt = Environment.TickCount64 + 2000;
            return false;
        }

        assignedEntity = player.EntityId;
        retryAt = 0;
        return true;
    }

    private bool ClearTitle()
    {
        if (!assignedEntity.HasValue)
            return true;

        var player = objectTable.LocalPlayer;
        if (player == null || player.EntityId != assignedEntity)
        {
            assignedEntity = null;
            return true;
        }

        if (!honorificIpc.TryClearCharacterTitle(player.ObjectIndex, out var error))
        {
            StatusText = error;
            retryAt = Environment.TickCount64 + 2000;
            return false;
        }

        assignedEntity = null;
        retryAt = 0;
        return true;
    }
}
