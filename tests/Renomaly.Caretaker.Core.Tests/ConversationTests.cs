namespace Renomaly.Caretaker.Tests;

/// <summary>Small talk over several turns: "Causal conversations with users" (Renomaly, 2026-12-31).</summary>
public class ConversationTests
{
    private const string Roof = "I'm only a small house, and that one went over my roof. I'm glad you told me, though.";
    private const string Sorry = "Oh, dear. We needn't talk if you don't want to. I'll sit here with you.";

    /// <summary>The conversations that Renomaly approved, word for word. After each bar comes what the player writes, and then what he says.</summary>
    [Theory]
    [InlineData("I just want to chat", "Then pull up a chair. I believe we have several.", "How are you?", "Very well, thank you! The lantern is lit and the scarf is straight. And how are you?", "Good, thanks", "Splendid. Anything in particular, or simply a good day all round?", "Just a good day", "The best kind. No paperwork whatsoever.")]
    [InlineData("I'm tired", "The chores can wait a little. Come sit by the lantern.", "Long day at work", "Then you've done your share. Shall we have some quiet, or would you like cheering up?", "Quiet, please", "Quiet it is. I'll keep the lantern low, and you needn't say a word.")]
    [InlineData("I'm tired", "The chores can wait a little. Come sit by the lantern.", "Long day at work", "Then you've done your share. Shall we have some quiet, or would you like cheering up?", "Cheer me up", "When is a door not a door? When it's ajar.")]
    [InlineData("I'm sad", Sorry, "I don't want to talk about it", "Then we won't. The lantern's on either way.", "Thank you", "Any time. I'm not going anywhere.")]
    [InlineData("I'm broke", "Have you considered owning fewer chairs?", "I'm broke", "Shall I fetch the emergency biscuit tin?", "Yes please", "One left. We'll split it, and speak of it to no one.", "What kind is it?", "Shortbread. Structurally, it's the most reliable.")]
    [InlineData("I'm broke", "Have you considered owning fewer chairs?", "I'm broke", "Shall I fetch the emergency biscuit tin?", "No, thanks", "Very wise. It's mostly crumbs and old receipts.")]
    [InlineData("Are you hiding something?", "Certainly not in the attic.", "What's in the attic?", "I thought we'd agreed not to discuss that.", "Why not?", "Because you'd ask about the ladder, and then we'd be here all night.", "What about the ladder?", "You see? This is precisely how it starts.")]
    [InlineData("Have you ever committed a crime?", "I once moved a flowerpot without planning permission.", "Did you get caught?", "No. The flowerpot was very discreet.", "Would you do it again?", "Four inches to the left, without a moment's regret.")]
    [InlineData("Can I decorate you?", "Within reason. We shall not repeat the chandelier incident.", "What happened?", "It was larger than I was. That's all the inquiry could establish.", "Was anyone hurt?", "Only my dignity. And, eventually, the chandelier.")]
    [InlineData("I'm bored", "Shall we rearrange the furniture and pretend it was necessary?", "Yes", "Excellent. You take the heavy end, and I'll supervise.")]
    [InlineData("I'm bored", "Shall we rearrange the furniture and pretend it was necessary?", "No", "Then we'll sit still and call it an inspection.")]
    [InlineData("You're adorable", "I'm a highly trained property professional. But thank you.", "But you are adorable", "Please. I have a certificate somewhere.", "Still adorable", "Oh, very well. Say it once more, and then we must get on.")]
    [InlineData("Tell me a joke", "Why did the house blush? Someone complimented its assets.", "I don't get it", "It's a property joke. I'm told they're an acquired taste.")]
    [InlineData("How are you?", "Very well, thank you! The lantern is lit and the scarf is straight. And how are you?", "I finally got my relic weapon", Roof)]
    public void It_says_what_Renomaly_approved(params string[] turns) => Talk(new(), turns);

    /// <summary>Other words for the same.</summary>
    [Theory]
    [InlineData("whats in ur attic", "I thought we'd agreed not to discuss that.", "but why?", "Because you'd ask about the ladder, and then we'd be here all night.")]
    [InlineData("im bored", "Shall we rearrange the furniture and pretend it was necessary?", "ok let's do it", "Excellent. You take the heavy end, and I'll supervise.")]
    [InlineData("im bored", "Shall we rearrange the furniture and pretend it was necessary?", "nah not today", "Then we'll sit still and call it an inspection.")]
    [InlineData("how r u", "Very well, thank you! The lantern is lit and the scarf is straight. And how are you?", "I'm good, you?", "Splendid. Anything in particular, or simply a good day all round?")]
    [InlineData("how r u", "Very well, thank you! The lantern is lit and the scarf is straight. And how are you?", "not great", Sorry)]
    [InlineData("how r u", "Very well, thank you! The lantern is lit and the scarf is straight. And how are you?", "bad", Sorry, "thanks", "Any time. I'm not going anywhere.")]
    public void It_understands_other_words(params string[] turns) => Talk(new(), turns);

    /// <summary>"Yes" belongs to what he said last, and to nothing before it.</summary>
    [Fact]
    public void A_follow_up_only_counts_right_after()
    {
        Conversation chat = new();
        Assert.Null(chat.GoesOn("yes"));
        Talk(chat, "I'm bored", "Shall we rearrange the furniture and pretend it was necessary?");
        chat.Leaves();
        Assert.Null(chat.GoesOn("yes"));

        // He offers the tin only the second time.
        Talk(chat, "I'm broke", "Have you considered owning fewer chairs?");
        Assert.Null(chat.GoesOn("yes"));
    }

