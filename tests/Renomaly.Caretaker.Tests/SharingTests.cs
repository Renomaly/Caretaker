using System.Numerics;
using Dalamud.Interface;

namespace Renomaly.Caretaker.Tests;

/// <summary>
/// One Caretaker for all plugins: every row of "What players see" in the plan (approved by Renomaly, 2026-12-29), with
/// pretend plugins. That there's never a second one is checked in every frame (<see cref="PretendGame.Frame"/>).
/// </summary>
public class SharingTests
{
    private static readonly Vector2 Face = new(10, 20);

    private readonly PretendGame game = new();

    [Fact]
    public void AloneHeAnswersForThatPlugin()
    {
        var estate = game.Load("EstateKeeper").Know("Any plots?", "Three.");
        game.Seconds();
        Assert.True(estate.Share.Shows);
        estate.Share.Toggle(Face);
        Assert.True(estate.Share.IsOut);
        Assert.Equal("Hello from EstateKeeper!", estate.Figure.Says);
        estate.Figure.Ask("Any plots?");
        Assert.Equal("Three.", estate.Figure.Says);
        estate.Figure.Ask("Any mounts?");
        Assert.Equal("EstateKeeper doesn't know.", estate.Figure.Says);
        estate.Share.Toggle(Face);
        Assert.False(estate.Share.IsOut);
        Assert.Empty(game.Troubles);
    }

    [Fact]
    public void WithoutAWireThePluginKeepsHimToItself()
    {
        var plugin = game.Load("Other");
        using var share = new CaretakerShare(plugin, h => new PretendFigure(h), null, (_, _) => Assert.Fail("Nothing goes wrong."));
        Assert.True(share.Shows);
        share.Toggle(Face);
        Assert.True(share.IsOut);
        share.Draw();
        share.Leave();
        Assert.False(share.IsOut);
    }

    [Fact]
    public void WhatHeWasToldAboutThePlayerCountsEverywhere()
    {
        var (curio, estate) = Two();
        estate.Crop = "Old World Figs";
        estate.Know("Any plots?", "Three.");
        curio.Share.Toggle(Face);
        Shower().Ask("Any plots?");
        Shower().Ask("Call me Captain");
        Assert.Contains("interrupted", curio.Did);
        Assert.Contains("interrupted", estate.Did);

        // Only EstateKeeper knows crops.
        Shower().Ask("My favourite crop is figs");
        Assert.Equal("Old World Figs? Excellent taste. I'll remember that.", Shower().Says);
        curio.Corner = new(30, 40);
        game.Seconds();
        game.Seconds();
        foreach (var plugin in new[] { curio, estate })
        {
            Assert.Equal(("Captain", "Old World Figs", new Vector2(30, 40)), (plugin.CalledBy, plugin.FavouriteCrop, plugin.Corner));
        }

        Shower().Ask("Forget everything about me");
        game.Seconds();
        game.Seconds();
        Assert.All([curio, estate], p => Assert.True(p.CalledBy is null && p.FavouriteCrop is null && p.Corner is not null));
        Assert.Empty(game.Troubles);
    }

    [Fact]
    public void APluginKnowsWhetherHeStillSaysItsAnswer()
    {
        var (shows, other) = Showing();
        foreach (var plugin in new[] { shows, other })
        {
            // Asked beside the other plugin's window, and told by a button.
            var trip = new CaretakerReply("Off we go!");
            plugin.Knows["Take me there"] = (CaretakerClaim.Sure, () => trip);
            var beside = plugin == shows ? other : shows;
            beside.Share.Toggle(Face);
            Assert.False(plugin.Share.Says(trip));
            Shower().Ask("Take me there");
            Later();
            Assert.True(plugin.Share.Says(trip));
            Assert.False(beside.Share.Says(trip));
            Assert.False(plugin.Share.Says(new CaretakerReply("Off we go!")));
            Shower().Ask("Something else");
            Later();
            Assert.False(plugin.Share.Says(trip));
            plugin.Share.Tell(trip);
            Later();
            Assert.True(plugin.Share.Says(trip));
            Shower().Leave();
            Later();
            Assert.False(plugin.Share.Says(trip));
            plugin.Knows.Clear();
        }

        Assert.Empty(game.Troubles);
    }

