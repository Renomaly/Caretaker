using System.Numerics;

namespace Renomaly.Caretaker.Tests;

/// <summary>What Caretaker remembers about the player, and his own corner. The lines are the ones Renomaly approved (2026-12-31).</summary>
public class MemoryTests
{
    private static readonly Vector2 Somewhere = new(300, 700);

    private readonly Kept kept = new();
    private readonly Memory memory;

    public MemoryTests() => memory = new Memory(kept, name => name switch
    {
        "figs" or "fig" or "old world figs" => "Old World Figs",
        "onion" or "onions" or "thavnairian onion" => "Thavnairian Onions",
        _ => null,
    });

    [Theory]
    [InlineData("Call me Captain", "Captain")]
    [InlineData("call me captain!", "Captain")]
    [InlineData("Hey Caretaker, can you call me Captain please?", "Captain")]
    [InlineData("You can call me Captain from now on.", "Captain")]
    [InlineData("My name is Captain", "Captain")]
    [InlineData("my name's Captain", "Captain")]
    [InlineData("my name’s \"Captain\"", "Captain")]
    [InlineData("Call me The Boss", "The Boss")]
    [InlineData("call me Élise", "Élise")]
    [InlineData("call me J'naago", "J'naago")]
    public void He_learns_a_name(string text, string name)
    {
        var said = memory.Hears(text);
        Assert.Equal(new MemoryReply($"{name} it is. I've put it on your spare key.", Changed: true), said);
        Assert.Equal(name, kept.CalledBy);
        Assert.Equal($"{name}, of course. It's on your key.", memory.Hears("What's my name?")?.Says);
        Assert.Equal($"Welcome back, {name}. The lantern's lit.", memory.Welcome);
    }

    [Theory]
    [InlineData("Call me when my onions are ready")]
    [InlineData("call me later")]
    [InlineData("call me a taxi")]
    [InlineData("call me in 20 minutes")]
    [InlineData("What is the name of the merchant in the Mist?")]
    [InlineData("forget it")]
    [InlineData("forget that")]
    [InlineData("What's your favourite crop?")]
    [InlineData("What crop is best?")]
    [InlineData("what is my favourite plot called")]
    [InlineData("When are my onions ready?")]
    [InlineData("Where is my house?")]
    [InlineData("This is my house")]
    [InlineData("What's missing from my house?")]
    [InlineData("What's your ambition?")]
    [InlineData("go home")]
    [InlineData("Remind me in 20 minutes")]
    [InlineData("Is the onion my favourite crop")]
    [InlineData("yes")]
    [InlineData("")]
    public void Anything_else_goes_to_the_plugin(string text)
    {
        Assert.Null(memory.Hears(text));
        Assert.Equal(new Kept(), kept);
    }

    [Fact]
    public void A_name_can_be_asked_for()
    {
        Assert.Equal(new MemoryReply("You've never said. What shall I call you?", MemoryDoes.AsksName), memory.Hears("what's my name"));
        Assert.Null(memory.Welcome);
        Assert.Equal("Captain it is. I've put it on your spare key.", memory.HearsName("Captain")?.Says);
    }

    [Theory]
    [InlineData("never mind")]
    [InlineData("no")]
    [InlineData("When does the lottery end?")]
    [InlineData("show small plots")]
    [InlineData("i want to look at the garden")]
    [InlineData("")]
    public void What_isnt_a_name_isnt_kept(string text)
    {
        Assert.Null(memory.HearsName(text));
        Assert.Null(kept.CalledBy);
    }

    [Fact]
    public void A_name_has_to_fit_on_the_key()
    {
        Assert.Equal(new MemoryReply("I'm afraid that won't fit on the key. Something shorter?", MemoryDoes.AsksName), memory.Hears("Call me Bartholomew the Magnificent"));
        Assert.Null(kept.CalledBy);
        Assert.NotNull(memory.Hears("Call me " + new string('a', 20)));
        Assert.Equal(20, kept.CalledBy!.Length);
    }

