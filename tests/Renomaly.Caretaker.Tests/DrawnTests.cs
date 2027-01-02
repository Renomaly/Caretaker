using System.Numerics;
using System.Reflection;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Plugin.Services;

namespace Renomaly.Caretaker.Tests;

/// <summary>A test that draws with the real ImGui, which ships with Dalamud for Windows. Skipped elsewhere.</summary>
public sealed class DrawnFactAttribute : FactAttribute
{
    public DrawnFactAttribute()
    {
        if (!OperatingSystem.IsWindows())
        {
            Skip = "Dalamud's cimgui is only there for Windows.";
        }
    }
}

/// <summary>Two plugins with the real figure and real windows, in one ImGui, as in the game.</summary>
public sealed unsafe class DrawnTests : IDisposable
{
    private readonly ImGuiContextPtr context;
    private readonly PretendGame game = new();
    private readonly Drawn curio;
    private readonly Drawn estate;

    public DrawnTests()
    {
        context = ImGui.CreateContext();
        ImGui.SetCurrentContext(context);
        var io = ImGui.GetIO();
        io.Handle->IniFilename = null;
        io.DisplaySize = new Vector2(1920, 1080);
        io.DeltaTime = 1 / 60f;
        io.Fonts.AddFontDefault();
        io.Fonts.Build();
        curio = new Drawn(game, "Curio", new(60, 300));
        estate = new Drawn(game, "EstateKeeper", new(1000, 300));
        Seconds();
        Seconds();
    }

    public void Dispose()
    {
        curio.Share.Dispose();
        estate.Share.Dispose();
        ImGui.DestroyContext(context);
    }

    [DrawnFact]
    public void HeStandsBesideTheWindowThatCalledHim()
    {
        Assert.True(curio.Share.Shows);
        estate.Share.Toggle(estate.At + new Vector2(300, 20));
        Frames(120);
        Assert.True(estate.Share.IsOut);

        // Curio draws him, beside EstateKeeper's window.
        var him = Him("curio");
        Assert.True(him.X > 700, $"He's at {him}, and EstateKeeper's window at {estate.At}.");
        curio.Share.Toggle(curio.At + new Vector2(300, 20));
        Frames(120);
        Assert.False(ImGuiP.FindWindowByName("##estatekeeper-caretaker") is { IsNull: false, Active: true });
        Assert.True(Him("curio").X < 900, $"He's at {Him("curio")}, and Curio's window at {curio.At}.");
        Assert.Empty(game.Troubles);
    }

    /// <summary>Pop-ups keep clear of him when the player called him too, and not only when he came with a reminder.</summary>
    [DrawnFact]
    public void HeSaysWhatHeCoversWheneverHeIsOut()
    {
        Assert.Null(curio.Share.Covers);
        curio.Share.Toggle(curio.At + new Vector2(300, 20));
        Frames(120);
        var him = Him("curio");
        Assert.True(curio.Share.Covers is var (from, to) && from.X < to.X && from.Y < to.Y && him.X < to.X, $"He's at {him} and covers {curio.Share.Covers}.");
        curio.Share.Toggle(curio.At + new Vector2(300, 20));
        Frames(240);
        Assert.Null(curio.Share.Covers);
    }

    /// <summary>His bubble is as large as he is, with its words, and goes back with him.</summary>
    [DrawnFact]
    public void HisBubbleGrowsWithHim()
    {
        curio.Share.Toggle(curio.At + new Vector2(300, 20));
        Frames(240);
        var (wide, tall) = (Bubble().X, Bubble().Y);
        Assert.Equal(366, wide, 1f);
        foreach (var (percent, size) in new[] { (160, 1.6f), (60, 0.8f), (100, 1f) })
        {
            curio.Share.Resize(percent);
            Frames(240);
            Assert.Equal(366 * size, Bubble().X, 1f);
            Assert.Equal(tall * size, Bubble().Y, 2f);
        }

        Assert.Empty(game.Troubles);

        static Vector2 Bubble() => ImGuiP.FindWindowByName("##curio-caretaker-bubble").Size;
    }

