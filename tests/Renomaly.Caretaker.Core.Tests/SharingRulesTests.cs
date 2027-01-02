using System.Numerics;

namespace Renomaly.Caretaker.Tests;

/// <summary>Who shows him, who answers, and what plugins write to each other.</summary>
public class SharingRulesTests
{
    private static readonly HashSet<string> Nobody = ["Curio"];

    [Theory]
    [InlineData("EstateKeeper", "0.1.0.1065", true, false, true)]
    [InlineData("EstateKeeper", "0.1.0.1200", true, false, true)]
    [InlineData("EstateKeeper", "0.1.0.900", true, false, false)] // from before he was in it
    [InlineData("EstateKeeper", "0.1.0.1065", false, false, false)]
    [InlineData("EstateKeeper", "0.1.0.1065", true, true, false)] // paused beside another copy
    [InlineData("EstateKeeperDev", "0.1.0.0", true, false, true)]
    [InlineData("EstateKeeperQA", "0.1.0.0", true, false, true)]
    [InlineData("EstateKeeperFriend", "0.1.0.1065", true, false, false)]
    [InlineData("Lifestream", "2.0.0.0", true, false, false)]
    public void AnOlderEstateKeeperKeepsHim(string name, string version, bool loaded, bool paused, bool keeps) =>
        Assert.Equal(keeps, OlderCaretaker.Runs([(name, loaded, Version.Parse(version))], Nobody, _ => paused));

    [Fact]
    public void WhatHeWasToldNeverShowsInALog() => Assert.DoesNotContain("Captain", new CaretakerCard("Curio", "Curio") { Choices = new() { CalledBy = "Captain", FavouriteCrop = "Captain" } }.ToString(), StringComparison.Ordinal);

    [Fact]
    public void AnEstateKeeperThatSharesHimIsNotOlder()
    {
        Assert.False(OlderCaretaker.Runs([("EstateKeeper", true, new Version(0, 1, 0, 1300))], new HashSet<string> { "EstateKeeper" }, _ => false));
        Assert.True(OlderCaretaker.Runs([("EstateKeeper", true, new Version(0, 1, 0, 1065))], Nobody, _ => throw new InvalidOperationException("It has no such answer.")));
    }

    [Fact]
    public void ACardReadsAsItWasWritten()
    {
        var card = new CaretakerCard("Curio", "Curio \"beta\"")
        {
            Version = 7,
            Protocol = 3,
            Oldest = 2,
            Holds = true,
            Out = true,
            Able = false,
            News = true,
            Window = "Curio###main",
            SetUp = "Set-up###setup",
            Choices = new CaretakerChoices { Shown = false, Brings = true, Outfits = false, Size = 130, Colour = CaretakerColour.Plum, Quiet = true, Met = true, At = new Vector2(12.5f, -3), Corner = new Vector2(7, 8), CalledBy = "Captain", FavouriteCrop = "Old World Figs", ChangedAt = 1_798_675_200_123, Times = "size:12" },
        };
        Assert.Equal(card, CaretakerCard.Read(card.Write(), out var gone));
        Assert.False(gone);
        Assert.Equal("Curio", CaretakerCard.Read(CaretakerCard.Goodbye("Curio"), out gone)?.Id);
        Assert.True(gone);
    }

    [Fact]
    public void AnOlderCaretakerDoesNotTakeTheColourAway()
    {
        // As EstateKeeper's release with pull request 213 says it: without a colour.
        const string Older = """{"id":"EstateKeeper","choices":{"size":140,"changed":9000}}""";
        var theirs = CaretakerCard.Read(Older, out _)!.Choices;
        var counts = CaretakerChoices.Newest(new CaretakerChoices { Colour = CaretakerColour.Plum, ChangedAt = 1000 }, theirs);
        Assert.Equal((CaretakerColour.Plum, 140, 9000), (counts.Colour!.Value, counts.Size, counts.ChangedAt));
        Assert.Null(CaretakerCard.Read("""{"id":"Curio","choices":{"colour":"Mauve"}}""", out _)!.Choices.Colour);
    }

    [Fact]
    public void AClockThatWasPutBackChangesNothing()
    {
        var changed = (new CaretakerChoices { Size = 90 }).Changed(DateTimeOffset.UnixEpoch, new CaretakerChoices { ChangedAt = 5_000 });
        Assert.Equal(5_001, changed.ChangedAt);
    }

