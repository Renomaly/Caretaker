using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;

namespace CaretakerGuest;

/// <summary>A plain look for his bubble, with Dalamud's own typeface.</summary>
public sealed class GuestLook : ICaretakerLook
{
    /// <summary>Gets or sets a value indicating whether drawing him fails, to see that another plugin takes over.</summary>
    public bool Fails { get; set; }

    public bool Moving => true;

    public Vector4 Surface => Fails ? throw new InvalidOperationException("The pretend plugin was asked to break him.") : new(0.13f, 0.14f, 0.2f, 1);

    public Vector4 Surface2 => new(0.2f, 0.21f, 0.29f, 1);

    public Vector4 Surface3 => new(0.27f, 0.28f, 0.38f, 1);

    public Vector4 Border => new(0.35f, 0.37f, 0.5f, 1);

    public Vector4 Text => new(0.95f, 0.95f, 0.98f, 1);

    public Vector4 Muted => new(0.68f, 0.7f, 0.78f, 1);

    public Vector4 Faint => new(0.5f, 0.52f, 0.6f, 1);

    public Vector4 Accent => new(0.55f, 0.6f, 0.95f, 1);

    public Vector4 AccentHover => new(0.65f, 0.7f, 1, 1);

    public Vector4 OnAccent => new(0.06f, 0.07f, 0.12f, 1);

    public Vector4 Of(Tone tone) => tone switch
    {
        Tone.Good or Tone.Pick => new(0.5f, 0.9f, 0.65f, 1),
        Tone.Attention or Tone.Pending => new(1, 0.8f, 0.45f, 1),
        Tone.Lost => new(1, 0.55f, 0.5f, 1),
        _ => Text,
    };

    public IDisposable Push() => Nothing.Here;

    public IDisposable PushContent() => Nothing.Here;

    public ICaretakerPen Pen(ImDrawListPtr draw, Vector2 origin) => new PlainPen(draw, origin);

    public bool Chip(string label) => ImGui.SmallButton(label);

    public void DrawPicture(uint icon, Vector2 at, float side)
    {
    }

    private sealed class Nothing : IDisposable
    {
        public static Nothing Here { get; } = new();

        public void Dispose()
        {
        }
    }

    private sealed class PlainPen(ImDrawListPtr draw, Vector2 origin) : ICaretakerPen
    {
        private static float Scale => ImGuiHelpers.GlobalScale;

        public Vector2 At(float x, float y) => origin + (new Vector2(x, y) * Scale);

        public float Width(CaretakerFace face, string text) => ImGui.CalcTextSize(text).X * Tall(face) / ImGui.GetFontSize() / Scale;

        public float Write(CaretakerFace face, float x, float top, float line, Vector4 ink, string text)
        {
            var tall = Tall(face);
            draw.AddText(ImGui.GetFont(), tall, At(x, top + ((line - (tall / Scale)) / 2)), ImGui.GetColorU32(ink), text);
            return x + Width(face, text);
        }

        public string Fit(CaretakerFace face, string text, float width)
        {
            var fits = text;
            while (fits.Length > 1 && Width(face, fits) > width)
            {
                fits = fits[..^2] + "…";
            }

            return fits;
        }

        public IReadOnlyList<string> Wrap(CaretakerFace face, string text, float width)
        {
            List<string> lines = [string.Empty];
            foreach (var word in text.Split(' '))
            {
                var longer = lines[^1].Length == 0 ? word : $"{lines[^1]} {word}";
                if (lines[^1].Length > 0 && Width(face, longer) > width)
                {
                    lines.Add(word);
                }
                else
                {
                    lines[^1] = longer;
                }
            }

            return lines;
        }

        public void Icon(FontAwesomeIcon icon, float x, float y, float size, Vector4 ink)
        {
            ImGui.PushFont(UiBuilder.IconFont);
            var glyph = icon.ToIconString();
            var wide = ImGui.CalcTextSize(glyph) * (size * Scale / ImGui.GetFontSize());
            draw.AddText(UiBuilder.IconFont, size * Scale, At(x, y) - (wide / 2), ImGui.GetColorU32(ink), glyph);
            ImGui.PopFont();
        }

        private static float Tall(CaretakerFace face) => Scale * face switch
        {
            CaretakerFace.Speech or CaretakerFace.SpeechStrong => 18,
            CaretakerFace.Note or CaretakerFace.NoteStrong => 14,
            _ => 16,
        };
    }
}