    /// <summary>Things to choose from are told apart by their whole name, which takes a second line where it has to.</summary>
    [DrawnFact]
    public void ALongNameOfARowGetsAnotherLine()
    {
        curio.Share.Toggle(curio.At + new Vector2(300, 20));
        Frames(240);
        var plain = Tall("Wall");
        Assert.Equal(plain + 21, Tall("Glade Mansion Wall with a name that is too long"), 1f);
        Assert.Equal(plain + 42, Tall(string.Join(' ', Enumerable.Repeat("Glade Mansion Wall", 20))), 1f);
        Assert.Empty(game.Troubles);

        float Tall(string name)
        {
            // With a picture, as an icon needs Dalamud's own typeface.
            curio.Stage.Tell(new CaretakerReply("Which one?") { Looks = false, Rows = [new(name, FontAwesomeIcon.Home) { Picture = 0, Note = "A wall", Value = "148,000 gil" }] });
            Frames(300);
            return ImGuiP.FindWindowByName("##curio-caretaker-bubble").Size.Y;
        }
    }

    [DrawnFact]
    public void HeGoesWithTheWindowHeIsBeside()
    {
        estate.Share.Toggle(estate.At);
        Frames(120);
        var before = Him("curio");
        estate.At -= new Vector2(150, 0);
        Frames(5);
        Assert.Equal(before.X - 150, Him("curio").X, 2f);
        estate.Open = false;
        Frames(10);
        Assert.False(curio.Share.IsOut || estate.Share.IsOut);
    }

    [DrawnFact]
    public void TheLanternLightsTheOtherPluginsPage()
    {
        estate.Plugin.Know("Lamp?", "It's *here|lamp*.");
        curio.Share.Toggle(curio.At);
        Frames(120);
        curio.Stage.Ask("Lamp?");
        Frames(240);
        Assert.True(estate.Share.Light.Shows);
        Assert.Equal("It's here.", curio.Share.Reply!.Says.Text);
        curio.Share.Leave();
        Frames(120);
        Assert.False(estate.Share.Light.Shows);
        Assert.Empty(game.Troubles);
    }

    [DrawnFact]
    public void AFaultWhileHeIsDrawnLeavesTheWindowsAlone()
    {
        curio.Share.Toggle(curio.At);
        Frames(120);
        curio.Look.Fails = true;
        Frames(3);
        Assert.False(curio.Share.Shows);
        Assert.True(estate.Share.Shows);
        Assert.Single(game.Troubles);
        curio.Share.Toggle(curio.At);
        Frames(120);
        Assert.True(curio.Share.IsOut);
        Assert.True(ImGuiP.FindWindowByName("##estatekeeper-caretaker") is { IsNull: false, Active: true });
        Assert.Single(game.Troubles);
    }

    /// <summary>
    /// ImGui checks at the end of a frame that whoever fills a drawing's points and corners by hand moved its writing places
    /// along. He's the last thing drawn in his window, so nothing after him puts them right.
    /// </summary>
    [DrawnFact]
    public void HisDrawingIsLeftAsImGuiWantsIt()
    {
        curio.Share.Toggle(curio.At);
        Assert.True(SpinWait.SpinUntil(
            () =>
            {
                Frames(1);
                return ImGuiP.FindWindowByName("##curio-caretaker") is { IsNull: false } window && window.DrawList.VtxBuffer.Size > 10_000;
            },
            TimeSpan.FromSeconds(20)));

        var draw = ImGuiP.FindWindowByName("##curio-caretaker").DrawList;
        Assert.True(draw.VtxWritePtr == draw.VtxBuffer.Data + draw.VtxBuffer.Size, "The next point would go to the wrong place.");
        Assert.True(draw.IdxWritePtr == draw.IdxBuffer.Data + draw.IdxBuffer.Size, "The next corner would go to the wrong place.");
        Assert.Empty(game.Troubles);
    }

