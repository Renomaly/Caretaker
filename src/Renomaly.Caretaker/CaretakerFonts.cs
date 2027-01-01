using Dalamud;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.GameFonts;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Plugin.Services;

namespace Renomaly.Caretaker;

/// <summary>
/// His typefaces, the same in every plugin: Noto Sans from inside the DLL, for Latin letters only. Japanese and the game's
/// symbols come from Dalamud's own files, so names in them still show.
/// </summary>
public sealed class CaretakerFonts : IDisposable
{
    private const string Regular = "noto-sans-400.ttf";
    private const string Bold = "noto-sans-600.ttf";

    // ImGui measures a font by the height of its line. That's this many times the size of its letters.
    private const float NotoLine = 1.362f;
    private const float JapaneseLine = 1.448f;

    // Dalamud draws text at 1.7, made for the game's thin letters. Noto Sans needs less.
    private const float Gamma = 1.25f;

    // In the order of CaretakerFace: the file and the size of the letters at 100% UI scale.
    internal static readonly (string File, float Size)[] Faces = [(Regular, 15), (Bold, 15), (Regular, 13.5f), (Bold, 13.5f), (Regular, 18), (Bold, 18)];

    private readonly IFontHandle[] handles = new IFontHandle[Faces.Length];
    private readonly CaretakerSizedFonts sized;
    private readonly IDataManager data;
    private readonly IPluginLog log;

    /// <summary>Initializes a new instance of the <see cref="CaretakerFonts"/> class.</summary>
    /// <param name="atlas">The plugin's own fonts, from its <c>UiBuilder</c>.</param>
    /// <param name="data">The game's data.</param>
    /// <param name="log">Where it notes what went wrong.</param>
    public CaretakerFonts(IFontAtlas atlas, IDataManager data, IPluginLog log)
    {
        ArgumentNullException.ThrowIfNull(atlas);
        (this.data, this.log) = (data, log);
        using (atlas.SuppressAutoRebuild())
        {
            for (var i = 0; i < Faces.Length; i++)
            {
                var (file, size) = Faces[i];
                var body = i == 0 ? null : handles[0];
                handles[i] = atlas.NewDelegateFontHandle(toolkit => Build(toolkit, file, size, body));
            }
        }

        sized = new CaretakerSizedFonts(atlas, handles[0]);
    }

    /// <summary>Writes with one of them until it's disposed of.</summary>
    /// <param name="face">The typeface.</param>
    public IDisposable Push(CaretakerFace face) => handles[(int)face].Push();

    /// <summary>Writes with one of them in a bubble of another size until it's disposed of.</summary>
    /// <param name="face">The typeface.</param>
    /// <param name="size">How large the bubble is, 1 for as it comes.</param>
    public IDisposable Push(CaretakerFace face, float size) => sized.Push(face, size) ?? Push(face);

    /// <summary>Gets how tall ImGui takes a line of one of them to be, at 100% UI scale.</summary>
    /// <param name="face">The typeface.</param>
    internal static float Line(CaretakerFace face) => Faces[(int)face].Size * NotoLine;

    /// <inheritdoc/>
    public void Dispose()
    {
        sized.Dispose();
        foreach (var handle in handles)
        {
            handle.Dispose();
        }
    }

    private void Build(IFontAtlasBuildToolkit toolkit, string file, float size, IFontHandle? body)
    {
        toolkit.OnPreBuild(tk =>
        {
            tk.Font = AddLetters(tk, file, size);
            if (body is null)
            {
                AddOtherLetters(tk, tk.Font, size);
            }
        });

        // The other faces borrow those letters from the first, at their own size.
        toolkit.OnPostBuild(tk =>
        {
            if (body is not null)
            {
                tk.CopyGlyphsAcrossFonts(tk.GetFont(body), tk.Font, missingOnly: true);
            }
        });
    }

    /// <summary>Adds the Latin letters of one of his files.</summary>
    /// <param name="tk">What builds the fonts.</param>
    /// <param name="file">The file.</param>
    /// <param name="size">The size of the letters at 100% UI scale.</param>
    internal static ImFontPtr AddLetters(IFontAtlasBuildToolkitPreBuild tk, string file, float size) => tk.AddFontFromMemory(
        CaretakerFiles.Read(file),
        new SafeFontConfig
        {
            // On a whole or half pixel, so the letters stay sharp.
            SizePx = MathF.Round(size * NotoLine * tk.Scale * 2) / 2 / tk.Scale,
            OversampleH = 2,
            PixelSnapH = false,
            RasterizerGamma = Gamma,
        },
        file);

    private void AddOtherLetters(IFontAtlasBuildToolkitPreBuild tk, ImFontPtr font, float size)
    {
        try
        {
            tk.AddDalamudAssetFont(DalamudAsset.NotoSansCjkRegular, new SafeFontConfig
            {
                SizePx = size * JapaneseLine,
                MergeFont = font,
                GlyphRanges = GameLetters(),
                RasterizerGamma = Gamma,
            });
            tk.AddGameSymbol(new SafeFontConfig { SizePx = size * 1.2f, MergeFont = font });
            tk.AttachExtraGlyphsForDalamudLanguage(new SafeFontConfig { SizePx = size * JapaneseLine, MergeFont = font });
        }
        catch (Exception ex)
        {
            log.Warning(ex, "Names in other alphabets won't show in Caretaker's bubble: their letters couldn't be loaded");
        }
    }

    // Every letter the game's own text font can draw, which is what its item, company and estate names use.
    private ushort[] GameLetters() =>
        data.GetFile("common/font/AXIS_12.fdt") is { } file
            ? new FdtReader(file.Data).Glyphs.Select(g => g.Char).ToGlyphRange(addFallbackCodepoints: false, addEllipsisCodepoints: false)
            : [0x3000, 0x30FF, 0x4E00, 0x9FFF, 0xFF00, 0xFFEF, 0];
}