    // As at a logout, where the plugin that sends him home may not be the one that shows him.
    [Fact]
    public void APluginSendsHimHomeAlsoWhenAnotherShowsHim()
    {
        var (shows, other) = Showing();
        foreach (var opens in new[] { shows, other })
        {
            opens.Share.Toggle(Face);
            Later();
            Assert.True(opens.Share.IsOut && Shower().IsOut);
            Assert.False(other.Share.Shows);
            other.Share.Leave();
            Later();
            Assert.False(opens.Share.IsOut || Shower().IsOut);
        }

        Assert.Empty(game.Troubles);
    }

    [Fact]
    public void OneAnswersForAll()
    {
        var (curio, estate) = Two();
        estate.Know("Any plots?", "Three.");
        curio.Know("Where's Fenrir?", "In the Arcanion.");
        curio.Share.Toggle(Face);
        foreach (var _ in Enumerable.Range(0, 2))
        {
            Shower().Ask("Any plots?");
            Assert.Equal("Three.", Shower().Says);
            Shower().Ask("Where's Fenrir?");
            Assert.Equal("In the Arcanion.", Shower().Says);
        }

        Assert.DoesNotContain("asked: Any plots?", curio.Did);
        Assert.DoesNotContain("asked: Where's Fenrir?", estate.Did);
        Assert.Empty(game.Troubles);
    }

    [Fact]
    public void AClickInAnotherWindowBringsHimOver()
    {
        var (curio, estate) = Two();
        estate.Share.Toggle(Face);
        Assert.Equal("EstateKeeper", Shower().Beside);
        Assert.Equal("Hello from EstateKeeper!", Shower().Says);
        Assert.True(estate.Share.IsOut);
        Assert.False(curio.Share.IsOut);
        curio.Share.Toggle(new(70, 80));
        Assert.Equal(("Curio", new Vector2(70, 80)), (Shower().Beside, Shower().Face!.Value));
        Assert.Equal("Hello from Curio!", Shower().Says);
        Assert.True(curio.Share.IsOut);
        Later();
        Assert.False(estate.Share.IsOut);
        curio.Share.Toggle(Face);
        Assert.False(Shower().IsOut);
    }

    [Fact]
    public void TheNewestShowsHim()
    {
        var estate = game.Load("EstateKeeper", c => c with { Version = 3 });
        var curio = game.Load("Curio", c => c with { Version = 2 });
        game.Seconds(2);
        Assert.True(estate.Share.Shows);
        Assert.False(curio.Share.Shows);
        curio.Share.Toggle(Face);
        Assert.True(estate.Figure.IsOut);
        Assert.Equal("Curio", estate.Figure.Beside);
    }

    [Fact]
    public void ANewerOneWaitsUntilHeIsBack()
    {
        var estate = game.Load("EstateKeeper");
        game.Seconds();
        estate.Share.Toggle(Face);
        var curio = game.Load("Curio", c => c with { Version = CaretakerCard.Newest + 1 });
        game.Seconds(5);
        Assert.True(estate.Share.Shows);
        Assert.True(estate.Figure.IsOut);
        estate.Share.Toggle(Face);
        game.Seconds();
        Assert.True(curio.Share.Shows);
        Assert.False(estate.Share.Shows);
    }

    [Fact]
    public void WithTheSameVersionWhoeverHasHimKeepsHim()
    {
        var estate = game.Load("EstateKeeper");
        game.Seconds();
        var curio = game.Load("Curio");
        game.Seconds(5);
        Assert.True(estate.Share.Shows);
        Assert.False(curio.Share.Shows);
    }

    [Fact]
    public void AnotherOneTakesOverAtOnce()
    {
        var (curio, estate) = Two();
        var (shows, waits) = curio.Share.Shows ? (curio, estate) : (estate, curio);
        shows.Share.Toggle(Face);
        game.Unload(shows);
        Assert.True(waits.Share.Shows);
        Assert.False(waits.Share.IsOut);
        waits.Share.Toggle(Face);
        Assert.Equal($"Hello from {waits.Name}!", waits.Figure.Says);
        Assert.Empty(game.Troubles);
    }

    [Fact]
    public void AnotherOneTakesOverWithoutAGoodbye()
    {
        var (curio, estate) = Two();
        var (shows, waits) = curio.Share.Shows ? (curio, estate) : (estate, curio);
        game.Crash(shows);
        game.Seconds(CaretakerCircle.Patience + 1);
        Assert.True(waits.Share.Shows);
        waits.Share.Toggle(Face);
        Assert.True(waits.Share.IsOut);
    }