    [Fact]
    public void EachSettingCountsByItself()
    {
        // One plugin ran alone with an old size, and only its colour was changed there.
        static DateTimeOffset At(long time) => DateTimeOffset.FromUnixTimeMilliseconds(time);
        var old = new CaretakerChoices { Size = 90, ChangedAt = 1000 };
        var mine = (old with { Size = 99 }).Changed(At(2000), old);
        var theirs = (old with { Colour = CaretakerColour.Plum }).Changed(At(3000), old);
        foreach (var counts in new[] { CaretakerChoices.Newest(mine, theirs), CaretakerChoices.Newest(theirs, mine) })
        {
            Assert.Equal((99, CaretakerColour.Plum, 3000), (counts.Size, counts.Colour!.Value, counts.ChangedAt));
            Assert.Equal(counts, CaretakerChoices.Newest(counts, mine));
            Assert.Equal(counts, CaretakerChoices.Newest(counts, theirs));
        }

        Assert.Equal(CaretakerChoices.Newest(mine, theirs), CaretakerChoices.Newest(theirs, mine));
        var odd = new CaretakerChoices { Size = 120, ChangedAt = 4000, Times = "size:x,colour,,:,nothing:5,size:-3" };
        Assert.Equal((120, 4000), (CaretakerChoices.Newest(mine, odd).Size, CaretakerChoices.Newest(mine, odd).ChangedAt));
    }

    [Fact]
    public void ALoadingGameSendsNobodyAway()
    {
        var circle = new CaretakerCircle(new("Curio", "Curio"));
        circle.Hear(new("EstateKeeper", "EstateKeeper"));
        for (var i = 0; i < CaretakerCircle.Patience; i++)
        {
            Assert.Empty(circle.Tick());
        }

        circle.Hear(new("EstateKeeper", "EstateKeeper"));
        Assert.Empty(circle.Tick());
        Assert.NotNull(circle.Of("EstateKeeper"));
    }

    [Fact]
    public void AllPluginsComeToTheSameAnswer()
    {
        List<CaretakerCard> cards = [new("B", "B") { Version = 2 }, new("A", "A") { Version = 2 }, new("C", "C") { Version = 1, Holds = true }, new("D", "D") { Version = 9, Able = false }];
        foreach (var card in cards)
        {
            var circle = new CaretakerCircle(card);
            foreach (var other in cards.AsEnumerable().Reverse())
            {
                circle.Hear(other);
            }

            Assert.Equal("A", circle.Shows?.Id);
        }

        Assert.Equal("B", CaretakerCircle.Pick(cards.Select(c => c.Id == "B" ? c with { Holds = true } : c))?.Id);
        Assert.Equal("C", CaretakerCircle.Pick(cards.Select(c => c.Id == "C" ? c with { Out = true } : c))?.Id);
    }

    // "Who answers" in the plan, with Curio showing him beside ChromaLink's window.
    [Theory]
    [InlineData("No", "Sure", "No", null, "EstateKeeper")]
    [InlineData("Maybe", "Sure", "Maybe", null, "EstateKeeper")]
    [InlineData("Sure", "Sure", "No", null, "Curio EstateKeeper")]
    [InlineData("Himself", "Himself", "Sure", null, "Curio")]
    [InlineData("Himself", "Himself", "Himself", null, "ChromaLink")]
    [InlineData("No", "Himself", "No", null, "EstateKeeper")]
    [InlineData("Maybe", "Maybe", "Maybe", null, "ChromaLink")]
    [InlineData("Maybe", "Maybe", "No", null, "Curio")]
    [InlineData("Everyone", "Everyone", "Everyone", null, "ChromaLink")]
    [InlineData("Follows", "Follows", "No", "EstateKeeper", "EstateKeeper")]
    [InlineData("Sure", "Follows", "No", "EstateKeeper", "EstateKeeper")]
    [InlineData("Sure", "Follows", "No", "Curio", "Curio")]
    [InlineData("No", "No", "No", null, "ChromaLink")]
    public void ThePluginThatKnowsAnswers(string curio, string estate, string chroma, string? last, string answers) =>
        Assert.Equal(answers.Split(' '), CaretakerClaims.Decide([("Curio", Enum.Parse<CaretakerClaim>(curio)), ("EstateKeeper", Enum.Parse<CaretakerClaim>(estate)), ("ChromaLink", Enum.Parse<CaretakerClaim>(chroma))], last, "ChromaLink"));
}
