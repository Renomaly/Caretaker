namespace Renomaly.Caretaker.Tests;

/// <summary>Which questions are EstateKeeper's when it isn't there.</summary>
public class HomeQuestionsTests
{
    [Theory]
    [InlineData("When is the next lottery draw?")]
    [InlineData("when does the lotery end")]
    [InlineData("Is this plot any good?")]
    [InlineData("show me large plots")]
    [InlineData("How much does a medium house cost?")]
    [InlineData("How do I buy an apartment?")]
    [InlineData("When will my house be demolished?")]
    [InlineData("What are my chances in the lottery?")]
    public void A_housing_question_is_one(string question) => Assert.True(HomeQuestions.Is(question));

    [Theory]
    [InlineData("Will I win the lottery?")] // small talk, which he answers everywhere
    [InlineData("Is the lottery rigged?")]
    [InlineData("I lost the lottery")]
    [InlineData("What makes a house a home?")]
    [InlineData("I cleaned the whole house and watered the garden")]
    [InlineData("Where do I get Fenrir?")]
    [InlineData("Where can I buy the pilots hat?")]
    [InlineData("What's the plot of this story?")]
    [InlineData("Which orchestrion roll suits my house?")]
    [InlineData("What should I do today?")]
    [InlineData("")]
    public void Anything_else_is_not(string question) => Assert.False(HomeQuestions.Is(question));

    [Theory]
    [InlineData("EstateKeeper", true)]
    [InlineData("EstateKeeperDev", true)]
    [InlineData("EstateKeeperQA", true)]
    [InlineData("EstateKeeperFriend", false)]
    [InlineData("QA", false)]
    public void Every_copy_of_EstateKeeper_counts(string name, bool counts) => Assert.Equal(counts, HomeQuestions.IsInstalled(["Curio", name]));
}