    [Fact]
    public void HeGoesHomeWithThePluginHeIsBeside()
    {
        var (shows, other) = Showing();
        other.Share.Toggle(Face);
        Assert.True(shows.Figure.IsOut);
        game.Unload(other);
        Assert.False(shows.Figure.IsOut);
        shows.Share.Toggle(Face);
        Assert.Equal(shows.Name, shows.Figure.Beside);
    }

    [Fact]
    public void AnAnswerGoesWithThePluginThatGaveIt()
    {
        var (shows, other) = Showing();
        other.Know("Any mounts?", "Two.");
        shows.Share.Toggle(Face);
        shows.Figure.Ask("Any mounts?");
        Assert.Equal("Two.", shows.Figure.Says);
        game.Unload(other);
        Assert.True(shows.Figure.IsOut);
        Assert.Equal($"Hello from {shows.Name}!", shows.Figure.Says);
    }

    [Fact]
    public void BesideAnOldEstateKeeperNobodyShowsASecondOne()
    {
        game.OldEstateKeeper = true;
        var curio = game.Load("Curio");
        var chroma = game.Load("ChromaLink");
        game.Seconds();
        foreach (var plugin in new[] { curio, chroma })
        {
            Assert.Equal(CaretakerStanding.UpdateEstateKeeper, plugin.Share.Standing);
            plugin.Share.Toggle(Face);
            plugin.Share.Tell(new("Psst."));
            Assert.False(plugin.Share.IsOut);
            Assert.False(plugin.Figure.IsOut);
        }

        // Updated, it says so, and he's there for all of them.
        game.OldEstateKeeper = false;
        game.Load("EstateKeeper");
        game.Seconds();
        curio.Share.Toggle(Face);
        Assert.True(curio.Share.IsOut);
    }

    [Fact]
    public void APluginThatIsTooOldIsLeftOutAndSaysSo()
    {
        var curio = game.Load("Curio", c => c with { Version = CaretakerCard.Newest + 1, Protocol = 4, Oldest = 3 }).Know("Any mounts?", "Two.");
        var chroma = game.Load("ChromaLink").Know("Any mounts?", "Pink ones.");
        game.Seconds(2);
        Assert.True(curio.Share.Shows);
        Assert.Equal(CaretakerStanding.Ready, curio.Share.Standing);
        Assert.Equal(CaretakerStanding.UpdateThis, chroma.Share.Standing);
        chroma.Share.Toggle(Face);
        Assert.False(chroma.Share.IsOut);
        Assert.False(curio.Figure.IsOut);
        curio.Share.Toggle(Face);
        curio.Figure.Ask("Any mounts?");
        Assert.Equal("Two.", curio.Figure.Says);
        Assert.Empty(chroma.Did);
    }

    [Fact]
    public void HeHearsWhetherThePlayerIsAway()
    {
        var (shows, _) = Showing();
        Assert.False(shows.Figure.Away);
        shows.Away = true;
        Assert.True(shows.Figure.Away);
        shows.Away = false;
        Assert.False(shows.Figure.Away);
    }

    [Fact]
    public void AfterAFaultTheNextOneShowsHim()
    {
        var (shows, waits) = Showing();
        shows.Share.Toggle(Face);
        shows.Figure.Fails = true;
        game.Frame();
        Assert.False(shows.Share.Shows);
        Assert.True(waits.Share.Shows);
        Assert.Single(game.Troubles);

        // The plugin with the fault can still call him.
        shows.Share.Toggle(Face);
        Assert.True(waits.Figure.IsOut);
        Assert.Equal(shows.Name, waits.Figure.Beside);
    }

    [Fact]
    public void AloneAfterAFaultAClickTriesAgain()
    {
        var estate = game.Load("EstateKeeper");
        game.Seconds();
        estate.Share.Toggle(Face);
        estate.Figure.Fails = true;
        game.Frame();
        Assert.Equal(CaretakerStanding.Unable, estate.Share.Standing);
        estate.Figure.Fails = false;
        estate.Share.Toggle(Face);
        game.Frame();
        Assert.True(estate.Share.IsOut);
    }