    /// <summary>Questions about the game go to the plugin, in the middle of a chat too.</summary>
    [Theory]
    [InlineData("When does the lottery end?")]
    [InlineData("When are my onions ready?")]
    [InlineData("show me large plots")]
    [InlineData("How much gil do I have?")]
    public void A_real_question_is_never_small_talk(string question)
    {
        foreach (var opener in new[] { "How are you?", "I'm tired", "I'm sad", "What's in the attic?", "Can I decorate you?", "Tell me a joke", "I'm bored" })
        {
            Conversation chat = new();
            chat.Say(Chatter.Of(opener)!);
            Assert.Null(chat.GoesOn(question));
            Assert.Null(chat.Hears(question));
        }
    }

    /// <summary>He asks back twice in a chat, and again in the next one.</summary>
    [Fact]
    public void He_doesnt_keep_asking()
    {
        Conversation chat = new();
        Talk(chat, "How are you?", "Very well, thank you! The lantern is lit and the scarf is straight. And how are you?", "Good", "Splendid. Anything in particular, or simply a good day all round?");
        Talk(chat, "How are you?", "Very well, thank you! My lantern is lit, and I'm ready when you are.", "I'm tired", "The chores can wait a little. Come sit by the lantern.", "Long day at work", "Then let's make the end of it a little softer.");
        Assert.Null(chat.Hears("I went fishing"));
        chat.Forget();
        Assert.False(chat.Chatting);
        Talk(chat, "How are you?", "Very well, thank you! The lantern is lit and the scarf is straight. And how are you?");
    }

    /// <summary>Somebody in danger gets the helpline, and somebody who is sad gets a kind word, whatever he had said before.</summary>
    [Theory]
    [InlineData("i want to die", "I'm so sorry you feel this way.")]
    [InlineData("honestly it has been such a long year and most days when I wake up I just want to die", "I'm so sorry you feel this way.")]
    [InlineData("My cat died", "Oh, dear.")]
    [InlineData("I lost my job today", "Oh, dear.")]
    public void Serious_words_win(string text, string says)
    {
        foreach (var opener in new[] { "How are you?", "Tell me a joke", "I'm bored" })
        {
            Conversation chat = new();
            chat.Say(Chatter.Of(opener)!);
            Assert.Null(chat.GoesOn(text));
        }

        Conversation asked = new();
        asked.Say(Chatter.Of("How are you?")!);
        Assert.StartsWith(says, asked.Hears(text)?.Says[0], StringComparison.Ordinal);
    }

    /// <summary>A story about the day is one, whatever it's about, before a plugin finds a crop in it (DalamudQA, 2026-12-31).</summary>
    [Theory]
    [InlineData("My cat knocked my coffee over this morning", Roof)]
    [InlineData("I spent the afternoon painting a small wooden boat", Roof)]
    [InlineData("I'm painting a small wooden boat", Roof)]
    [InlineData("we went to the beach and I ate way too many figs", Roof)]
    [InlineData("I cleaned the whole house, watered the garden and then had some garlic bread", Roof)]
    [InlineData("My cat died this morning", Sorry)]
    [InlineData("my mum is in hospital since this morning", Sorry)]
    [InlineData("I've been awake since morning and I just want to die", "I'm so sorry")]
    public void He_listens_to_a_story(string story, string says)
    {
        Conversation chat = new();
        Assert.Null(chat.Tells(story));
        chat.Say(Chatter.Of("How are you?")!);
        Assert.StartsWith(says, chat.Tells(story)?.Says[0], StringComparison.Ordinal);
    }

    /// <summary>What a plugin or another line answers isn't a story.</summary>
    [Theory]
    [InlineData("When are my onions ready?")]
    [InlineData("I want to grow figs")]
    [InlineData("I need more soil")]
    [InlineData("I'm looking for a medium plot in the Mist")]
    [InlineData("I'm saving for a mansion")]
    [InlineData("my crops are dying")]
    [InlineData("medium plots under 4 million")]
    [InlineData("show me what I bought yesterday")]
    [InlineData("I saved ten million, what can I buy")]
    [InlineData("it crashed when I clicked the plot")]
    [InlineData("remind me in 20 minutes")]
    [InlineData("I'm tired")]
    [InlineData("I had a bad day")]
    [InlineData("Good, thanks")]
    public void He_leaves_the_rest_alone(string text)
    {
        Conversation chat = new();
        chat.Say(Chatter.Of("How are you?")!);
        Assert.Null(chat.Tells(text));
    }

    /// <summary>What he offers to click always gets an answer that belongs to it.</summary>
    [Fact]
    public void Each_button_after_his_own_question_goes_on()
    {
        foreach (var opener in new[] { "How are you?", "I'm tired|Long day at work", "How are you?|Good" })
        {
            Conversation chat = new();
            ChatLine line = null!;
            foreach (var words in opener.Split('|'))
            {
                line = chat.Say(chat.GoesOn(words) ?? Chatter.Of(words)!).Line;
            }

            Assert.NotEmpty(line.Then);
            Assert.All(line.Then, words => Assert.NotNull(chat.GoesOn(words) ?? Chatter.Of(words)));
        }
    }

    private static void Talk(Conversation chat, params string[] turns)
    {
        foreach (var turn in turns.Chunk(2))
        {
            var line = chat.GoesOn(turn[0]) ?? Chatter.Of(turn[0]) ?? chat.Hears(turn[0]);
            Assert.True(line is not null, turn[0]);
            Assert.Equal(turn[1], chat.Say(line).Says);
        }
    }
}
