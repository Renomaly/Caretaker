
namespace Renomaly.Caretaker.Tests;

/// <summary>Caretaker's small talk: "Caretaker cant answer "What's your name?"" (Renomaly, 2026-12-29).</summary>
public class ChatterTests
{
    public static TheoryData<string, string> Renomalys()
    {
        TheoryData<string, string> lines = [];
        using var file = new StreamReader(typeof(ChatterTests).Assembly.GetManifestResourceStream("CaretakerSays.txt")!);
        while (file.ReadLine() is { } line)
        {
            var parts = line.Split('|');
            lines.Add(parts[0], parts[1]);
        }

        return lines;
    }

    /// <summary>What Renomaly wrote for him is said word for word.</summary>
    [Theory]
    [MemberData(nameof(Renomalys))]
    public void It_says_what_Renomaly_wrote(string text, string says)
    {
        var line = Chatter.Of(text);
        Assert.NotNull(line);
        Assert.Contains(says, line.Says.Select(s => s.Replace("*Caretaker*", "Caretaker", StringComparison.Ordinal)));
    }

    /// <summary>Other words for the same, and what else players say, get an answer that fits.</summary>
    [Theory]
    [InlineData("whats ur name", "*Caretaker*!")]
    [InlineData("Hey Caretaker, can you tell me your name please?", "*Caretaker*!")]
    [InlineData("What do they call you?", "*Caretaker*!")]
    [InlineData("tell me about yourself", "*Caretaker*, at your service!")]
    [InlineData("are you a boy or a girl?", "I'm a house.")]
    [InlineData("Are you real?", "I'm a little helper")]
    [InlineData("who's your boss", "I work for you!")]
    [InlineData("are you a lalafell?", "A house, and")]
    [InlineData("How are you?", "Very well")]
    [InlineData("hi, how r u today?", "Very well")]
    [InlineData("I'm good, how about you?", "I'm glad to hear it!")]
    [InlineData("im so sad", "Oh, dear.")]
    [InlineData("i want to die", "I'm so sorry you feel this way.")]
    [InlineData("What are you doing?", "I'm keeping an eye")]
    [InlineData("what is your favorite color", "The warm gold")]
    [InlineData("What's your favourite plant?", "The Thavnairian Onion.")]
    [InlineData("what's your favourite food", "Biscuits.")]
    [InlineData("nice hat", "Thank you! A good roof")]
    [InlineData("can you tell me another joke?", "Why did the house")]
    [InlineData("do you know any good jokes?", "Why did the house")]
    [InlineData("dance!", "With pleasure!")]
    [InlineData("Can you sing?", "I'd rather not.")]
    [InlineData("What time is it?", "It's {time}")]
    [InlineData("nice to meet you", "And you!")]
    [InlineData("Nice to meet you too!", "And you!")]
    [InlineData("good to see you again", "And you!")]
    [InlineData("good to know you", "And you!")]
    [InlineData("it was nice meeting you", "And you!")]
    [InlineData("pleased to meet", "And you!")]
    [InlineData("good to know", "Good! Just ask")]
    [InlineData("Good to know, thanks!", "Good! Just ask")]
    [InlineData("that's good to know", "Good! Just ask")]
    [InlineData("nice to know", "Good! Just ask")]
    [InlineData("good to see", "Good! Just ask")]
    [InlineData("I'm sorry", "No harm done!")]
    [InlineData("you are stupid", "I'm sorry about that.")]
    [InlineData("i hate you", "I'm sorry about that.")]
    [InlineData("that's not what i asked", "I'm sorry about that.")]
    [InlineData("Happy New Year!", "Thank you, and the same")]
    [InlineData("haha that's funny", "I'm glad you liked it!")]
    [InlineData("are you there?", "I'm here!")]
    [InlineData("okay", "Good!")]
    [InlineData("nothing, thanks", "All right.")]
    [InlineData("good night", "Good night!")]
    [InlineData("shut up", "Of course. You know")]
    [InlineData("head pats", "Finally.")]
    [InlineData("what's your weakness?", "Head pats.")]
    [InlineData("what do you want most?", "A little corner")]
    public void It_has_an_answer(string text, string says) => Assert.StartsWith(says, Chatter.Of(text)?.Says[0], StringComparison.Ordinal);

    [Theory]
    [InlineData("")]
    [InlineData("?")]
    [InlineData("What's my favourite plot called?")]
    [InlineData("How are my onions?")]
    [InlineData("How is my plan going?")]
    [InlineData("What is the name of the merchant in the Mist?")]
    [InlineData("Where is my house?")]
    [InlineData("what is good to grow")]
    [InlineData("my crops are dying")]
    [InlineData("I'm out of soil")]
    public void It_doesnt_chat_about(string text) => Assert.Null(Chatter.Of(text));

    /// <summary>What it says is short, and stable's Caretaker doesn't speak of gardens.</summary>
    [Fact]
    public void Its_lines_are_short_and_fit_every_build()
    {
        foreach (var line in ChatLines.All.SelectMany(Whole))
        {
            Assert.NotEmpty(line.Says);
            foreach (var says in line.Says)
            {
                Assert.InRange(says.Length, 10, 215);
                Assert.Equal(0, says.Count(c => c == '*') % 2);
                Assert.DoesNotContain('—', says);
                Assert.True(line.Garden || says.StartsWith("A small garden extension", StringComparison.Ordinal) || !System.Text.RegularExpressions.Regex.IsMatch(says, "garden|crop|onion|\\bwater|soil|harvest", System.Text.RegularExpressions.RegexOptions.IgnoreCase), says);
            }
        }
    }

    private static IEnumerable<ChatLine> Whole(ChatLine line) => [line, .. line.Next.SelectMany(Whole), .. line.Back is { } back ? Whole(back) : []];
}