    [Fact]
    public void WhatThePlayerChangesInOneChangesInAll()
    {
        var (curio, estate) = Two();
        curio.Size = 140;
        curio.Put = new(300, 400);
        game.Seconds();
        Assert.Equal((140, new Vector2(300, 400)), (estate.Size, estate.Put!.Value));
        estate.Outfits = false;
        game.Seconds();
        Assert.False(curio.Outfits);
        Assert.Equal(140, curio.Size);
        Assert.True(estate.Saves > 0 && curio.Saves > 0);
        var saves = estate.Saves + curio.Saves;
        game.Seconds(5);
        Assert.Equal(saves, estate.Saves + curio.Saves);
    }

    [Fact]
    public void HisColourIsTheSameInAll()
    {
        var (curio, estate) = Two();
        estate.Share.Paint(CaretakerColour.Plum);
        Assert.Equal((CaretakerColour.Plum, CaretakerColour.Plum), (curio.Colour, estate.Colour));
        Assert.True(estate.Saves > 0 && curio.Saves > 0);
        var late = game.Load("ChromaLink");
        game.Seconds();
        Assert.Equal(CaretakerColour.Plum, late.Colour);
    }

    [Fact]
    public void EstateKeepersPlayersKeepWhatTheyChose()
    {
        // From before there was a time to note, beside a plugin that has just been installed.
        var curio = game.Load("Curio");
        game.Seconds();
        var estate = game.Load("EstateKeeper", before: p => (p.Size, p.Quiet, p.Met) = (75, true, true));
        game.Seconds();
        Assert.Equal((75, true, true), (estate.Size, estate.Quiet, estate.Met));
        Assert.Equal((75, true, true), (curio.Size, curio.Quiet, curio.Met));
    }

    [Fact]
    public void WhatWasChangedAloneCountsOnceTheyMeet()
    {
        var estate = game.Load("EstateKeeper", before: p => (p.Size, p.ChangedAt) = (75, 1000));
        var curio = game.Load("Curio", before: p => (p.Size, p.ChangedAt) = (130, 2000));
        game.Seconds();
        Assert.Equal((130, 130), (estate.Size, curio.Size));
    }

    // Likely what DalamudQA saw on EstateKeeper 227, 2027-01-02: 99% became 90% by itself.
    [Fact]
    public void AnOldSizeDoesNotComeBackWithSomethingElse()
    {
        var curio = game.Load("Curio", before: p => (p.Size, p.ChangedAt) = (90, 1000));
        game.Seconds();

        // As when he gets a corner, is carried or gets another colour while EstateKeeper isn't there.
        curio.Corner = new(30, 40);
        game.Seconds();
        game.Unload(curio);
        curio = game.Load("Curio", before: p => (p.Size, p.Corner, p.ChangedAt, p.ChangeTimes) = (curio.Size, curio.Corner, curio.ChangedAt, curio.ChangeTimes));
        game.Seconds();
        var estate = game.Load("EstateKeeper", before: p => (p.Size, p.ChangedAt) = (99, 2000));
        game.Seconds(2);
        Assert.All([curio, estate], p => Assert.Equal((99, new Vector2(30, 40)), (p.Size, p.Corner)));
        Assert.Empty(game.Troubles);
    }

    [Fact]
    public void HeIntroducesHimselfOnce()
    {
        var (shows, other) = Showing();
        shows.Met = true;
        game.Seconds();
        Assert.True(other.Met);
        other.Share.Meet(Face);
        Assert.False(shows.Figure.IsOut);
    }

    [Fact]
    public void HeIntroducesHimselfInThePluginThatIsSetUp()
    {
        var (shows, other) = Showing();
        other.Share.Meet(Face);
        Assert.Equal($"Good day! I'm at the top of {other.Name}.", shows.Figure.Says);
    }

