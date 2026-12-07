using System;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HonorificCarousel;

internal enum TitleAnimation
{
    Pulse = 0,
    Wave = 1,
    Static = 2,
}

internal sealed class TitleDesign
{
    // Public Honorific IPC 3.x title data. Keep IDs and null defaults compatible.
    public const int MaxLength = 32;
    public const int TwoColorGradient = -1;

    public string Title = string.Empty;
    public bool IsPrefix;
    public Vector3? Color;
    public Vector3? Glow;
    public Vector3? Color3;
    public int? GradientColourSet;
    public TitleAnimation? GradientAnimationStyle;

    public static bool IsValidText(string? text) =>
        !string.IsNullOrWhiteSpace(text) && text.Length <= MaxLength && !text.Any(char.IsControl);

    public static TitleDesign Read(string? json) => TryRead(json) ?? new TitleDesign();

    public static bool IsPlayable(string? json) =>
        TryRead(json) is { Title: { } title } &&
        (title.Length == 0 || IsValidText(title));

    private static TitleDesign? TryRead(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try
        {
            var data = JObject.Parse(json);
            return data.GetValue(nameof(Title), StringComparison.OrdinalIgnoreCase)?.Type == JTokenType.String
                ? data.ToObject<TitleDesign>()
                : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public string ToJson(string? originalJson)
    {
        // Carry through fields from a newer Honorific version on an edited import.
        JObject payload;
        try
        {
            payload = originalJson == null ? new JObject() : JObject.Parse(originalJson);
        }
        catch (JsonException)
        {
            payload = new JObject();
        }

        payload.Merge(JObject.FromObject(this), new JsonMergeSettings
        {
            MergeNullValueHandling = MergeNullValueHandling.Merge,
            PropertyNameComparison = StringComparison.OrdinalIgnoreCase,
        });
        payload["IsOriginal"] = false;
        return payload.ToString(Formatting.None);
    }
}