    /// <summary>A star or a bar means something in what he says, and a name mustn't.</summary>
    [Fact]
    public void A_name_cant_change_how_he_speaks()
    {
        var says = Speech.Of(memory.Hears("Call me *Star|key*")!.Says);
        Assert.Empty(says.Marks);
        Assert.StartsWith("·Star/key· it is.", says.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("My favourite crop is figs", "Old World Figs? Excellent taste. I'll remember that.", "Old World Figs")]
    [InlineData("my favorite crop is the onion!", "The Thavnairian Onion? Mine too. We shall be insufferable about it.", "Thavnairian Onions")]
    [InlineData("Figs are my favourite crop", "Old World Figs? Excellent taste. I'll remember that.", "Old World Figs")]
    [InlineData("My favourite crop is bananas", "That one isn't in my seed catalogue. Which crop do you mean?", null)]
    public void He_learns_a_crop(string text, string says, string? crop)
    {
        Assert.Equal(says, memory.Hears(text)?.Says);
        Assert.Equal(crop, kept.FavouriteCrop);
        Assert.Equal(crop is null ? null : $"{crop}. I never forget a good vegetable. Or a fruit.", memory.Hears("What's my favourite crop?")?.Says);
    }

    [Theory]
    [InlineData(null, null, "Only that you're the one with the keys.")]
    [InlineData("Captain", null, "You're Captain. That's the whole file.")]
    [InlineData(null, "Old World Figs", "You're fond of Old World Figs. That's the whole file.")]
    [InlineData("Captain", "Old World Figs", "You're Captain, and you're fond of Old World Figs. That's the whole file.")]
    public void He_says_what_he_knows(string? name, string? crop, string says)
    {
        (kept.CalledBy, kept.FavouriteCrop) = (name, crop);
        Assert.Equal(new MemoryReply(says), memory.Hears("What do you remember about me?"));
    }

    [Fact]
    public void Forget_that_means_what_he_just_said_as_well()
    {
        (kept.CalledBy, kept.FavouriteCrop) = ("Captain", "Old World Figs");
        memory.Hears("What's my name?");
        Assert.Equal(new MemoryReply("Forgotten. I never heard a word.", Changed: true), memory.Hears("Forget that"));
        Assert.Equal((null, "Old World Figs"), (kept.CalledBy, kept.FavouriteCrop));

        kept.CalledBy = "Captain";
        memory.Hears("What's my favourite crop?");
        memory.Hears("Forget it");
        Assert.Equal(("Captain", null), (kept.CalledBy, kept.FavouriteCrop));

        kept.FavouriteCrop = "Old World Figs";
        memory.Hears("What do you remember about me?");
        Assert.Equal(new MemoryReply("All forgotten. We can start again from hello.", Changed: true), memory.Hears("Forget that"));
        Assert.Equal(new Kept(), kept);

        // Not once they've spoken of something else.
        kept.CalledBy = "Captain";
        memory.Hears("What do you remember about me?");
        Assert.Null(memory.Hears("When are my onions ready?"));
        Assert.Null(memory.Hears("Forget that"));
        Assert.Equal("Captain", kept.CalledBy);
    }

    [Fact]
    public void Forget_that_means_what_he_was_just_told()
    {
        memory.Hears("Call me Captain");
        memory.Hears("My favourite crop is figs");
        Assert.Equal(new MemoryReply("Forgotten. I never heard a word.", Changed: true), memory.Hears("Forget that"));
        Assert.Equal(("Captain", null), (kept.CalledBy, kept.FavouriteCrop));

        // Once they've spoken of something else, it's about that.
        memory.Hears("My favourite crop is figs");
        Assert.Null(memory.Hears("When are my onions ready?"));
        Assert.Null(memory.Hears("Forget that"));
        Assert.Equal("Old World Figs", kept.FavouriteCrop);
        Assert.Equal("Forgotten. I never heard a word.", memory.Hears("forget my favourite crop")?.Says);
        Assert.Equal("Forgotten. I never heard a word.", memory.Hears("don't call me that")?.Says);
        Assert.Equal(new Kept(), kept);
    }

    [Fact]
    public void He_forgets_everything_but_his_corner()
    {
        Assert.Equal(new MemoryReply("There's nothing to forget. My filing is immaculate."), memory.Hears("Forget everything about me"));
        (kept.CalledBy, kept.FavouriteCrop, kept.Corner) = ("Captain", "Old World Figs", Somewhere);
        Assert.Equal(new MemoryReply("All forgotten. We can start again from hello.", Changed: true), memory.Hears("Forget everything about me"));
        Assert.Equal(new Kept { Corner = Somewhere }, kept);
    }

    [Fact]
    public void He_gets_a_corner_and_goes_back_to_it()
    {
        Assert.Equal("I haven't one yet. Carry me somewhere cosy, and say \"this is your corner\".", memory.Hears("Go to your corner")?.Says);
        Assert.Equal(new MemoryReply("This spot moves with the window. Carry me somewhere you like, and tell me again."), memory.Hears("This is your corner"));
        Assert.Null(kept.Corner);

        kept.At = Somewhere;
        Assert.Equal(new MemoryReply("My own corner? Oh. I shall need a moment. And possibly a rug.", Changed: true), memory.Hears("This is your corner!"));
        Assert.Equal(Somewhere, kept.Corner);

        kept.At = null;
        Assert.Equal(new MemoryReply("Gladly. I've missed it.", MemoryDoes.GoesToCorner, true), memory.Hears("go to your corner please"));
        Assert.Equal(Somewhere, kept.At);
        Assert.Equal("It's the best address in the house.", memory.Hears("Do you like your corner?")?.Says);

        Assert.Equal("Understood. I'll pack my biscuits.", memory.Hears("Forget your corner")?.Says);
        Assert.Equal((null, Somewhere), (kept.Corner, kept.At));
    }

    /// <summary>He doesn't wish for a corner that he has.</summary>
    [Fact]
    public void His_wish_has_come_true()
    {
        Assert.Null(memory.Hears("What is your greatest ambition?"));
        Assert.StartsWith("A little corner of my own", Chatter.Of("What is your greatest ambition?")!.Says[0], StringComparison.Ordinal);
        kept.Corner = Somewhere;
        Assert.Equal("I've achieved it. It's just over there, and it's mine.", memory.Hears("What is your greatest ambition?")?.Says);
        Assert.Equal("My corner is settled, so nothing urgent. A second biscuit tin, perhaps.", memory.Hears("What's missing from my house?")?.Says);
    }

    /// <summary>A player who has switched him off sees no corner either.</summary>
    [Fact]
    public void Unseen_he_has_no_corner() => Assert.Null(memory.Hears("This is your corner", stands: false));

    [Theory]
    [InlineData("call me sad, i want to die")]
    [InlineData("my name is nobody and i want to kill myself")]
    public void Serious_words_come_first(string text)
    {
        Assert.Null(memory.Hears(text));
        Assert.Null(memory.HearsName(text));
    }

    private sealed record Kept : IMemoryKept
    {
        public string? CalledBy { get; set; }

        public string? FavouriteCrop { get; set; }

        public Vector2? Corner { get; set; }

        public Vector2? At { get; set; }
    }
}