    [Fact]
    public void AButtonRunsInItsOwnPlugin()
    {
        var (shows, other) = Showing();
        other.Knows["Any mounts?"] = (CaretakerClaim.Sure, () => new("Two at *Limsa|spot:1*.")
        {
            Main = new("Teleport", FontAwesomeIcon.Map, () => other.Did.Add("teleported"), "go") { Ends = true },
            Other = new("Next", FontAwesomeIcon.ArrowRight, () => other.Share.Tell(new("And one here."), "Next")),
            Chips = [new("Who?", FontAwesomeIcon.Question, () => other.Share.Ask("Who?")), new("Oops", FontAwesomeIcon.Bug, () => throw new InvalidOperationException("Oops"))],
            Rows = [new("A chocobo", FontAwesomeIcon.Feather) { Run = () => other.Did.Add("opened"), Note = "Yellow", Whole = true, Value = "5 gil", Tone = Tone.Good, Ink = Tone.Lost, Picture = 7, Keys = ["row:1"] }, new("Only to read", FontAwesomeIcon.Book)],
            Opens = () => other.Did.Add("page"),
            Hint = "Which one?",
            Note = "Quiet",
            Glad = true,
            Unsure = true,
            Looks = false,
            Patience = 3,
            Crop = 12,
            Mood = CaretakerAct.Job,
            Job = 24,
        });
        other.Know("Who?", "Me.");

        // The plugin that shows him knows that question too, but it's the other one's button.
        shows.Know("Who?", "Not me.");
        shows.Share.Toggle(Face);
        shows.Figure.Ask("Any mounts?");
        var reply = shows.Figure.Reply!;
        Assert.Contains("page", other.Did);
        Assert.Equal(("Two at Limsa.", "Which one?", "Quiet", true, true, false, 3f, 12, CaretakerAct.Job, 24, other.Name), (reply.Says.Text, reply.Hint, reply.Note, reply.Glad, reply.Unsure, reply.Looks, reply.Patience, reply.Crop, reply.Mood, reply.Job, reply.From));
        Assert.Equal((7, 5), (reply.Says.Marks[0].Start, reply.Says.Marks[0].Length));
        Assert.Equal(("Teleport", FontAwesomeIcon.Map, "go", true), (reply.Main!.Words, reply.Main.Icon, reply.Main.Id, reply.Main.Ends));
        var row = reply.Rows[0];
        Assert.Equal(("A chocobo", FontAwesomeIcon.Feather, "Yellow", true, "5 gil", Tone.Good, Tone.Lost, 7u), (row.Title, row.Icon, row.Note, row.Whole, row.Value, row.Tone, row.Ink, row.Picture));
        Assert.Null(reply.Rows[1].Run);
        Assert.DoesNotContain("teleported", other.Did);
        reply.Main.Run();
        row.Run!();
        Assert.Contains("teleported", other.Did);
        Assert.Contains("opened", other.Did);
        reply.Chips[0].Run();
        Assert.Equal("Me.", shows.Figure.Says);
        reply.Chips[1].Run();
        Assert.Equal($"{other.Name} is sorry.", shows.Figure.Says);
        reply.Other!.Run();
        Assert.Equal(("And one here.", "Next"), (shows.Figure.Says, shows.Figure.About));
        Assert.Empty(game.Troubles);
    }

    [Fact]
    public void AnAnswerThatTakesTimeComesFromItsPlugin()
    {
        var (shows, other) = Showing();
        CaretakerReply? known = null;
        other.Knows["Price?"] = (CaretakerClaim.Sure, () => new("No idea.") { Once = () => known });
        other.Knows["Name it"] = (CaretakerClaim.Sure, () => new("What name?") { Hears = w => w == "no" ? null : new($"{w} it is.") });
        shows.Share.Toggle(Face);
        shows.Figure.Ask("Price?");
        game.Frame();
        Assert.Equal("No idea.", shows.Figure.Says);
        known = new("Nine gil.");
        game.Frame();
        Assert.Equal("Nine gil.", shows.Figure.Says);
        shows.Figure.Ask("Name it");
        shows.Figure.Ask("Bo");
        Assert.Equal("Bo it is.", shows.Figure.Says);
        shows.Figure.Ask("Name it");
        shows.Know("no", "Very well.");
        shows.Figure.Ask("no");
        Assert.Equal("Very well.", shows.Figure.Says);
    }

    [Fact]
    public void AButtonOfAPluginThatIsGoneSaysSorry()
    {
        var (shows, other) = Showing();
        other.Knows["Go?"] = (CaretakerClaim.Sure, () => new("Go.") { Main = new("Go", FontAwesomeIcon.Map, () => other.Did.Add("went")) });
        shows.Share.Toggle(Face);
        shows.Figure.Ask("Go?");
        var button = shows.Figure.Reply!.Main!;
        game.Unload(other);
        Assert.Throws<InvalidOperationException>(button.Run);
        Assert.DoesNotContain("went", other.Did);
    }

