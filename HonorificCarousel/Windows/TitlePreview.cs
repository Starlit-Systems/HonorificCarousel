using System;
using System.Diagnostics;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.ImGuiSeStringRenderer;
using Dalamud.Interface.Utility;
using Lumina.Text;

namespace HonorificCarousel.Windows;

internal static class TitlePreview
{
    // IPC palette IDs follow Caraxi/Honorific. These color stops approximate the
    // in-window presets. Honorific renders the actual title from the selected ID.
    internal static readonly (string Name, uint[] Stops)[] Palettes =
    [
        ("Pride Rainbow", [0xe40303, 0xff8d00, 0xffed00, 0x008026, 0x004dff, 0x750787,
            0x004dff, 0x008026, 0xffed00, 0xff8d00, 0xe40303]),
        ("Transgender", [0x5bcefa, 0xf5a9b8, 0xffffff, 0xf5a9b8, 0x5bcefa]),
        ("Lesbian", [0xd52d00, 0xff9a56, 0xffffff, 0xd362a4, 0xa30262, 0xd362a4, 0xffffff, 0xff9a56, 0xd52d00]),
        ("Bisexual", [0xd60270, 0x9b4f96, 0x0038a8, 0x9b4f96, 0xd60270]),
        ("Black & White", [0xffffff, 0x000000, 0xffffff]),
        ("Black & Red", [0xff0000, 0, 0, 0xff0000]),
        ("Black & Blue", [0x0000ff, 0, 0, 0x0000ff]),
        ("Black & Yellow", [0xffff00, 0, 0, 0xffff00]),
        ("Black & Green", [0x00ff00, 0, 0, 0x00ff00]),
        ("Black & Pink", [0xff00ff, 0, 0, 0xff00ff]),
        ("Black & Cyan", [0x00ffff, 0, 0, 0x00ffff]),
        ("Cherry Blossom", [0xeeceff, 0xda91bc, 0xf5a7e5, 0xc890bc, 0xeeceff]),
        ("Golden", [0xff9200, 0xffedc1, 0xff9200]),
        ("Pastel Rainbow", [0xffbcbc, 0xfff3bc, 0xc7ffbc, 0xbcfff3, 0xbcc5ff, 0xe4bcff, 0xffbcbc]),
        ("Dark Rainbow", [0x320000, 0x323200, 0x003200, 0x003232, 0x000032, 0x320032, 0x320000]),
        ("Non-binary", [0xfff433, 0xffffff, 0x9b59d0, 0, 0x9b59d0, 0xffffff, 0xfff433]),
    ];

    private static readonly Stopwatch Clock = Stopwatch.StartNew();

    public static void Draw(TitleDesign design, float width)
    {
        var title = TitleDesign.IsValidText(design.Title) ? design.Title : "Your title";
        var builder = new SeStringBuilder();
        builder.Append("《");
        if (design.Color is { } color)
            builder.PushColorRgba(new Vector4(color, 1));

        var hasGradient = design.GradientColourSet is int palette &&
            (palette >= 0 && palette < Palettes.Length ||
             palette == TitleDesign.TwoColorGradient && design.Glow.HasValue && design.Color3.HasValue);

        if (hasGradient)
        {
            var mode = design.GradientAnimationStyle ?? TitleAnimation.Static;
            var frame = (int)(Clock.ElapsedMilliseconds / 75 % 64);
            if (mode == TitleAnimation.Pulse)
                AppendWithGlow(builder, title, Sample(design, frame));
            else
            {
                var offset = 0;
                var chunkSize = title.Length > 25 ? 2 : 1;
                while (offset < title.Length)
                {
                    var length = Math.Min(chunkSize, title.Length - offset);
                    // Keep supplementary Unicode characters together when applying edge colors.
                    if (offset + length < title.Length && char.IsSurrogatePair(title, offset + length - 1))
                        length++;

                    var sample = mode == TitleAnimation.Wave
                        ? (frame + offset) % 64
                        : (int)MathF.Round(offset / (float)title.Length * 64) % 64;
                    AppendWithGlow(builder, title.Substring(offset, length), Sample(design, sample));
                    offset += length;
                }
            }
        }
        else if (design.Glow is { } glow)
            AppendWithGlow(builder, title, glow);
        else
            builder.Append(title);

        if (design.Color.HasValue)
            builder.PopColor();
        builder.Append("》");
        ImGuiHelpers.SeStringWrapped(builder.GetViewAsSpan(), new SeStringDrawParams
        {
            Color = 0xffffffff,
            WrapWidth = width,
            Font = UiBuilder.DefaultFont,
            FontSize = UiBuilder.DefaultFontSizePx,
        });
    }

    internal static string PaletteName(int? id) => id switch
    {
        null => "Default glow",
        TitleDesign.TwoColorGradient => "Two-color gradient",
        >= 0 when id.Value < Palettes.Length => Palettes[id.Value].Name,
        _ => $"Honorific palette {id}",
    };

    private static void AppendWithGlow(SeStringBuilder builder, string value, Vector3 glow)
    {
        builder.PushEdgeColorRgba(new Vector4(glow, 1));
        builder.Append(value);
        builder.PopEdgeColor();
    }

    private static Vector3 Sample(TitleDesign design, int index)
    {
        var position = index / 63f;
        if (design.GradientColourSet == TitleDesign.TwoColorGradient)
        {
            var step = MathF.Min(position, 1 - position) * ushort.MaxValue;
            return Vector3.Lerp(design.Glow!.Value, design.Color3!.Value, Math.Clamp((step - 10000) / 13000, 0, 1));
        }

        var stops = Palettes[design.GradientColourSet!.Value].Stops;
        var scaled = position * (stops.Length - 1);
        var lower = Math.Min((int)scaled, stops.Length - 2);
        return Vector3.Lerp(Rgb(stops[lower]), Rgb(stops[lower + 1]), scaled - lower);
    }

    private static Vector3 Rgb(uint color) => new Vector3((color >> 16) & 255, (color >> 8) & 255, color & 255) / 255;
}