    // The middle of the window he's drawn in.
    private static Vector2 Him(string plugin)
    {
        var window = ImGuiP.FindWindowByName($"##{plugin}-caretaker");
        Assert.False(window.IsNull);
        Assert.True(window.Active);
        return window.Pos + (window.Size / 2);
    }

    private void Seconds() => Frames(1, () => game.Tick());

    private void Frames(int count, Action? before = null)
    {
        for (var i = 0; i < count; i++)
        {
            if (i % 60 == 59)
            {
                game.Tick();
            }

            before?.Invoke();
            ImGui.NewFrame();
            foreach (var plugin in new[] { curio, estate })
            {
                plugin.Draw();
            }

            ImGui.Render();
        }
    }

    private sealed class Drawn
    {
        public Drawn(PretendGame game, string name, Vector2 at)
        {
            At = at;
            Look = new DrawnLook();
            Plugin = game.Load(name, h => Stage = new CaretakerStage(h, Textures.Make(), Nothing<IPluginLog>.Make()) { EventRuns = () => false }, Look, () => Open ? (At, new Vector2(500, 400)) : null);

            // The field for questions needs Dalamud's own typeface for its arrow.
            Plugin.Quiet = true;
        }

        public PretendPlugin Plugin { get; }

        public CaretakerStage Stage { get; private set; } = null!;

        public CaretakerShare Share => Plugin.Share;

        public DrawnLook Look { get; }

        public Vector2 At { get; set; }

        public bool Open { get; set; } = true;

        public void Draw()
        {
            if (Open)
            {
                ImGui.SetNextWindowPos(At);
                ImGui.SetNextWindowSize(new(500, 400));
                ImGui.Begin($"{Plugin.Name}###{Plugin.Name}-window", ImGuiWindowFlags.NoSavedSettings);
                Light.Spot("lamp", At + new Vector2(100, 100), At + new Vector2(200, 140));
                Light.DrawOver(At, At + new Vector2(0, 40), At + new Vector2(500, 400));
                ImGui.End();
            }

            Share.Draw();
        }

        private CaretakerLight Light => Stage.Light;
    }

    // ImGui's own typeface for everything.
    private sealed class DrawnLook : ICaretakerLook, IDisposable
    {
        public bool Fails { get; set; }

        public bool Moving => true;

        // Fails where he writes what he says, in the middle of his window.
        public IDisposable Push(CaretakerFace face) => Fails && face == CaretakerFace.Speech ? throw new InvalidOperationException("No ink.") : this;

        public void Dispose()
        {
        }
    }

    // Dalamud's textures, as far as he needs them: whatever picture he hands in is one without a number.
    private class Textures : DispatchProxy
    {
        public static ITextureProvider Make() => Create<ITextureProvider, Textures>();

        protected override object? Invoke(MethodInfo? method, object?[]? args) =>
            method!.Name == nameof(ITextureProvider.CreateFromRawAsync) ? Task.FromResult(Picture.Make()) : throw new NotSupportedException(method.Name);
    }

    private class Picture : DispatchProxy
    {
        public static IDalamudTextureWrap Make() => Create<IDalamudTextureWrap, Picture>();

        protected override object? Invoke(MethodInfo? method, object?[]? args) =>
            method!.ReturnType is { IsValueType: true } type && type != typeof(void) ? Activator.CreateInstance(type) : null;
    }

    // A service of Dalamud's that does nothing.
    private class Nothing<T> : DispatchProxy
        where T : class
    {
        public static T Make() => Create<T, Nothing<T>>();

        protected override object? Invoke(MethodInfo? method, object?[]? args) => method!.ReturnType == typeof(void) ? null : throw new NotSupportedException(method.Name);
    }
}