    [Fact]
    public void WhenTwoAreSureHeAsksWhichOne()
    {
        var (shows, other) = Showing();
        shows.Know("Seals?", "For a chair.");
        other.Know("Seals?", "For a mount.");
        shows.Share.Toggle(Face);
        shows.Figure.Ask("Seals?");
        var chips = shows.Figure.Reply!.Chips;
        Assert.Equal([shows.Name, other.Name], chips.Select(c => c.Words));
        Assert.DoesNotContain("asked: Seals?", shows.Did.Concat(other.Did));
        chips[1].Run();
        Assert.Equal("For a mount.", shows.Figure.Says);
        chips[0].Run();
        Assert.Equal("For a chair.", shows.Figure.Says);
    }

    [Fact]
    public void AReminderComesFromAPluginThatDoesNotShowHim()
    {
        var (shows, other) = Showing();
        shows.Brings = true;
        game.Seconds();
        Later();
        Assert.True(other.Share.MayCome);
        other.Busy = true;
        Assert.False(other.Share.MayCome);
        other.Share.Bring(new("The boat leaves."), "Reminder");
        Assert.Equal(("The boat leaves.", "Reminder"), (shows.Figure.Says, shows.Figure.About));
        Assert.True(other.Share.Brings);
        Assert.False(shows.Share.Brings);
        Assert.Equal((new Vector2(1, 2), new Vector2(3, 4)), other.Share.Covers);
        other.Share.Reword(new("The boat left."));
        Assert.Equal("The boat left.", shows.Figure.Says);
        Assert.True(other.Share.Brings);
        shows.Share.BroughtIt();
        Assert.True(shows.Figure.IsOut);
        other.Share.BroughtIt();
        Assert.False(shows.Figure.IsOut);
    }

    [Fact]
    public void AReminderIsOverWhenItsPluginIsGone()
    {
        var (shows, other) = Showing();
        shows.Share.Toggle(Face);
        other.Share.Bring(new("The boat leaves."), "Reminder");
        game.Unload(other);
        Assert.False(shows.Figure.Brings);
    }

    [Fact]
    public void NewsOfEveryPluginIsTold()
    {
        var (shows, other) = Showing();
        other.News = "A mount!";
        game.Seconds();
        Assert.NotNull(other.News);
        shows.Share.Toggle(Face);
        game.Frame();
        Assert.Equal(("A mount!", "News"), (shows.Figure.Says, shows.Figure.About));
        Assert.Null(other.News);
        Assert.Equal(other.Name, shows.Figure.Reply!.From);
    }

    [Fact]
    public void TheLanternLightsThePageItSpeaksOf()
    {
        var (shows, other) = Showing();
        other.Know("Any mounts?", "At *Limsa|spot:1*.");
        shows.Share.Toggle(Face);
        shows.Figure.Ask("Any mounts?");
        game.Frame();
        Assert.Equal(["spot:1"], other.Figure.Light.Lights);
        Assert.DoesNotContain("spot:1", shows.Figure.Light.Lights);
        shows.Figure.Ask("Something else");
        game.Frame();
        Assert.Empty(other.Figure.Light.Lights);

        // Nothing stays lit when the plugin that shows him goes.
        shows.Figure.Ask("Any mounts?");
        game.Frame();
        Assert.NotEmpty(other.Figure.Light.Lights);
        game.Unload(shows);
        Assert.Empty(other.Figure.Light.Lights);
    }

    [Fact]
    public void DroppedInAnotherWindowHeExplainsWhatIsThere()
    {
        var (shows, other) = Showing();
        shows.Share.Toggle(Face);
        other.Figure.Light.Under = new CaretakerFind("How rare it is", "mount:1", new(1, 1), new(9, 9));
        var found = shows.Figure.Carry();
        game.Frame();
        Assert.True(other.Figure.Light.Seeks);
        Assert.Equal(new Vector2(9, 9), found!.To);
        shows.Figure.Drop(found);
        game.Frame();
        Assert.Equal($"{other.Name} explains How rare it is, mount:1.", shows.Figure.Says);
        Assert.False(other.Figure.Light.Seeks);
        other.Figure.Light.Under = new CaretakerFind("Only words", null, new(1, 1), new(9, 9));
        shows.Figure.Drop(shows.Figure.Carry()!);
        Assert.Equal($"{other.Name} explains Only words, -.", shows.Figure.Says);
    }

    [Fact]
    public void SwitchedOffInOneHeGoesFromAll()
    {
        var (shows, other) = Showing();
        shows.Share.Toggle(Face);
        other.Shown = false;
        game.Seconds();
        Assert.False(shows.Shown);
        Assert.False(shows.Figure.IsOut);
    }

    [Fact]
    public void ThreePluginsWork()
    {
        var plugins = new[] { "Curio", "EstateKeeper", "ChromaLink" }.Select(n => game.Load(n).Know(n, $"{n} it is.")).ToList();
        game.Seconds(2);
        plugins[2].Share.Toggle(Face);
        foreach (var plugin in plugins)
        {
            Shower().Ask(plugin.Name);
            Assert.Equal($"{plugin.Name} it is.", Shower().Says);
        }
    }

    [Theory]
    [InlineData("")]
    [InlineData("[]")]
    [InlineData("{")]
    [InlineData("{\"id\":5}")]
    [InlineData("{\"id\":\"Odd\",\"version\":\"new\",\"window\":7,\"choices\":[1],\"out\":\"yes\",\"title\":null}")]
    [InlineData("{\"id\":\"Odd\",\"version\":99,\"protocol\":1,\"oldest\":1,\"unknown\":{\"x\":[1,2]}}")]
    public void AnOddTextHarmsNobody(string text)
    {
        var estate = game.Load("EstateKeeper").Know("Any plots?", "Three.");
        game.Seconds();
        estate.Share.Toggle(Face);
        game.Say(text);
        Assert.NotNull(game.Ask("EstateKeeper", text));
        estate.Figure.Ask("Any plots?");
        Assert.Equal("Three.", estate.Figure.Says);
        Assert.Empty(game.Troubles);
    }

    /// <summary>Without EstateKeeper he says once per conversation where he'd know it (Renomaly, 2027-01-01).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WithoutEstateKeeperHeSaysWhereHeKnowsHomes(bool another)
    {
        var curio = game.Load("Curio").Know("Which plot has a mount?", "None.").Know("Any housing minions for sale?", "Two.", CaretakerClaim.Maybe);
        if (another)
        {
            game.Load("ChromaLink");
        }

        game.Seconds(2);
        curio.Share.Toggle(Face);
        foreach (var (question, known) in new[] { ("Which plot has a mount?", "None."), ("Any housing minions for sale?", "Two.") })
        {
            Shower().Ask(question);
            Assert.Equal(known, Shower().Says);
        }

        const string Draw = "When is the next lottery draw?";
        Shower().Ask(Draw);
        Assert.Equal(Speech.Of(HomeQuestions.Says).Text, Shower().Says);
        Assert.DoesNotContain($"asked: {Draw}", curio.Did);
        Shower().Reply!.Other!.Run();
        Assert.Equal(["EstateKeeper"], game.Searched);
        Shower().Ask(Draw);
        Assert.Equal("Curio doesn't know.", Shower().Says);

        // In the next conversation again, and for a button's question too.
        curio.Share.Toggle(Face);
        game.FromTheList = false;
        curio.Share.Ask(Draw);
        Assert.Equal(Speech.Of(HomeQuestions.Says).Text, Shower().Says);
        Assert.Null(Shower().Reply!.Other);
        Assert.Empty(game.Troubles);
    }

    [Fact]
    public void AnEstateKeeperThatsInstalledIsNeverToBeInstalled()
    {
        game.EstateKeeperIsOff = true;
        var curio = game.Load("Curio");
        game.Seconds();
        curio.Share.Ask("When is the next lottery draw?");
        Assert.Equal("Curio doesn't know.", curio.Figure.Says);
        game.EstateKeeperIsOff = false;
        game.Load("EstateKeeper");
        game.Seconds(2);
        Shower().Ask("When is the next lottery draw?");
        Assert.DoesNotContain("Install", Shower().Says, StringComparison.Ordinal);
    }

    private (PretendPlugin Curio, PretendPlugin Estate) Two()
    {
        var pair = (game.Load("Curio"), game.Load("EstateKeeper"));
        game.Seconds(2);
        return pair;
    }

    private (PretendPlugin Shows, PretendPlugin Other) Showing()
    {
        var (curio, estate) = Two();
        return curio.Share.Shows ? (curio, estate) : (estate, curio);
    }

    // The one figure that's shown.
    private PretendFigure Shower() => game.Shower;

    // What a plugin heard about him is asked again after a moment.
    private static void Later() => Thread.Sleep(120);
}
